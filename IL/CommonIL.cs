using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using Terraria.Localization;
using static Mono.Cecil.Cil.OpCodes;

namespace NPCPortraits.IL
{
    /// <summary>
    /// Common methods that are used in this mod's IL edits
    /// </summary>
    public static class CommonIL
    {
        /// <summary>
        /// Given a type, reserves a space in local variables in the body of 'context' for a variable of the given 'type' - returns the id to save and load to that space
        /// </summary>
        internal static int CreateLocalVariable(ILContext context, Type type)
        {
            // The method that is currently being modified
            var body = context.Body;

            // imports the string type
            var importedType = context.Import(type);

            // the id of this new variable will necessarily be equal to the current count before it is added (0-based index)
            int localId = body.Variables.Count;

            // add the new variable
            body.Variables.Add(new VariableDefinition(importedType));

            return localId;
        }

        /// <summary>
        /// Used with all IL edits for methods that return formatted strings; injects the necessary code to record the locale string and the formatted text when RecordingFlag is true
        /// </summary>
        
        internal static void RecordTextInfo(ILCursor c, ILLabel label, int returnValueLocalId, bool firstArgIsKey = false)
        {
            void AddKey(ILCursor c)
            {
                c.Emit(Ldarg_0);
                if (!firstArgIsKey)
                    c.Emit(Ldfld, typeof(LocalizedText).GetField(nameof(LocalizedText.Key)));
            }

            // Check if the caller LocalizedText's 'Key' is associated with a portrait path.
            // If not, do not save any information and just return the string without executing the below code
            AddKey(c);
            c.EmitDelegate((string key) => NPCPortraits.LocaleCheck(key));
            c.Emit(Brfalse_S, label);

            // Save a tempLocale dict entry in the form of (caller LocalizedText's 'Key / [string pointer for comparison, corresponding portrait path])
            AddKey(c);
            c.Emit(Ldloc, returnValueLocalId);
            c.EmitDelegate((string key, string output) => { NPCPortraits.SetOrOverrideLocale(key, output); });

            // Put the output string on the stack, and go to that line (which will be put above the cursor) to set the label there, as this value should ALWAYS be returned
            c.Emit(Ldloc, returnValueLocalId);
            c.Index--;
            c.MarkLabel(label);
        }

    }
}
