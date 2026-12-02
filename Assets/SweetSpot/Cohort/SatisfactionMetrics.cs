using System;
using System.Collections.Generic;

namespace SweetSpot.Cohort
{
    /// <summary>Ardışık iki seviyenin ritim cezası kaydı (§11.1).</summary>
    public sealed class RhythmReport
    {
        public RhythmReport(IReadOnlyList<string> penaltyPairs, IReadOnlyList<string> unverifiedLevels, int pairCount)
        {
            PenaltyPairs = penaltyPairs;
            UnverifiedLevels = unverifiedLevels;
            PairCount = pairCount;
        }

        /// <summary>"A -> B" biçiminde ceza alan çiftler; her biri 1 ceza puanı.</summary>
        public IReadOnlyList<string> PenaltyPairs { get; }

        /// <summary>Greedy kaydı olmadığı için doğrulanamayan seviyeler.</summary>
        public IReadOnlyList<string> UnverifiedLevels { get; }

        public int PairCount { get; }

        public int Penalty => PenaltyPairs.Count;
    }

    /// <summary>
    /// Tatmin proxy'leri (§11.1). Hepsi "proxy"dir; duygu ölçümü değil, gerçek oyuncu verisi değildir. Kutlama sıklığının
    /// yüksek olması tek başına iyi sayılmaz (başarıdan bağımsız ödül anti-hedeftir), bu yüzden sıralamada kullanılmaz.
    /// </summary>
    public static class SatisfactionMetrics
    {
        /// <summary>Hayal kırıklığı olayı: ardışık kayıp tam olarak eşiğe ulaştığında bir olay (uzun seri tek olay sayılır).</summary>
        public static bool IsFrustrationEvent(int consecutiveLossesAfter)
        {
            return consecutiveLossesAfter == CohortParams.FrustrationStreak;
        }

        /// <summary>100 denemede hayal kırıklığı olayı sayısı; deneme yoksa NaN.</summary>
        public static double FrustrationPer100(CohortResult r)
        {
            return r.Attempts == 0 ? double.NaN : r.FrustrationEvents * (double)CohortParams.FrustrationPerAttempts / r.Attempts;
        }

        /// <summary>Kurtarma anı oranı = telafiyle kazanılan / kabul edilen telafi; telafi yoksa NaN.</summary>
        public static double RescueMomentRatio(CohortResult r)
        {
            return CohortMetrics.Ratio(r.RescueWins, r.RescuesGranted);
        }

        /// <summary>Deneme başına kutlama anı sayısı; deneme yoksa NaN.</summary>
        public static double CelebrationPerAttempt(CohortResult r)
        {
            return CohortMetrics.Ratio(r.CelebrationMoments, r.Attempts);
        }

        /// <summary>Akış seviyesi oranı = telafisiz kazanılıp 1 &lt;= movesLeft &lt;= 3 olan deneme / deneme.</summary>
        public static double FlowRatio(CohortResult r)
        {
            return CohortMetrics.Ratio(r.FlowWins, r.Attempts);
        }

        /// <summary>Akış seviyesi denemesi: telafisiz kazanılmış ve kalan hamle eşik aralığında.</summary>
        public static bool IsFlowRecord(SimRecord record)
        {
            return record.Won && record.MovesLeft >= CohortParams.FlowMinMovesLeft && record.MovesLeft <= CohortParams.FlowMaxMovesLeft;
        }

        /// <summary>
        /// Kutlama anları (yalnız kayıttaki gerçek oyun olaylarından): kaskad derinliği eşik ve üstüyse 1, her booster
        /// etkinleştirmesi 1, kazanma 1. Değerler §5 C3: asıl değer + ByExtra[e] (derinlik için en büyüğü).
        /// </summary>
        /// <param name="extra">Verilen toplam ek hamle e = R + N.</param>
        public static int CelebrationMoments(SimRecord record, int extra, bool won)
        {
            if (extra < 0 || extra > record.MaxExtra) throw new ArgumentOutOfRangeException(nameof(extra));
            int depth = Math.Max(record.MaxCascadeDepth, record.MaxCascadeDepthByExtra[extra]);
            int boosters = record.BoostersActivated + record.BoostersActivatedByExtra[extra];
            int moments = boosters;
            if (depth >= CohortParams.CelebrationCascadeDepth) moments++;
            if (won) moments++;
            return moments;
        }

        /// <summary>
        /// Seviye ritmi: ardışık iki seviyenin Greedy telafisiz kazanma oranı ikisi de eşiğin altındaysa o çift 1 ceza puanı.
        /// Greedy kaydı olmayan seviye içeren çiftler sayılmaz ve "doğrulanamadı" listesine yazılır.
        /// </summary>
        public static RhythmReport Rhythm(RecordTable table, int preview)
        {
            List<string> penalties = new List<string>();
            List<string> unverified = new List<string>();
            double[] rates = new double[table.Levels.Count];
            for (int i = 0; i < rates.Length; i++)
            {
                rates[i] = table.BaseWinRate(table.Levels[i], CohortParams.RhythmBot, preview);
                if (double.IsNaN(rates[i])) unverified.Add(table.Levels[i]);
            }

            int pairs = 0;
            for (int i = 0; i + 1 < rates.Length; i++)
            {
                if (double.IsNaN(rates[i]) || double.IsNaN(rates[i + 1])) continue;
                pairs++;
                if (rates[i] < CohortParams.RhythmWinRate && rates[i + 1] < CohortParams.RhythmWinRate)
                    penalties.Add(table.Levels[i] + " -> " + table.Levels[i + 1]);
            }

            return new RhythmReport(penalties, unverified, pairs);
        }
    }
}
