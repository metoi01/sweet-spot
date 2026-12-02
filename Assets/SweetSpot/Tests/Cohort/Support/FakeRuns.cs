using System.Collections.Generic;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Elle kurulmuş koşu sonuçları: duyarlılık ve Çatışma mantığını modelden bağımsız sınamak için.</summary>
    internal static class FakeRuns
    {
        public const int Players = 1000;

        /// <summary>Yedi günlük, 1000 oyunculu koşu: D7 = d7Active/1000; ARPDAU = revenue / (7·1000).</summary>
        public static CohortResult Result(long d7Active, double revenue, long frustrationEvents, long attempts = 1000)
        {
            CohortResult r = new CohortResult(Players, 7);
            for (int d = 0; d <= 7; d++) r.ActiveAtDayStart[d] = d < 7 ? Players : d7Active;
            r.Revenue = revenue;
            r.Attempts = attempts;
            r.FrustrationEvents = frustrationEvents;
            return r;
        }

        /// <summary>Tekrarlar arası ortak gürültü (eşli tasarımda fark sabit kalır).</summary>
        public static readonly int[] Jitter = { -4, 3, 0, 2, -1 };

        /// <summary>İki politikalı ("None" ve <paramref name="policyName"/>) 5 tekrarlı RunSet; farklar sabit.</summary>
        public static RunSet Pair(string policyName, long d7None, long d7Policy, double revenueNone, double revenuePolicy, long frustNone, long frustPolicy)
        {
            CohortResult[] none = new CohortResult[Jitter.Length];
            CohortResult[] pol = new CohortResult[Jitter.Length];
            for (int r = 0; r < Jitter.Length; r++)
            {
                none[r] = Result(d7None + Jitter[r], revenueNone + Jitter[r], frustNone + Jitter[r]);
                pol[r] = Result(d7Policy + Jitter[r], revenuePolicy + Jitter[r], frustPolicy + Jitter[r]);
            }

            return new RunSet(new[] { "None", policyName }, new[] { none, pol });
        }

        /// <summary>Farkı tekrardan tekrara zıplayan (aralığı sıfırı kapsayan) RunSet: D7 farkı +30/-30 dönüşümlü.</summary>
        public static RunSet NoisyPair(string policyName)
        {
            CohortResult[] none = new CohortResult[5];
            CohortResult[] pol = new CohortResult[5];
            for (int r = 0; r < 5; r++)
            {
                none[r] = Result(500, 3000, 40);
                pol[r] = Result(r % 2 == 0 ? 530 : 470, r % 2 == 0 ? 3300 : 2700, r % 2 == 0 ? 60 : 20);
            }

            return new RunSet(new[] { "None", policyName }, new[] { none, pol });
        }

        public static List<double> Doubles(params double[] values)
        {
            return new List<double>(values);
        }
    }
}
