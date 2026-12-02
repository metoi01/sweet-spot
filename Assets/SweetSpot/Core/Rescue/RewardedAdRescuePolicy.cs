namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Gelir-nötr/pozitif aday: kayıp anında (MovesLeft == 0, 1 &lt;= Remaining &lt;= NearMissUnits, bu denemede telafi yok)
    /// reklam karşılığı 3 hamle; değilse Decline. Hiçbir zaman ücretsiz telafi vermez.
    /// </summary>
    public sealed class RewardedAdRescuePolicy : IRescuePolicy
    {
        public string Name => "RewardedAd";

        public RescueOffer Decide(in RescueContext context)
        {
            string declineReason;
            if (!RescueRules.IsLossMoment(in context, out declineReason)) return RescueOffer.Decline(declineReason);
            return RescueOffer.RewardedAd(RescueRules.ReferenceExtraMoves,
                "Hedefe " + RescueRules.Number(context.RemainingGoalUnits) + " kaldı: reklam izle, +" + RescueRules.Number(RescueRules.ReferenceExtraMoves) + " hamle");
        }
    }
}
