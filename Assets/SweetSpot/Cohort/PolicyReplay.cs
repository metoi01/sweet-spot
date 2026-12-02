using System;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;

namespace SweetSpot.Cohort
{
    /// <summary>Bir oyuncunun karar olasılıkları ve gelir değerleri (parametreler <see cref="CohortParams"/>'tan).</summary>
    public readonly struct ReplayChoices
    {
        public ReplayChoices(double adAcceptance, double adValue, double continueNear, double continueFar)
        {
            AdAcceptance = adAcceptance;
            AdValue = adValue;
            ContinueNear = continueNear;
            ContinueFar = continueFar;
        }

        /// <summary>p_ad: reklam telafisini kabul olasılığı.</summary>
        public readonly double AdAcceptance;

        /// <summary>r_ad: reklam değeri (ücretli devam = 1).</summary>
        public readonly double AdValue;

        /// <summary>b_near: ikinci teklif anında kıl payı durumda ücretli devam alma olasılığı.</summary>
        public readonly double ContinueNear;

        /// <summary>b_far: ikinci teklif anında uzak durumda ücretli devam alma olasılığı.</summary>
        public readonly double ContinueFar;

        public static ReplayChoices From(CohortParams p)
        {
            return new ReplayChoices(p.PAd, p.RAd, p.BNear, p.BFar);
        }
    }

    /// <summary>Tek denemenin yeniden oynatma sonucu.</summary>
    public readonly struct ReplayOutcome
    {
        public ReplayOutcome(bool baseWon, bool won, RescueKind offeredKind, int offeredMoves, bool rescueGranted,
            int rescueMoves, bool continueOffered, bool continueTaken, bool wonByRescue, bool wonByContinue,
            int extraMoves, double revenue, int celebrationMoments)
        {
            BaseWon = baseWon;
            Won = won;
            OfferedKind = offeredKind;
            OfferedMoves = offeredMoves;
            RescueGranted = rescueGranted;
            RescueMoves = rescueMoves;
            ContinueOffered = continueOffered;
            ContinueTaken = continueTaken;
            WonByRescue = wonByRescue;
            WonByContinue = wonByContinue;
            ExtraMoves = extraMoves;
            Revenue = revenue;
            CelebrationMoments = celebrationMoments;
        }

        /// <summary>Kayıttaki telafisiz sonuç.</summary>
        public readonly bool BaseWon;

        /// <summary>Politika ve ücretli devamla sonuçlanan kazanma.</summary>
        public readonly bool Won;

        /// <summary>Politikanın teklifi (None = politika vermedi ya da sorulmadı).</summary>
        public readonly RescueKind OfferedKind;

        /// <summary>Oturumun kırptığı ek hamle (teklif yoksa 0).</summary>
        public readonly int OfferedMoves;

        /// <summary>Teklif kabul edildi (Free her zaman; RewardedAd olasılıkla).</summary>
        public readonly bool RescueGranted;

        /// <summary>R: kabul edilen telafinin hamlesi (yoksa 0).</summary>
        public readonly int RescueMoves;

        public readonly bool ContinueOffered, ContinueTaken;

        public readonly bool WonByRescue, WonByContinue;

        /// <summary>e = R + N (N yalnız devam alındıysa): kayıttan çözülen toplam ek hamle.</summary>
        public readonly int ExtraMoves;

        /// <summary>Göreli birim: reklam = r_ad, ücretli devam = 1.</summary>
        public readonly double Revenue;

        /// <summary>Kutlama anları (§11.1): kaskad >= 3, booster etkinleştirmeleri, kazanma.</summary>
        public readonly int CelebrationMoments;
    }

    /// <summary>
    /// Politikasız kaydı gerçek <see cref="IRescuePolicy"/> ile yeniden oynatır (iç mantık kopyası yok; politikayı yalnız çağırır).
    /// Çözüm (§5): toplam ek hamle e = R (kabul edilen telafi) + N (alınan devam); ikinci teklif anındaki durum
    /// <c>remainingByExtra[R]</c>'dan okunur; <c>minExtraMovesToWin != -1 &amp;&amp; minExtraMovesToWin &lt;= e</c> ise kazanılır.
    /// VARSAYIM: telafiden sonra oyuncu botla aynı oynar. Ücretli devam hiçbir politikada kaldırılmaz; N = 0 (seviyede
    /// <c>continue: 0</c>) ise sunulmaz. Rastgele karar yok: kabul sayıları çağıranın verdiği [0,1) sayılarla verilir.
    /// </summary>
    public sealed class PolicyReplay
    {
        private readonly IRescuePolicy policy;
        private readonly IPlayerSignals signals;

