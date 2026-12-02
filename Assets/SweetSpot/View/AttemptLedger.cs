using System.Collections.Generic;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;

namespace SweetSpot.View
{
    /// <summary>
    /// Oyuncunun önceki denemelerinden gelen sayaçları tutar (saf C#): çekirdek bunları okur, güncellemek oyun döngüsünün işidir
    /// (GameSession.AttemptHistory belgesi). Pencere <see cref="RescueLimits.Window"/> denemedir.
    /// </summary>
    public sealed class AttemptLedger
    {
        private readonly List<bool> nearMissWindow = new List<bool>();
        private readonly List<bool> freeWindow = new List<bool>();

        public AttemptLedger(int startingLossStreak = 0)
        {
            ConsecutiveLossesOnLevel = startingLossStreak;
            ConsecutiveLossesOverall = startingLossStreak;
        }

        public int AttemptIndex { get; private set; }

        public int ConsecutiveLossesOnLevel { get; private set; }

        public int ConsecutiveLossesOverall { get; private set; }

        public int PaidContinuesOnLevel { get; private set; }

        public AttemptHistory Current()
        {
            return new AttemptHistory(AttemptIndex, ConsecutiveLossesOnLevel, ConsecutiveLossesOverall,
                Count(freeWindow), Count(nearMissWindow), PaidContinuesOnLevel);
        }

        /// <summary>Bir deneme bitti: kazanıldı mı, kalan hedef birimi, ücretsiz telafi alındı mı, ücretli devam alındı mı.</summary>
        public void Record(bool won, int remainingGoalUnits, bool freeRescueGranted, bool continueTaken)
        {
            AttemptIndex++;
            if (continueTaken) PaidContinuesOnLevel++;
            if (won)
            {
                ConsecutiveLossesOnLevel = 0;
                ConsecutiveLossesOverall = 0;
            }
            else
            {
                ConsecutiveLossesOnLevel++;
                ConsecutiveLossesOverall++;
            }

            Push(nearMissWindow, !won && remainingGoalUnits >= 1 && remainingGoalUnits <= RescueLimits.NearMissUnits);
            Push(freeWindow, freeRescueGranted);
        }

        private static void Push(List<bool> window, bool value)
        {
            window.Add(value);
            while (window.Count > RescueLimits.Window) window.RemoveAt(0);
        }

        private static int Count(List<bool> window)
        {
            int n = 0;
            for (int i = 0; i < window.Count; i++)
            {
                if (window[i]) n++;
            }

            return n;
        }
    }
}
