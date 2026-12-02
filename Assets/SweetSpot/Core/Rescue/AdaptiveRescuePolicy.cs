namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Asıl öneri: adil telafi. Ücretsiz telafiyi bırakmak üzere olan ve bu seviyede ödeme yapmamış oyuncuya verir;
    /// ödeyen oyuncunun ödeme anını ücretsiz telafiyle yemez (ona reklam karşılığı telafi sunar).
    /// Kayıp anında (MovesLeft == 0, 1 &lt;= Remaining &lt;= NearMissUnits, bu denemede telafi yok) ve hedefin en çok yarısı kalmışken:
    /// FrustrationScore &gt;= FrustrationThreshold ve FreeRescuesInWindow &lt; MaxFreeRescuesPerWindow ve PaidContinuesOnLevel == 0
    /// ise Free(N), değilse RewardedAd(N). N = kalan 1-2 birimse 2, 3 birimse 3 (mutlak birim; TotalGoalUnits'e bölme yok).
    /// Deterministik; deneme sayısıyla artmaz. Gerekçe ve sınırlar: docs/adaptive-policy.md. Kural, gövde ve belgeler
    /// yapay zekâ destekli geliştirmeyle yazıldı.
    /// </summary>
    public sealed class AdaptiveRescuePolicy : IRescuePolicy
    {
        public string Name => "Adaptive";

        public RescueOffer Decide(in RescueContext c)
        {
            string decline;
            if (!RescueRules.IsLossMoment(in c, out decline)) return RescueOffer.Decline(decline);
            if ((long)c.RemainingGoalUnits * 2 > c.TotalGoalUnits) return RescueOffer.Decline("hedefin yarısından fazlası kaldı");
            int n = c.RemainingGoalUnits <= 2 ? 2 : 3;
            string left = RescueRules.Number(c.RemainingGoalUnits) + " kaldı: ";
            if (c.FrustrationScore >= RescueLimits.FrustrationThreshold && c.FreeRescuesInWindow < RescueLimits.MaxFreeRescuesPerWindow
                && c.PaidContinuesOnLevel == 0)
                return RescueOffer.Free(n, RescueRules.Number(c.ConsecutiveLossesOverall) + " kayıp üst üste; hedefe " + left + "ücretsiz +" + RescueRules.Number(n) + " hamle");
            return RescueOffer.RewardedAd(n, "Hedefe " + left + "reklam izle, +" + RescueRules.Number(n) + " hamle");
        }
    }
}
