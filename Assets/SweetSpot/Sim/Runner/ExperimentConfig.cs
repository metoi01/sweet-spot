using System;
using System.Collections.Generic;
using System.Globalization;
using SweetSpot.Core.Levels;
using SweetSpot.Sim.Bots;

namespace SweetSpot.Sim.Runner
{
    /// <summary>Deney yapılandırma dosyası hatası. Mesaj "satır N: ..." ile başlar.</summary>
    public sealed class SimConfigException : Exception
    {
        public SimConfigException(int line, string message)
            : base("satır " + line.ToString(CultureInfo.InvariantCulture) + ": " + message)
        {
            Line = line;
        }

        public int Line { get; }
    }

    /// <summary>
    /// Deney yapılandırması (tasarım belgesi §5 deney düzeni): hangi botlar, hangi önizleme derinlikleri, kaç tohum.
    /// Tüm politikalar ve botlar aynı tohumları kullanır (<c>FirstSeed .. FirstSeed + Seeds - 1</c>, eşli tasarım).
    /// Düz metin biçimi (<c>anahtar: değer</c>, '#' yorum):
    /// <code>
    /// levels: Assets/SweetSpot/Levels   # seviye klasörü (*.level.txt, dosya adına göre ordinal sıra)
    /// out: TestResults/sim              # çıktı klasörü
    /// bots: random, greedy
    /// previews: 0, 2
    /// seeds: 1000                       # hücre başına tohum sayısı N
    /// firstSeed: 0
    /// </code>
    /// </summary>
    public sealed class ExperimentConfig
    {
        public const int DefaultSeeds = 1000;

        public ExperimentConfig(string levelsDirectory, string outputDirectory, IReadOnlyList<string> bots,
            IReadOnlyList<int> previews, int seeds, long firstSeed)
        {
            if (bots == null) throw new ArgumentNullException(nameof(bots));
            if (previews == null) throw new ArgumentNullException(nameof(previews));
            if (bots.Count < 1) throw new ArgumentException("en az bir bot gerekir", nameof(bots));
            if (previews.Count < 1) throw new ArgumentException("en az bir önizleme derinliği gerekir", nameof(previews));
            if (seeds < 1) throw new ArgumentOutOfRangeException(nameof(seeds));
            if (firstSeed < 0) throw new ArgumentOutOfRangeException(nameof(firstSeed));
            string[] botCopy = new string[bots.Count];
            for (int i = 0; i < botCopy.Length; i++)
            {
                if (!BotFactory.IsKnown(bots[i])) throw new ArgumentException("bilinmeyen bot: '" + bots[i] + "'", nameof(bots));
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(botCopy[j], bots[i], StringComparison.Ordinal)) throw new ArgumentException("bot iki kez verildi: '" + bots[i] + "'", nameof(bots));
                }

                botCopy[i] = bots[i];
            }

            int[] previewCopy = new int[previews.Count];
            for (int i = 0; i < previewCopy.Length; i++)
            {
                if (previews[i] < 0 || previews[i] > LevelDefinition.MaxPreview) throw new ArgumentOutOfRangeException(nameof(previews));
                for (int j = 0; j < i; j++)
                {
                    if (previewCopy[j] == previews[i]) throw new ArgumentException("önizleme iki kez verildi: " + previews[i].ToString(CultureInfo.InvariantCulture), nameof(previews));
                }

                previewCopy[i] = previews[i];
            }

