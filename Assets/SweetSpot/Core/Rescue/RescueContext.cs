using System;

namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Politikanın gördüğü, oyuncunun da gördüğü özet. Tahtayı, tohumu, RNG'yi ve saati içermez.
    /// Geçersiz değerde <see cref="ArgumentOutOfRangeException"/> verir.
    /// </summary>
    public readonly struct RescueContext
    {
        public RescueContext(string levelId, int totalMoves, int movesLeft, int totalGoalUnits,
            int remainingGoalUnits, int attemptIndex, int consecutiveLossesOnLevel,
            int consecutiveLossesOverall, int rescuesGrantedThisAttempt, int freeRescuesInWindow,
            int paidContinuesOnLevel, int frustrationScore)
        {
            if (levelId == null) throw new ArgumentNullException(nameof(levelId));
            if (totalMoves < 1) throw new ArgumentOutOfRangeException(nameof(totalMoves));
            if (movesLeft < 0) throw new ArgumentOutOfRangeException(nameof(movesLeft));
            if (totalGoalUnits < 1) throw new ArgumentOutOfRangeException(nameof(totalGoalUnits));
            if (remainingGoalUnits < 0 || remainingGoalUnits > totalGoalUnits) throw new ArgumentOutOfRangeException(nameof(remainingGoalUnits));
            if (attemptIndex < 0) throw new ArgumentOutOfRangeException(nameof(attemptIndex));
            if (consecutiveLossesOnLevel < 0) throw new ArgumentOutOfRangeException(nameof(consecutiveLossesOnLevel));
            if (consecutiveLossesOverall < 0) throw new ArgumentOutOfRangeException(nameof(consecutiveLossesOverall));
            if (rescuesGrantedThisAttempt < 0) throw new ArgumentOutOfRangeException(nameof(rescuesGrantedThisAttempt));
            if (freeRescuesInWindow < 0) throw new ArgumentOutOfRangeException(nameof(freeRescuesInWindow));
            if (paidContinuesOnLevel < 0) throw new ArgumentOutOfRangeException(nameof(paidContinuesOnLevel));
            if (frustrationScore < 0 || frustrationScore > 100) throw new ArgumentOutOfRangeException(nameof(frustrationScore));

            LevelId = levelId;
            TotalMoves = totalMoves;
            MovesLeft = movesLeft;
            TotalGoalUnits = totalGoalUnits;
            RemainingGoalUnits = remainingGoalUnits;
            AttemptIndex = attemptIndex;
            ConsecutiveLossesOnLevel = consecutiveLossesOnLevel;
            ConsecutiveLossesOverall = consecutiveLossesOverall;
            RescuesGrantedThisAttempt = rescuesGrantedThisAttempt;
            FreeRescuesInWindow = freeRescuesInWindow;
            PaidContinuesOnLevel = paidContinuesOnLevel;
            FrustrationScore = frustrationScore;
        }

        public readonly string LevelId;

        /// <summary>MovesLeft sözleşmeye göre çağrı anında 0'dır (hamle bitmiştir).</summary>
        public readonly int TotalMoves, MovesLeft;

        /// <summary>1 ya da büyük.</summary>
        public readonly int TotalGoalUnits;

        /// <summary>0 = kazanılmış.</summary>
        public readonly int RemainingGoalUnits;

        /// <summary>Bu seviyede 0 = ilk deneme.</summary>
        public readonly int AttemptIndex;

        public readonly int ConsecutiveLossesOnLevel, ConsecutiveLossesOverall;

        public readonly int RescuesGrantedThisAttempt;

        /// <summary>Son <see cref="RescueLimits.Window"/> denemede verilen ücretsiz telafi.</summary>
        public readonly int FreeRescuesInWindow;

        public readonly int PaidContinuesOnLevel;

        /// <summary>0-100, <see cref="IPlayerSignals"/>'tan.</summary>
        public readonly int FrustrationScore;
    }
}
