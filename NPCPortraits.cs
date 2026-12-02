using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace NPCPortraits
{
    public class NPCPortraits : Mod
    {
        #region Main fields
        public static bool RecordingFlag = false;
        private static Dictionary<string, Texture2D> pathImageDict = new();
        private static Dictionary<string, string> localePathDict = new();
        private static Dictionary<string, string> tempLocaleTextDict = new();
        private static Dictionary<string, string> defaultImageDict = new();
        #endregion

        #region API
        public static bool LocaleCheck(string key) => RecordingFlag && localePathDict.ContainsKey(key);
        public static string MatchTextWithLocale(string text) => tempLocaleTextDict.Keys.FirstOrDefault((string key) => tempLocaleTextDict[key] == text, null);
        public static void ClearTemp() { tempLocaleTextDict.Clear(); }
        public static void SetOrOverrideLocale(string key, string text) { tempLocaleTextDict[key] = text; }
        public static Texture2D TryGetImage(string key)
        {
            if (!localePathDict.ContainsKey(key))
            {
                if (!defaultImageDict.ContainsKey(key))
                    return null;
                return pathImageDict[defaultImageDict[key]];
            }
            else
                return pathImageDict[localePathDict[key]];
        }
        #endregion

        // static ResourceConfig Config => ModContent.GetInstance<ResourceConfig>();

        public override void Load()
        {

            ParseEntriesFile();
        }



        /// <summary>
        /// 'path' should correspond to a .csv file with 2-value pairs in the form of 'localeString,portraitPath'; attempts to parse these pairs
        /// </summary>
        static void ParseEntriesFile()
        {
            const int Key = 0;
            const int PortraitPath = 1;
            string directory = $"{Main.SavePath}\\Portraits";
            string path = $"{directory}\\entries.txt";

            void Clear()
            {
                pathImageDict.Clear();
                localePathDict.Clear();
            }

            Clear();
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
                            string key = tokens[Key];
                            string imgPath = tokens[PortraitPath];

                            if (tokens.Length == 2)
                            {
                                // string imgDirectory = Config.portraitsPath;
                                string expectedPath = $"{directory}\\{imgPath.Replace(".", "\\")}.png";
                                if (File.Exists(expectedPath))
                                {
                                    // To not save perhaps several of the same image for different locale strings, 
                                    // each locale string has a path to an image instead of a literal image
                                    // the path can then be used to get the corresponding image
                                    if (!pathImageDict.ContainsKey(imgPath))
                                    {
                                        // Cannot call 'fromstream' unless it's from the main thread
                                        // Retrieves images from the hard drive at the given path
                                        Main.QueueMainThreadAction(
                                            delegate
                                            {
                                                using FileStream fileStream = new FileStream(expectedPath, FileMode.Open);
                                                pathImageDict[imgPath] = Texture2D.FromStream(Main.graphics.GraphicsDevice, fileStream);
                                            });
                                    }

                                    string trimmed = key.Trim('[', ']');
                                    if (trimmed.Equals(key))
                                        localePathDict[key] = imgPath;
                                    else
                                        defaultImageDict[trimmed] = imgPath;
                                }
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Clear();
                        Console.WriteLine($"NPCPortraits: An error has occured while trying to read the given file:\n{e.Message}");
                    }
                }
                else
                {
                    Console.Write($"NPCPortraits: No entries.txt file was found at {path} - creating entries.txt");
                    File.CreateText(path);
                }
            }
            else
            {
                Console.Write($"NPCPortraits: No Portraits folder was found at {directory} - creating folder and empty entries.txt");
                Directory.CreateDirectory(directory);
                File.CreateText(path);
            }
        }




    }
}