            LevelsDirectory = levelsDirectory;
            OutputDirectory = outputDirectory;
            Bots = Array.AsReadOnly(botCopy);
            Previews = Array.AsReadOnly(previewCopy);
            Seeds = seeds;
            FirstSeed = firstSeed;
        }

        /// <summary>Seviye klasörü (boş olabilir; o zaman çağıran bir klasör vermelidir).</summary>
        public string LevelsDirectory { get; }

        /// <summary>Çıktı klasörü (boş olabilir; o zaman çağıran varsayılanı kullanır).</summary>
        public string OutputDirectory { get; }

        public IReadOnlyList<string> Bots { get; }

        public IReadOnlyList<int> Previews { get; }

        /// <summary>Hücre (seviye x bot x önizleme) başına tohum sayısı N.</summary>
        public int Seeds { get; }

        public long FirstSeed { get; }

        public static ExperimentConfig Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            string levels = string.Empty;
            string output = string.Empty;
            List<string> bots = new List<string>();
            bots.Add(RandomBot.BotName);
            bots.Add(GreedyBot.BotName);
            List<int> previews = new List<int>();
            previews.Add(0);
            previews.Add(LevelDefinition.DefaultPreview);
            int seeds = DefaultSeeds;
            long firstSeed = 0;
            List<string> seen = new List<string>();

            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int lineNo = i + 1;
                string raw = lines[i].TrimEnd('\r');
                if (i == 0 && raw.Length > 0 && raw[0] == '\uFEFF') raw = raw.Substring(1);
                int comment = raw.IndexOf('#');
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length == 0) continue;
                int colon = line.IndexOf(':');
                if (colon < 0) throw new SimConfigException(lineNo, "'anahtar: değer' biçimi bekleniyordu");
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();
                if (seen.Contains(key)) throw new SimConfigException(lineNo, "'" + key + "' ikinci kez verildi");
                seen.Add(key);

                switch (key)
                {
                    case "levels":
                        levels = value;
                        break;
                    case "out":
                        output = value;
                        break;
                    case "bots":
                        bots = new List<string>();
                        foreach (string name in SplitList(value))
                        {
                            string bot = name.ToLowerInvariant();
                            if (!BotFactory.IsKnown(bot)) throw new SimConfigException(lineNo, "bilinmeyen bot: '" + name + "'");
                            if (bots.Contains(bot)) throw new SimConfigException(lineNo, "bot iki kez verildi: '" + name + "'");
                            bots.Add(bot);
                        }

                        if (bots.Count == 0) throw new SimConfigException(lineNo, "en az bir bot gerekir");
                        break;
                    case "previews":
                        previews = new List<int>();
                        foreach (string item in SplitList(value))
                        {
                            int p = ParseInt(item, lineNo, key, 0, LevelDefinition.MaxPreview);
                            if (previews.Contains(p)) throw new SimConfigException(lineNo, "önizleme iki kez verildi: " + item);
                            previews.Add(p);
                        }

                        if (previews.Count == 0) throw new SimConfigException(lineNo, "en az bir önizleme derinliği gerekir");
                        break;
                    case "seeds":
                        seeds = ParseInt(value, lineNo, key, 1, int.MaxValue);
                        break;
                    case "firstseed":
                        long parsed;
                        if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed))
                            throw new SimConfigException(lineNo, "'firstSeed' işaretsiz tamsayı olmalı: '" + value + "'");
                        firstSeed = parsed;
                        break;
                    default:
                        throw new SimConfigException(lineNo, "bilinmeyen anahtar: '" + key + "'");
                }
            }

            return new ExperimentConfig(levels, output, bots, previews, seeds, firstSeed);
        }

        /// <summary>Yalnız klasör yollarını değiştirir (komut satırı geçersiz kılması).</summary>
        public ExperimentConfig WithDirectories(string levelsDirectory, string outputDirectory)
        {
            return new ExperimentConfig(levelsDirectory, outputDirectory, Bots, Previews, Seeds, FirstSeed);
        }

        private static string[] SplitList(string value)
        {
            return value.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static int ParseInt(string value, int lineNo, string field, int min, int max)
        {
            int parsed;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed))
                throw new SimConfigException(lineNo, "'" + field + "' işaretsiz tamsayı olmalı: '" + value + "'");
            if (parsed < min || parsed > max)
                throw new SimConfigException(lineNo, "'" + field + "' " + min.ToString(CultureInfo.InvariantCulture) + " ile " + max.ToString(CultureInfo.InvariantCulture) + " arasında olmalı");
            return parsed;
        }
    }
}
