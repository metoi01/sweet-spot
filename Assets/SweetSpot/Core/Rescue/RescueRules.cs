using System.Globalization;

namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Referans politikaların paylaştığı "kayıp anı" kuralı:
    /// MovesLeft == 0, 1 &lt;= RemainingGoalUnits &lt;= NearMissUnits, RescuesGrantedThisAttempt == 0.
    /// </summary>
    internal static class RescueRules
    {
        /// <summary>Referans politikaların verdiği ek hamle sayısı (tasarım belgesi §4).</summary>
        public const int ReferenceExtraMoves = 3;

        /// <summary>
        /// Kayıp anı değilse false döner ve nedenini <paramref name="declineReason"/>'a yazar; kayıp anıysa true.
        /// </summary>
        public static bool IsLossMoment(in RescueContext c, out string declineReason)
        {
            if (c.RemainingGoalUnits == 0)
            {
                declineReason = "hedef tamamlandı";
                return false;
            }

            if (c.MovesLeft > 0)
            {
                declineReason = "hamle henüz bitmedi";
                return false;
            }

            if (c.RescuesGrantedThisAttempt != 0)
            {
                declineReason = "bu denemede telafi zaten verildi";
                return false;
            }

            if (c.RemainingGoalUnits > RescueLimits.NearMissUnits)
            {
                declineReason = "hedefe " + Number(c.RemainingGoalUnits) + " kaldı: kıl payı değil";
                return false;
            }

            declineReason = null;
            return true;
        }

        public static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