        public PolicyReplay(IRescuePolicy policy, IPlayerSignals signals)
        {
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (signals == null) throw new ArgumentNullException(nameof(signals));
            this.policy = policy;
            this.signals = signals;
        }

        public string PolicyName => policy.Name;

        /// <param name="record">Telafisiz kayıt.</param>
        /// <param name="history">Oyuncunun önceki denemelerden gelen sayaçları (oturumun okuduğu aynı yapı).</param>
        /// <param name="adUnit">[0,1): reklam kabul kararı; adUnit &lt; p_ad ise kabul.</param>
        /// <param name="continueUnit">[0,1): devam alma kararı; continueUnit &lt; b_near ya da b_far ise alınır.</param>
        public ReplayOutcome Replay(SimRecord record, in AttemptHistory history, in ReplayChoices choices, double adUnit, double continueUnit)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));

            if (record.Won)
            {
                // Oturum gibi: kazanılmışken politika çağrılmaz.
                return new ReplayOutcome(true, true, RescueKind.None, 0, false, 0, false, false, false, false, 0, 0.0,
                    SatisfactionMetrics.CelebrationMoments(record, 0, true));
            }

            int frustration = signals.FrustrationScore(history.ConsecutiveLossesOverall, history.NearMissLossesInWindow);
            if (frustration < 0) frustration = 0;
            if (frustration > 100) frustration = 100;
            RescueContext context = new RescueContext(record.Level, record.MovesUsed + record.MovesLeft, 0, record.TotalUnits,
                record.RemainingUnits, history.AttemptIndex, history.ConsecutiveLossesOnLevel, history.ConsecutiveLossesOverall,
                0, history.FreeRescuesInWindow, history.PaidContinuesOnLevel, frustration);

            RescueOffer offer = policy.Decide(in context);
            RescueKind offeredKind = offer.Kind;
            int offeredMoves = 0;
            bool granted = false;
            int rescueMoves = 0;
            bool won = false;
            bool wonByRescue = false;
            double revenue = 0.0;

            if (offeredKind != RescueKind.None)
            {
                // Oturumun kırpması: [1, MaxExtraMoves].
                offeredMoves = Math.Max(1, Math.Min(offer.ExtraMoves, RescueLimits.MaxExtraMoves));
                // Ücretsiz telafi her zaman kabul edilir (VARSAYIM: maliyetsiz); reklam telafisi p_ad olasılığıyla.
                granted = offeredKind == RescueKind.Free || adUnit < choices.AdAcceptance;
                if (granted)
                {
                    rescueMoves = offeredMoves;
                    if (offeredKind == RescueKind.RewardedAd) revenue += choices.AdValue;
                    if (record.MinExtraMovesToWin != -1 && record.MinExtraMovesToWin <= rescueMoves)
                    {
                        won = true;
                        wonByRescue = true;
                    }
                }
            }

            int extra = rescueMoves;
            bool continueOffered = false;
            bool continueTaken = false;
            bool wonByContinue = false;
            if (!won)
            {
                int n = record.ContinueMoves;
                if (n > 0)
                {
                    continueOffered = true;
                    // İkinci teklif anındaki durum: telafiden sonraki kalan birim (kıl payı mı, uzak mı).
                    bool near = record.RemainingByExtra[rescueMoves] <= RescueLimits.NearMissUnits;
                    double probability = near ? choices.ContinueNear : choices.ContinueFar;
                    if (continueUnit < probability)
                    {
                        continueTaken = true;
                        extra = rescueMoves + n;
                        revenue += CohortParams.PaidContinueValue;
                        if (record.MinExtraMovesToWin != -1 && record.MinExtraMovesToWin <= extra)
                        {
                            won = true;
                            wonByContinue = true;
                        }
                    }
                }
            }

            return new ReplayOutcome(false, won, offeredKind, offeredMoves, granted, rescueMoves, continueOffered, continueTaken,
                wonByRescue, wonByContinue, extra, revenue, SatisfactionMetrics.CelebrationMoments(record, extra, won));
        }
    }
}
