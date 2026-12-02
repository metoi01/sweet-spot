using System;
using System.Collections.Generic;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Metrics
{
    /// <summary>Beceri duyarlılığı: aynı seviye ve önizlemede <c>WinRate(Greedy) - WinRate(Random)</c>.</summary>
    public sealed class SkillSensitivityRow
    {
        public SkillSensitivityRow(string level, int preview, double greedyWinRate, double randomWinRate)
        {
            Level = level;
            Preview = preview;
            GreedyWinRate = greedyWinRate;
            RandomWinRate = randomWinRate;
        }

        public string Level { get; }

        public int Preview { get; }

        public double GreedyWinRate { get; }

        public double RandomWinRate { get; }

        /// <summary>Sıfıra yakınsa sonuç beceriden çok şansa bağlıdır.</summary>
        public double Difference => GreedyWinRate - RandomWinRate;
    }

    /// <summary>Ritim raporu: ardışık iki seviyenin Greedy kazanma oranı da 0,4'ten küçük.</summary>
    public sealed class RhythmPair
    {
        public RhythmPair(int preview, string firstLevel, string secondLevel, double firstWinRate, double secondWinRate)
        {
            Preview = preview;
            FirstLevel = firstLevel;
            SecondLevel = secondLevel;
            FirstWinRate = firstWinRate;
            SecondWinRate = secondWinRate;
        }

        public int Preview { get; }

        public string FirstLevel { get; }

        public string SecondLevel { get; }

        public double FirstWinRate { get; }

        public double SecondWinRate { get; }
    }

    /// <summary>Ham kayıtları hücre (seviye x bot x önizleme) metriklerine çevirir. Sıra: kayıtların ilk görünüş sırası.</summary>
    public static class MetricsAggregator
    {
        /// <summary>Ritim eşiği: Greedy kazanma oranı bunun altındaysa seviye "zor" sayılır (VARSAYIM, §5/§11.1). Karşılaştırma tamsayıdır: kazanma * 10 &lt; N * 4.</summary>
        public const int RhythmThresholdPercent = 40;

        public static IReadOnlyList<LevelMetrics> Aggregate(IReadOnlyList<GameRecord> records)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            List<string> keys = new List<string>();
            List<List<GameRecord>> groups = new List<List<GameRecord>>();
            for (int i = 0; i < records.Count; i++)
            {
                GameRecord r = records[i];
                string key = r.Level + "\n" + r.Bot + "\n" + r.Preview.ToString(System.Globalization.CultureInfo.InvariantCulture);
                int index = IndexOf(keys, key);
                if (index < 0)
                {
                    keys.Add(key);
                    groups.Add(new List<GameRecord>());
                    index = keys.Count - 1;
                }

                groups[index].Add(r);
            }

            List<LevelMetrics> result = new List<LevelMetrics>(groups.Count);
            for (int g = 0; g < groups.Count; g++) result.Add(Compute(groups[g]));
            return result;
        }

        /// <summary>Tek hücrenin kayıtlarından metrik; kayıtlar aynı (seviye, bot, önizleme) olmalıdır.</summary>
        public static LevelMetrics Compute(IReadOnlyList<GameRecord> cell)
        {
            if (cell == null) throw new ArgumentNullException(nameof(cell));
            if (cell.Count == 0) throw new ArgumentException("hücrede kayıt yok", nameof(cell));
            GameRecord first = cell[0];
            int wins = 0;
            int movesLeftSum = 0;
            int flow = 0;
            int nearMiss = 0;
            int probeWins = 0;
            int[] histogram = new int[LevelMetrics.LossBucketLabels.Count];
            for (int i = 0; i < cell.Count; i++)
            {
                GameRecord r = cell[i];
                if (!string.Equals(r.Level, first.Level, StringComparison.Ordinal) || !string.Equals(r.Bot, first.Bot, StringComparison.Ordinal) || r.Preview != first.Preview)
                    throw new ArgumentException("hücredeki kayıtlar aynı (seviye, bot, önizleme) olmalı", nameof(cell));
                if (r.Won)
                {
                    wins++;
                    movesLeftSum += r.MovesLeft;
                    if (r.MovesLeft >= LevelMetrics.FlowMinMovesLeft && r.MovesLeft <= LevelMetrics.FlowMaxMovesLeft) flow++;
                    continue;
                }

                histogram[BucketOf(r.RemainingUnits)]++;
                if (r.RemainingUnits <= LevelMetrics.NearMissUnits)
                {
                    nearMiss++;
                    if (r.MinExtraMovesToWin >= 1 && r.MinExtraMovesToWin <= LevelMetrics.ProbeExtraMoves) probeWins++;
                }
            }

            return new LevelMetrics(first.Level, first.Bot, first.Preview, cell.Count, wins, movesLeftSum, flow, nearMiss, probeWins, histogram);
        }

        /// <summary>Greedy ve Random'ın ikisi de olan hücrelerde beceri duyarlılığı; sıra Greedy hücrelerinin sırasıdır.</summary>
        public static IReadOnlyList<SkillSensitivityRow> SkillSensitivity(IReadOnlyList<LevelMetrics> metrics)
        {
            if (metrics == null) throw new ArgumentNullException(nameof(metrics));
            List<SkillSensitivityRow> rows = new List<SkillSensitivityRow>();
            for (int i = 0; i < metrics.Count; i++)
            {
                LevelMetrics greedy = metrics[i];
                if (!string.Equals(greedy.Bot, GreedyBot.BotName, StringComparison.Ordinal)) continue;
                for (int j = 0; j < metrics.Count; j++)
                {
                    LevelMetrics random = metrics[j];
                    if (!string.Equals(random.Bot, RandomBot.BotName, StringComparison.Ordinal)) continue;
                    if (!string.Equals(random.Level, greedy.Level, StringComparison.Ordinal) || random.Preview != greedy.Preview) continue;
                    rows.Add(new SkillSensitivityRow(greedy.Level, greedy.Preview, greedy.WinRate, random.WinRate));
                    break;
                }
            }

            return rows;
        }

        /// <summary>
        /// Ritim raporu: her önizleme derinliğinde, seviye sırasıyla ardışık iki seviyenin Greedy kazanma oranı da
        /// %<see cref="RhythmThresholdPercent"/>'in altındaysa çift listelenir. Boş değilse seviye sırası (paket c) gözden geçirilmelidir.
        /// </summary>
        public static IReadOnlyList<RhythmPair> RhythmPairs(IReadOnlyList<LevelMetrics> metrics)
        {
            if (metrics == null) throw new ArgumentNullException(nameof(metrics));
            List<int> previews = new List<int>();
            for (int i = 0; i < metrics.Count; i++)
            {
                if (string.Equals(metrics[i].Bot, GreedyBot.BotName, StringComparison.Ordinal) && !previews.Contains(metrics[i].Preview)) previews.Add(metrics[i].Preview);
            }

            List<RhythmPair> pairs = new List<RhythmPair>();
            for (int p = 0; p < previews.Count; p++)
            {
                LevelMetrics previous = null;
                for (int i = 0; i < metrics.Count; i++)
                {
                    LevelMetrics current = metrics[i];
                    if (!string.Equals(current.Bot, GreedyBot.BotName, StringComparison.Ordinal) || current.Preview != previews[p]) continue;
                    if (previous != null && IsHard(previous) && IsHard(current))
                        pairs.Add(new RhythmPair(current.Preview, previous.Level, current.Level, previous.WinRate, current.WinRate));
                    previous = current;
                }
            }

            return pairs;
        }

        internal static bool IsHard(LevelMetrics m)
        {
            return (long)m.Wins * 100 < (long)m.Games * RhythmThresholdPercent;
        }

        private static int BucketOf(int remainingUnits)
        {
            if (remainingUnits <= 1) return 0;
            if (remainingUnits == 2) return 1;
            if (remainingUnits == 3) return 2;
            if (remainingUnits <= 5) return 3;
            if (remainingUnits <= 10) return 4;
            return 5;
        }

        private static int IndexOf(List<string> keys, string key)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                if (string.Equals(keys[i], key, StringComparison.Ordinal)) return i;
            }

            return -1;
        }
    }
}
