using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Sim.Runner
{
    /// <summary>
    /// Klasördeki <c>*.level.txt</c> dosyalarını okur. Sıra, dosya adına göre ordinal sıradır (seviye sırası = ritim sırası).
    /// </summary>
    public static class LevelFolderLoader
    {
        public const string Pattern = "*.level.txt";

        public static IReadOnlyList<LevelDefinition> Load(string directory, PieceRegistry pieces)
        {
            if (string.IsNullOrEmpty(directory)) throw new ArgumentException("seviye klasörü verilmedi", nameof(directory));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("seviye klasörü yok: " + directory);

            // Windows, 3 harfli uzantı desenini "uzantı bununla başlar" diye yorumlar; kesin sonek denetimi ekliyoruz.
            List<string> found = new List<string>();
            foreach (string candidate in Directory.GetFiles(directory, Pattern))
            {
                if (candidate.EndsWith(".level.txt", StringComparison.Ordinal)) found.Add(candidate);
            }

            string[] paths = found.ToArray();
            Array.Sort(paths, StringComparer.Ordinal);
            if (paths.Length == 0) throw new InvalidDataException("klasörde " + Pattern + " dosyası yok: " + directory);

            List<LevelDefinition> levels = new List<LevelDefinition>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                LevelDefinition level;
                try
                {
                    level = LevelTextParser.Parse(File.ReadAllText(paths[i], Encoding.UTF8), pieces);
                }
                catch (LevelParseException ex)
                {
                    throw new InvalidDataException(Path.GetFileName(paths[i]) + ": " + ex.Message, ex);
                }

                for (int j = 0; j < levels.Count; j++)
                {
                    if (string.Equals(levels[j].Id, level.Id, StringComparison.Ordinal))
                        throw new InvalidDataException(Path.GetFileName(paths[i]) + ": seviye kimliği iki kez kullanılmış: " + level.Id);
                }

                levels.Add(level);
            }

            return levels;
        }

        /// <summary>Seviye kimliği → tasarımcının niyeti (tier); raporun S3 bölümü için.</summary>
        public static Dictionary<string, LevelTier> TiersOf(IReadOnlyList<LevelDefinition> levels)
        {
            if (levels == null) throw new ArgumentNullException(nameof(levels));
            Dictionary<string, LevelTier> tiers = new Dictionary<string, LevelTier>(StringComparer.Ordinal);
            for (int i = 0; i < levels.Count; i++) tiers[levels[i].Id] = levels[i].Tier;
            return tiers;
        }
    }
}
