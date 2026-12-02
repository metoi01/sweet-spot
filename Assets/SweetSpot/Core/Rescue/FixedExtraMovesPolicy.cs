namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Naif taban: kayıp anında (MovesLeft == 0, 1 &lt;= Remaining &lt;= NearMissUnits, bu denemede telafi yok) ücretsiz 3 hamle.
    /// Hayal kırıklığı ve pencere sınırına bakmaz: kar koruma kısıtı (2)'yi bilerek çiğner; ürün adayı değildir,
    /// "naif cömertliğin" maliyetini göstermek için karşılaştırma tabanıdır.
    /// </summary>
    public sealed class FixedExtraMovesPolicy : IRescuePolicy
    {
        public string Name => "FixedExtraMoves";

        public RescueOffer Decide(in RescueContext context)
        {
            string declineReason;
            if (!RescueRules.IsLossMoment(in context, out declineReason)) return RescueOffer.Decline(declineReason);
            return RescueOffer.Free(RescueRules.ReferenceExtraMoves,
                "Hedefe " + RescueRules.Number(context.RemainingGoalUnits) + " kaldı: ücretsiz +" + RescueRules.Number(RescueRules.ReferenceExtraMoves) + " hamle");
        }
    }
}
