using System;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Goals
{
    /// <summary>
    /// <see cref="GoalTracker"/>'ın salt okunur görünümü (<c>GameSession.Goals</c> bunu verir). Değiştiren üye taşımaz ve izleyiciyi
    /// dışarı vermez: aşağı çevirmeyle bile ilerleme değiştirilemez. Hedef türünü ve taş adını kayıt defterinden çözer.
    /// </summary>
    internal sealed class GoalProgressView : IGoalProgress
    {
        private readonly GoalTracker tracker;
        private readonly PieceRegistry pieces;

        public GoalProgressView(GoalTracker tracker, PieceRegistry pieces)
        {
            this.tracker = tracker;
            this.pieces = pieces;
        }

        public int TotalUnits => tracker.TotalUnits;

        public int RemainingUnits => tracker.RemainingUnits;

        public bool IsComplete => tracker.IsComplete;

        public int GoalCount => tracker.Count;

        public int[] ProgressSnapshot()
        {
            return tracker.ProgressSnapshot();
        }

        public GoalInfo GetGoal(int index)
        {
            if (index < 0 || index >= tracker.Count) throw new ArgumentOutOfRangeException(nameof(index));
            IGoal goal = tracker[index];
            CollectColorGoal collect = goal as CollectColorGoal;
            if (collect != null)
                return new GoalInfo(GoalKind.CollectColor, pieces.Get(pieces.TypeOfColor(collect.ColorId)).Id, goal.Target, goal.Progress, goal.Remaining);
            ClearBlockerGoal clear = goal as ClearBlockerGoal;
            if (clear != null)
                return new GoalInfo(GoalKind.ClearBlocker, pieces.Get(clear.PieceType).Id, goal.Target, goal.Progress, goal.Remaining);
            throw new InvalidOperationException("bilinmeyen hedef türü: " + goal.GetType().Name + " (GoalKind'a eşlenmedi)");
        }
    }
}
