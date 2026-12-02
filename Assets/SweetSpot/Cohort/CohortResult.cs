using System;

namespace SweetSpot.Cohort
{
    /// <summary>Raporlanan ölçütler (proxy; simüle, gerçek veri değil).</summary>
    public enum CohortMetric
    {
        D1 = 0,
        D7 = 1,
        Arpdau = 2,
        AttemptWinRate = 3,
        ContinueConversion = 4,
        AdAcceptance = 5,
        FrustrationPer100 = 6,
        RescueMomentRatio = 7,
        CelebrationPerAttempt = 8,
        FlowRatio = 9,

        /// <summary>3. günün başında oynayan oran. Koşudan SONRA eklendi (D7 tam ölçekte sabit 0 çıktığı için); hükme katılmaz.</summary>
        D3 = 10
    }

    /// <summary>Bir kohort koşusunun toplamları. Alanlar sayaçtır; türetilmiş ölçütler <see cref="CohortMetrics"/>'tedir.</summary>
    public sealed class CohortResult
    {
        public CohortResult(int players, int days)
        {
            if (players < 1) throw new ArgumentOutOfRangeException(nameof(players));
            if (days < 1) throw new ArgumentOutOfRangeException(nameof(days));
            Players = players;
            Days = days;
            ActiveAtDayStart = new long[days + 1];
        }

        public readonly int Players, Days;

        /// <summary>[n] = n. günün başında hâlâ oynayan oyuncu sayısı (n = 0..Days); gün 0 = kuruluş günü.</summary>
        public readonly long[] ActiveAtDayStart;

        public long Attempts, BaseWins, Wins, Losses;

        /// <summary>Göreli birim: ücretli devam = 1, reklam = r_ad.</summary>
        public double Revenue, RevenueContinue, RevenueAd;

        /// <summary>Politikanın teklifi (Kind != None) sayıları.</summary>
        public long RescueOffers, FreeRescueOffers, AdRescueOffers, AdRescuesAccepted;

        /// <summary>Kabul edilen telafi (ücretsiz + kabul edilen reklam) ve onunla kazanılan denemeler.</summary>
        public long RescuesGranted, RescueWins;

        public long ContinuesOffered, ContinuesTaken, ContinueWins;

        public long FrustrationEvents, FlowWins, CelebrationMoments;

        /// <summary>Kayıptan sonra ayrılanlar ve günlük doğal ayrılanlar.</summary>
        public long LossLeaves, DailyLeaves;

        /// <summary>n. günün başında oynayan oran (n = 0..Days).</summary>
        public double Retention(int day)
        {
            if (day < 0 || day > Days) throw new ArgumentOutOfRangeException(nameof(day), "gün 0..Days olmalı");
            return ActiveAtDayStart[day] / (double)Players;
        }

        /// <summary>Gün başında oynayan oyuncu-gün sayısı (gün 0..Days-1).</summary>
        public long ActivePlayerDays
        {
            get
            {
                long sum = 0;
                for (int d = 0; d < Days; d++) sum += ActiveAtDayStart[d];
                return sum;
            }
        }
    }

    /// <summary>Ölçüt seçici: <see cref="CohortResult"/> -> sayı. Tanımsız oran NaN.</summary>
    public static class CohortMetrics
    {
        public static double Value(CohortMetric metric, CohortResult r)
        {
            switch (metric)
            {
                case CohortMetric.D1: return r.Retention(1);
                case CohortMetric.D3: return r.Retention(3);
                case CohortMetric.D7: return r.Retention(7);
                case CohortMetric.Arpdau:
                {
                    long days = r.ActivePlayerDays;
                    return days == 0 ? double.NaN : r.Revenue / days;
                }
                case CohortMetric.AttemptWinRate: return Ratio(r.Wins, r.Attempts);
                case CohortMetric.ContinueConversion: return Ratio(r.ContinuesTaken, r.ContinuesOffered);
                case CohortMetric.AdAcceptance: return Ratio(r.AdRescuesAccepted, r.AdRescueOffers);
                case CohortMetric.FrustrationPer100: return SatisfactionMetrics.FrustrationPer100(r);
                case CohortMetric.RescueMomentRatio: return SatisfactionMetrics.RescueMomentRatio(r);
                case CohortMetric.CelebrationPerAttempt: return SatisfactionMetrics.CelebrationPerAttempt(r);
                case CohortMetric.FlowRatio: return SatisfactionMetrics.FlowRatio(r);
                default: throw new ArgumentOutOfRangeException(nameof(metric));
            }
        }

        public static string Name(CohortMetric metric)
        {
            switch (metric)
            {
                case CohortMetric.D1: return "D1";
                case CohortMetric.D3: return "D3";
                case CohortMetric.D7: return "D7";
                case CohortMetric.Arpdau: return "ARPDAU proxy";
                case CohortMetric.AttemptWinRate: return "deneme kazanma oranı";
                case CohortMetric.ContinueConversion: return "ücretli devam dönüşümü";
                case CohortMetric.AdAcceptance: return "reklam telafisi kabulü";
                case CohortMetric.FrustrationPer100: return "hayal kırıklığı sıklığı (100 denemede)";
                case CohortMetric.RescueMomentRatio: return "kurtarma anı oranı";
                case CohortMetric.CelebrationPerAttempt: return "kutlama anı (deneme başına)";
                case CohortMetric.FlowRatio: return "akış seviyesi oranı";
                default: throw new ArgumentOutOfRangeException(nameof(metric));
            }
        }

        internal static double Ratio(long numerator, long denominator)
        {
            return denominator == 0 ? double.NaN : numerator / (double)denominator;
        }
    }
}
