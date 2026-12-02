namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Kar koruma kısıtlı aday: kayıp anında (MovesLeft == 0, 1 &lt;= Remaining &lt;= NearMissUnits, bu denemede telafi yok)
    /// ve FrustrationScore &gt;= FrustrationThreshold ve FreeRescuesInWindow &lt; MaxFreeRescuesPerWindow ise ücretsiz 3 hamle;
    /// değilse Decline.
    /// </summary>
    public sealed class FrustrationGatedPolicy : IRescuePolicy
    {
        public string Name => "FrustrationGated";

        public RescueOffer Decide(in RescueContext context)
        {
            string declineReason;
            if (!RescueRules.IsLossMoment(in context, out declineReason)) return RescueOffer.Decline(declineReason);
            if (context.FrustrationScore < RescueLimits.FrustrationThreshold)
                return RescueOffer.Decline("hayal kırıklığı eşiğinin altında");
            if (context.FreeRescuesInWindow >= RescueLimits.MaxFreeRescuesPerWindow)
                return RescueOffer.Decline("pencerede ücretsiz telafi sınırına ulaşıldı");
            return RescueOffer.Free(RescueRules.ReferenceExtraMoves,
                RescueRules.Number(context.ConsecutiveLossesOverall) + " kayıp üst üste; hedefe " + RescueRules.Number(context.RemainingGoalUnits)
                + " kaldı: ücretsiz +" + RescueRules.Number(RescueRules.ReferenceExtraMoves) + " hamle");
        }
    }
}
