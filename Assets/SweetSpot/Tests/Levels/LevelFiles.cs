using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using UnityEngine;

namespace SweetSpot.Levels.Tests
{
    /// <summary>Seviye dosyalarını çalışma zamanında diskten okur (Assets/SweetSpot/Levels/*.level.txt).</summary>
    internal static class LevelFiles
    {
        public static string Dir
        {
            get { return Path.Combine(Application.dataPath, "SweetSpot", "Levels"); }
        }

        /// <summary>Dosya yolları, dosya adının ordinal sırasıyla (= oyun sırası).</summary>
        public static string[] Paths()
        {
            string[] files = Directory.GetFiles(Dir, "*.level.txt");
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }

        public static string NameOf(string path)
        {
            return Path.GetFileName(path);
        }

        public static string ReadText(string path)
        {
            return File.ReadAllText(path, new UTF8Encoding(false));
        }

        /// <summary>Her dosyayı gerçek parser'la okur; hata verenleri errors'a yazar, okunanları sırayla döner.</summary>
        public static List<LevelDefinition> ParseAll(PieceRegistry registry, List<string> errors)
        {
            List<LevelDefinition> levels = new List<LevelDefinition>();
            foreach (string path in Paths())
            {
                try
                {
                    levels.Add(LevelTextParser.Parse(ReadText(path), registry));
                }
                catch (LevelParseException ex)
                {
                    errors.Add(NameOf(path) + ": " + ex.Message);
                }
            }

            return levels;
        }

        public static string Format(List<string> errors)
        {
            return errors.Count == 0 ? "" : string.Join("\n", errors.ToArray());
        }

        public static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
