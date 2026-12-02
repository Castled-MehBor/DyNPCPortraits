using MonoMod.Cil;
using NPCPortraits.UI;
using System;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using static Mono.Cecil.Cil.OpCodes;

namespace NPCPortraits.IL
{
    [Autoload(Side = ModSide.Client)]
    public class ILEDits : ModSystem
    {
        public override void Load()
        {
            // As many methods that I can identify in which a locale string is obtained in a unique way
            IL_LocalizedText.FormatWith += HookFormatWith;
            IL_LocalizedText.Format += HookFormat;
            IL_Language.GetTextValue_string += HookGetTextValue;

            IL_Main.HoverOverNPCs += HookHoverOverNPCs;
        }
        private static void HookHoverOverNPCs(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // Find, and go to, the line in which 'npc.GetChat' is called
                c.GotoNext(i => i.MatchCallvirt(typeof(NPC).GetMethod("GetChat", [])));

                // Set RecordingFlag to true; this will record all calls to Format methods while GetChat is called 
                c.EmitDelegate(() => { NPCPortraits.RecordingFlag = true; });

                // Now go past 'GetChat()' and the line where npcGetChat is set
                c.Index += 2;

                // Set RecordingFlag to false, because 'GetChat()' has been called at this point and all information has been collected
                c.EmitDelegate(() => { NPCPortraits.RecordingFlag = false; });

                // Get the npcChatText and put it on the stack; it will be passed into the below delegate
                c.Emit(Ldsfld, typeof(Main).GetField(nameof(Main.npcChatText)));

                // Push the first key on the stack such that the stringportrait's text is the same object as npcChatText - if no such key exists, return null
                // This will be used as a method argument
                c.EmitDelegate((string text) => NPCPortraits.MatchTextWithLocale(text));

                // Get the NPC in question
                // This will be used as a method argument
                c.Emit(Ldloc_2);

                c.EmitDelegate((string key, NPC npc) =>
                {
                    ModContent.GetInstance<NPCPortraitsDisplay>().ShowPortrait(Main.LocalPlayer.talkNPC, key ?? (npc.ModNPC != null ? $"{npc.ModNPC.Mod.Name}.{npc.ModNPC.Name}" : $"{npc.type}"));
                });

                // Clear the temp dictionary and set the label here, because this should always be done regardless of if a key was found or not
                c.EmitDelegate(() => { NPCPortraits.ClearTemp(); });

            }
            catch (Exception e)
            {
                throw new ILPatchFailureException(ModContent.GetInstance<NPCPortraits>(), il, e);
            }
        }
        private static void HookFormat(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // Label to instantly return if there is no key saved with the given input
                var label = il.DefineLabel();

                // Find the point where the output is about to be returned; save the index in which said output is stored in local memory
                int returnValueLocalId = -1;
                c.GotoNext(
                    i => i.MatchLdloc(out returnValueLocalId),
                    i => i.MatchRet()
                    );

                // Go past the Ldloc operation and put a pop operation to undo 'ldloc' without removing the line and inadvertently sending the try block's control to 'ret'
                c.Index++;
                c.EmitPop();

                // Perform the main recording process
                CommonIL.RecordTextInfo(c, label, returnValueLocalId);

                // uncomment to see the generated IL code (even if it's invalid)
                // string s = il.ToString();

            }
            catch (Exception e)
            {
                throw new ILPatchFailureException(ModContent.GetInstance<NPCPortraits>(), il, e);
            }
        }
        private static void HookFormatWith(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // Label to instantly return if there is no key saved with the given input
                var label = il.DefineLabel();

                // move right above the 'ret' operation; this method returns the string that I want to store
                c.GotoNext(i => i.MatchCallvirt(typeof(Regex).GetMethod(nameof(Regex.Replace), [typeof(string), typeof(MatchEvaluator)])));

                // Now move to the 'ret' operation, because I want to insert all instructions BELOW 'callvirt', not above
                c.Index++;

                // Create a new string variable and store the output string to it
                int outputLocalId = CommonIL.CreateLocalVariable(il, typeof(string));
                c.Emit(Stloc, outputLocalId);

                // Perform the main recording process
                CommonIL.RecordTextInfo(c, label, outputLocalId);

                // uncomment to see the generated IL code (even if it's invalid)
                //string s = il.ToString();
            }
            catch (Exception e)
            {
                throw new ILPatchFailureException(ModContent.GetInstance<NPCPortraits>(), il, e);
            }
        }

        /* 
         * Specifically referring to the static method Language.GetTextValue,
         * and NOT the instance method LanguageManager.GetTextValue;
         * Not sure why, but applying an injection to the latter method leads to indeterminate behavior.
        */
        private static void HookGetTextValue(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // Label to instantly return if there is no key saved with the given input
                var label = il.DefineLabel();

                // Go to the 'ret' line
                c.GotoNext(i => i.MatchRet());

                // Create a new string variable and store the output string to it
                int outputLocalId = CommonIL.CreateLocalVariable(il, typeof(string));
                c.Emit(Stloc, outputLocalId);

                // Perform the main recording process
                CommonIL.RecordTextInfo(c, label, outputLocalId, true);
            }
            catch (Exception e)
            {
                throw new ILPatchFailureException(ModContent.GetInstance<NPCPortraits>(), il, e);
            }
        }
    }
}
