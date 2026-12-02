using MonoMod.Cil;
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
            IL_LocalizedText.FormatWith += Hook_FormatWith;
            IL_LocalizedText.Format += Hook_Format;
            IL_Language.GetTextValue_string += Hook_GetTextValue;

            // Has the block where Main.npcChatText is set to a happiness report
            IL_Main.GUIChatDrawInner += Hook_GUIChatDrawInner;
        }
        private static void Hook_GUIChatDrawInner(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // Go to where the happiness report is displayed
                c.GotoNext(MoveType.After,
                    i => i.MatchLdfld(typeof(ShoppingSettings).GetField("HappinessReport")), 
                    i => i.MatchStsfld(typeof(Main).GetField("npcChatText"))
                    );

                c.EmitDelegate(() => { NPCPortraits.isHappinessReport = true; });
            }
            catch (Exception e)
            {
                throw new ILPatchFailureException(ModContent.GetInstance<NPCPortraits>(), il, e);
            }
        }

        private static void Hook_Format(ILContext il)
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
        private static void Hook_FormatWith(ILContext il)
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
        private static void Hook_GetTextValue(ILContext il)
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
