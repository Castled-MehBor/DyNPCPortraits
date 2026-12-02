using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace NPCPortraits
{
    public enum ParseEventSeverity
    {
        Error,
        Warning,
        Okay
    }
    public class NPCPortraits : Mod
    {
        #region Main fields

        // Used to check if Main.npcChatText has changed, since it can be changed by various non-standard 'GetChat' ways
        public static string oldChatText = null;


        // Used to check if Main.npcChatText has been changed because 'Happiness' was selected;
        // if this is the case, the text produced is usually some indeterminable combination of multiple locale strings
        // Hence, instead of displaying a portrait based on a locale string,
        //      a portrait may (only) be displayed given an NPC happiness value (shop cost modifier) within a specified bound for that npc type
        public static bool isHappinessReport = false;


        // A dictionary of string keys with image pairs used to retrieve the portrait images themselves based on image file name
        private static Dictionary<string, Texture2D> path_image_dict = new();


        // A dictionary of locale keys with image identifiers
        private static Dictionary<string, string> locale_path_dict = new();


        // A temporary dictionary storing locale keys with their produced text; used to later identify a final selected string with any of the keys stored
        private static Dictionary<string, string> temp_LocaleText_dict = new();


        // Must be a string, not an int, because the NPC might be a modded one
        private static Dictionary<string, string> default_path_dict = new();

        // A dictionary storing (NPC ID, lower happiness bound, higher happiness bound) triplet keys and image identifier values
        private static Dictionary<(string, double, double), string> happinessRange_path_Dict = new();
        #endregion

        #region API
        public static bool LocaleCheck(string key) => locale_path_dict.ContainsKey(key);
        public static string MatchTextWithLocale(string text) => temp_LocaleText_dict.Keys.FirstOrDefault((string key) => temp_LocaleText_dict[key] == text, null);
        public static void ClearTemp() { temp_LocaleText_dict.Clear(); }
        public static void SetOrOverrideLocale(string key, string text) { temp_LocaleText_dict[key] = text; }
        public static Texture2D TryGetImage(string key) => key != null ? (path_image_dict.ContainsKey(key) ? path_image_dict[key] : null) : null;

        public static string GetIdentifier(bool isLocale, string key)
        {
            Dictionary<string, string> dictToUse = isLocale ? locale_path_dict : default_path_dict;
            if (dictToUse.ContainsKey(key))
                return dictToUse[key];
            return null;
        }

        public static string GetIdentifier_Happiness(double happiness, string npcID)
        {
            var key = happinessRange_path_Dict.Keys.FirstOrDefault((t) => t.Item1 == npcID && t.Item2 <= happiness && happiness <= t.Item3, (null, -1, -1));
            return key.Item1 != null ? happinessRange_path_Dict[key] : null;
        }
        #endregion

        public override void Load()
        {
            ParseEntriesFile(Console.WriteLine);
        }


        static string SeverityLabel(ParseEventSeverity severity)
        {
            switch(severity)
            {
                case ParseEventSeverity.Error: return "[!!!]";
                case ParseEventSeverity.Warning: return "[...]";
                case ParseEventSeverity.Okay: return "[OK]";
                default: return "";
            }
        }
        static double ParseStr(string s)
        {
            switch(s)
            {
                case "inf": return double.PositiveInfinity;
                case "-inf": return double.NegativeInfinity;
                default: return double.Parse(s);
            }
        }

        /// <summary>
        /// 'path' should correspond to a .txt file with at-least-2-value pairs in the form of 'localeString,portraitPath,(optional unread "comment")'; 
        /// attempts to parse the lefthand pairs
        /// </summary>
        public static void ParseEntriesFile(Action<string> logger)
        {
            const int Key = 0;
            const int PortraitPath = 1;
            string directory = $"{Main.SavePath}\\Portraits";
            string path = $"{directory}\\entries.txt";

            void Clear()
            {
                path_image_dict.Clear();
                locale_path_dict.Clear();
            }

            Clear();

            int lineNum = 1;
            void Log(string s, ParseEventSeverity severity, int line = -1) { logger($"{SeverityLabel(severity)} NPCPortraits: {s}{(line != -1 ? $" | Line {line}" : "")}"); }

            if (Directory.Exists(directory))
            {
                if (File.Exists(path))
                {
                    try
                    {
                        foreach (string entry in File.ReadLines(path))
                        {
                            // file should use a .csv format
                            string[] tokens = entry.Split(",");

                            if (tokens.Length >= 2)
                            {
                                string key = tokens[Key];
                                string imgPath = tokens[PortraitPath];
                                // string imgDirectory = Config.portraitsPath;
                                string expectedPath = $"{directory}\\{imgPath.Replace(".", "\\")}.png";
                                if (File.Exists(expectedPath))
                                {
                                    // To not save perhaps several of the same image for different locale strings, 
                                    // each locale string has a path to an image instead of a literal image
                                    // the path can then be used to get the corresponding image
                                    if (!path_image_dict.ContainsKey(imgPath))
                                    {
                                        // Cannot call 'fromstream' unless it's from the main thread
                                        // Retrieves images from the hard drive at the given path
                                        Main.QueueMainThreadAction(
                                            delegate
                                            {
                                                using FileStream fileStream = new FileStream(expectedPath, FileMode.Open);
                                                path_image_dict[imgPath] = Texture2D.FromStream(Main.graphics.GraphicsDevice, fileStream);
                                            });
                                    }

                                    // Trim will not do anything if no leading/trailing square brackets are present; if the result is the same, it's a locale string
                                    string trimmed = key.Trim('[', ']');
                                    if (trimmed.Equals(key))
                                        locale_path_dict[key] = imgPath;
                                    else
                                    {
                                        string[] bracketTokens = trimmed.Split("|");

                                        // If it's an NPC ID, the above will return the same thing
                                        string id = bracketTokens[0];
                                        if (bracketTokens.Length == 1)
                                        {
                                            default_path_dict[id] = imgPath;
                                            continue;
                                        }

                                        // If pipes are present, leading values are assumed to be happiness bounds
                                        string lowerBound = bracketTokens[1];
                                        string upperBound = bracketTokens[2];
                                        if (bracketTokens.Length == 3)
                                        {
                                            try
                                            {
                                                happinessRange_path_Dict[(id, ParseStr(lowerBound), ParseStr(upperBound))] = imgPath;
                                            }

                                            // Will generally occur if a leading value cannot be parsed as a double
                                            catch (Exception)
                                            {
                                                Log($"Could not parse triplet of NPCID '{id}', lower happiness bound '{lowerBound}', upper happiness bound '{upperBound}'", ParseEventSeverity.Warning, lineNum);
                                            }
                                        }
                                        else
                                            Log($"Expected 1 or 3 (|) pipe-separated values between square brackets, but got {bracketTokens.Length}", ParseEventSeverity.Warning, lineNum);

                                    }
                                }
                                else
                                    Log($"Expected image at '{expectedPath}' for key '{key}'", ParseEventSeverity.Warning, lineNum);
                            }
                            lineNum++;
                        }
                    }
                    catch (Exception e)
                    {
                        Clear();
                        Log($"An error has occured while trying to read the given file:\n{e.Message}", ParseEventSeverity.Error);
                        return;
                    }
                }
                else
                {
                    Log($"No entries.txt file was found at {path}", ParseEventSeverity.Error);
                    return;
                }
            }
            else
            {
                Log($"No Portraits folder was found at {directory}", ParseEventSeverity.Error);
                return;
            }
            Log($"Portraits have been loaded successfully", ParseEventSeverity.Okay);
        }
    }
    class ReloadPortraits : ModCommand
    {
        static void Logger(string s) { Main.NewText(s);  }
        public override CommandType Type => CommandType.Chat;

        public override string Command => "reloadportraits";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            Logger("Reloading portraits...");
            NPCPortraits.ParseEntriesFile(Logger);
        }
    }
}
