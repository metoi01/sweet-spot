using System;

namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Varsayılan sinyal: min(100, 25 * üstüsteKayıp + 10 * penceredekiKılPayıKayıp). Katsayılar VARSAYIM.
    /// </summary>
    public sealed class LossStreakSignals : IPlayerSignals
    {
        public const int PerConsecutiveLoss = 25;
        public const int PerNearMissLoss = 10;

        public int FrustrationScore(int consecutiveLossesOverall, int nearMissLossesInWindow)
        {
            if (consecutiveLossesOverall < 0) throw new ArgumentOutOfRangeException(nameof(consecutiveLossesOverall));
            if (nearMissLossesInWindow < 0) throw new ArgumentOutOfRangeException(nameof(nearMissLossesInWindow));
            long score = (long)PerConsecutiveLoss * consecutiveLossesOverall + (long)PerNearMissLoss * nearMissLossesInWindow;
            return score > 100 ? 100 : (int)score;
        }
    }
}
