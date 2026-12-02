using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Elle kurulmuş kayıtlar ve sentetik CSV üreticisi (gerçek Sim çıktısı değildir).</summary>
    internal static class TestRecords
    {
        public static readonly string[] Header = RecordTable.RequiredColumns;

        /// <summary>E_max+1 = MaxExtraMoves + 1 + n uzunlukta dizi: önek, sonra son değerin tekrarı.</summary>
        public static int[] Pad(int n, params int[] prefix)
        {
            int length = RescueLimits.MaxExtraMoves + 1 + n;
            int[] values = new int[length];
            for (int i = 0; i < length; i++) values[i] = i < prefix.Length ? prefix[i] : prefix[prefix.Length - 1];
            return values;
        }

        public static int[] Zeros(int n)
        {
            return new int[RescueLimits.MaxExtraMoves + 1 + n];
        }

        public static int FirstZero(int[] remaining)
        {
            for (int i = 0; i < remaining.Length; i++)
            {
                if (remaining[i] == 0) return i;
            }

            return -1;
        }

        /// <summary>Telafisiz kaybedilmiş kayıt; minExtraMovesToWin remaining'den türetilir.</summary>
        public static SimRecord Lost(string level, string bot, long seed, int[] remaining, int total = 10, int moves = 20, int depth = 0,
            int boosters = 0, int[] depthByExtra = null, int[] boostersByExtra = null, int preview = 2)
        {
            int n = remaining.Length - 1 - RescueLimits.MaxExtraMoves;
            return new SimRecord(0, level, bot, preview, seed, false, moves, 0, remaining[0], total, FirstZero(remaining), remaining,
                depth, boosters, depthByExtra ?? Zeros(n), boostersByExtra ?? Zeros(n));
        }

        public static SimRecord Won(string level, string bot, long seed, int n = 5, int movesLeft = 2, int total = 10, int moves = 20,
            int preview = 2, int depth = 0, int boosters = 0)
        {
            return new SimRecord(0, level, bot, preview, seed, true, moves - movesLeft, movesLeft, 0, total, 0, Zeros(n), depth, boosters, Zeros(n), Zeros(n));
        }

        public static RecordTable TableOf(params SimRecord[] records)
        {
            return RecordTable.FromRecords(records);
        }

        /// <summary>Her (seviye, bot) için <paramref name="copies"/> kayıt (farklı tohum) içeren tablo; preview 2.</summary>
        public static RecordTable Uniform(string[] levels, Func<string, string, long, SimRecord> make, int copies = 3)
        {
            List<SimRecord> list = new List<SimRecord>();
            for (int l = 0; l < levels.Length; l++)
            {
                for (int b = 0; b < 2; b++)
                {
                    string bot = b == 0 ? "Random" : "Greedy";
                    for (int c = 0; c < copies; c++) list.Add(make(levels[l], bot, c));
                }
            }

            return RecordTable.FromRecords(list);
        }

        /// <summary>Hep kaybedilen, hep kıl payı (kalan 2) ve ek hamleyle de kazanılamayan kayıtlar.</summary>
        public static RecordTable AllLossNear(params string[] levels)
        {
            return Uniform(levels, (lv, bot, seed) => Lost(lv, bot, seed, Pad(5, 2)));
        }

        public static RecordTable AllWin(int movesLeft, params string[] levels)
        {
            return Uniform(levels, (lv, bot, seed) => Won(lv, bot, seed, 5, movesLeft));
        }

        // ---------------------------------------------------------------- sentetik CSV

        /// <summary>
        /// Deterministik sentetik §5 CSV'si (CounterRng ile). Seviye zorluğu artar; Random Greedy'den zayıftır; preview 2 biraz kolay.
        /// <paramref name="continueZeroLevel"/> (0 tabanlı) seviyede continue: 0 (E_max = 5). GERÇEK SİM ÇIKTISI DEĞİLDİR.
        /// </summary>
        public static string SyntheticCsv(int levels, int seedsPerGroup, int continueZeroLevel = -1)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.Append(string.Join(",", Header)).Append('\n');
            string[] bots = { "Random", "Greedy" };
            int[] previews = { 0, 2 };
            for (int l = 0; l < levels; l++)
            {
                string id = (l + 1).ToString("00", inv);
                int n = l == continueZeroLevel ? 0 : 5;
                int moves = 20 + (l % 2) * 5;
                int total = 10 + (l % 3) * 5;
                for (int b = 0; b < bots.Length; b++)
                {
                    for (int p = 0; p < previews.Length; p++)
                    {
                        for (int seed = 0; seed < seedsPerGroup; seed++)
                        {
                            ulong h = CounterRng.At(CounterRng.At(CounterRng.At(CounterRng.At(1000UL + (ulong)l, (ulong)b), (ulong)p), (ulong)seed), 7UL);
                            double winP = 0.85 - 0.12 * l;
                            if (b == 0) winP *= 0.6;
                            if (previews[p] == 2) winP += 0.04;
                            bool won = U(h, 0) < winP;
                            int length = RescueLimits.MaxExtraMoves + 1 + n;
                            int[] remaining = new int[length];
                            int[] depthBy = new int[length];
                            int[] boostBy = new int[length];
                            int movesLeft = 0, remaining0 = 0;
                            if (won)
                            {
                                movesLeft = (int)(U(h, 1) * 7);
                            }
                            else
                            {
                                remaining0 = 1 + (int)(U(h, 2) * total * 0.7);
                                if (remaining0 > total) remaining0 = total;
                                remaining[0] = remaining0;
                                for (int e = 1; e < length; e++)
                                {
                                    int dec = (int)(U(h, 10 + (ulong)e) * 3.2);
                                    remaining[e] = Math.Max(0, remaining[e - 1] - dec);
                                    depthBy[e] = depthBy[e - 1] + (U(h, 40 + (ulong)e) < 0.12 ? 1 : 0);
                                    boostBy[e] = boostBy[e - 1] + (U(h, 70 + (ulong)e) < 0.2 ? 1 : 0);
                                }
                            }

                            int minExtra = won ? 0 : FirstZero(remaining);
                            int depth = (int)(U(h, 3) * 6);
                            int boosters = (int)(U(h, 4) * 4);
                            sb.Append(id).Append(',').Append(bots[b]).Append(',').Append(previews[p].ToString(inv)).Append(',')
                              .Append(seed.ToString(inv)).Append(',').Append(won ? "1" : "0").Append(',')
                              .Append((moves - movesLeft).ToString(inv)).Append(',').Append(movesLeft.ToString(inv)).Append(',')
                              .Append(remaining0.ToString(inv)).Append(',').Append(total.ToString(inv)).Append(',').Append(minExtra.ToString(inv)).Append(',')
                              .Append(Join(remaining)).Append(',').Append(depth.ToString(inv)).Append(',').Append(boosters.ToString(inv)).Append(',')
                              .Append(Join(depthBy)).Append(',').Append(Join(boostBy)).Append('\n');
                        }
                    }
                }
            }

            return sb.ToString();
        }

        private static double U(ulong h, ulong k)
        {
            return CohortRng.Unit(CounterRng.At(h, k));
        }

        private static string Join(int[] values)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(values[i].ToString(CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }
    }
}
