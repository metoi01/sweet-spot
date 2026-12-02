using SweetSpot.Core.Rescue;

namespace SweetSpot.Core.Tests.Rescue
{
    /// <summary>
    /// Test ızgarası için bağlam kurucusu (yalnız test derlemesinde). Varsayılan: "kıl payı, eşik üstü, pencere boş" bağlamı:
    /// hedefin 10 biriminden 2'si kaldı, hamle bitti, bu denemede telafi yok, hayal kırıklığı eşikte, pencerede ücretsiz telafi yok.
    /// </summary>
    public sealed class RescueContextBuilder
    {
        private string levelId = "test";
        private int totalMoves = 20;
        private int movesLeft;
        private int totalGoalUnits = 10;
        private int remainingGoalUnits = 2;
        private int attemptIndex = 3;
        private int consecutiveLossesOnLevel = 2;
        private int consecutiveLossesOverall = 3;
        private int rescuesGrantedThisAttempt;
        private int freeRescuesInWindow;
        private int paidContinuesOnLevel;
        private int frustrationScore = RescueLimits.FrustrationThreshold;

        public RescueContextBuilder WithLevelId(string value) { levelId = value; return this; }

        public RescueContextBuilder WithTotalMoves(int value) { totalMoves = value; return this; }

        public RescueContextBuilder WithMovesLeft(int value) { movesLeft = value; return this; }

        public RescueContextBuilder WithGoal(int total, int remaining) { totalGoalUnits = total; remainingGoalUnits = remaining; return this; }

        public RescueContextBuilder WithTotalGoalUnits(int value) { totalGoalUnits = value; return this; }

        public RescueContextBuilder WithRemainingGoalUnits(int value) { remainingGoalUnits = value; return this; }

        public RescueContextBuilder WithAttemptIndex(int value) { attemptIndex = value; return this; }

        public RescueContextBuilder WithConsecutiveLossesOnLevel(int value) { consecutiveLossesOnLevel = value; return this; }

        public RescueContextBuilder WithConsecutiveLossesOverall(int value) { consecutiveLossesOverall = value; return this; }

        public RescueContextBuilder WithRescuesGrantedThisAttempt(int value) { rescuesGrantedThisAttempt = value; return this; }

        public RescueContextBuilder WithFreeRescuesInWindow(int value) { freeRescuesInWindow = value; return this; }

        public RescueContextBuilder WithPaidContinuesOnLevel(int value) { paidContinuesOnLevel = value; return this; }

        public RescueContextBuilder WithFrustrationScore(int value) { frustrationScore = value; return this; }

        public RescueContext Build()
        {
            return new RescueContext(levelId, totalMoves, movesLeft, totalGoalUnits, remainingGoalUnits, attemptIndex,
                consecutiveLossesOnLevel, consecutiveLossesOverall, rescuesGrantedThisAttempt, freeRescuesInWindow,
                paidContinuesOnLevel, frustrationScore);
        }
    }
}
