using System;
using NUnit.Framework;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Goals
{
    public sealed class GoalTests
    {
        private PieceRegistry reg;
        private int red, green, box;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
            red = Fixtures.TypeOf(reg, 'R');
            green = Fixtures.TypeOf(reg, 'G');
            box = Fixtures.TypeOf(reg, 'B');
        }

        private bool Destroy(IGoal goal, int type)
        {
            Piece piece = reg.Create(type);
            return goal.OnPieceDestroyed(in piece, reg.Get(type));
        }

        [Test]
        public void CollectColor_CountsOnlyItsColor()
        {
            CollectColorGoal goal = new CollectColorGoal(0, 3);
            Assert.IsTrue(Destroy(goal, red));
            Assert.IsFalse(Destroy(goal, green));
            Assert.IsFalse(Destroy(goal, box));
            Assert.AreEqual(1, goal.Progress);
            Assert.AreEqual(2, goal.Remaining);
            Assert.IsFalse(goal.IsComplete);
        }

        [Test]
        public void CollectColor_CompletesAtTarget_AndRemainingNeverGoesNegative()
        {
            CollectColorGoal goal = new CollectColorGoal(0, 2);
            Destroy(goal, red);
            Destroy(goal, red);
            Assert.IsTrue(goal.IsComplete);
            Assert.AreEqual(0, goal.Remaining);
            Destroy(goal, red);
            Assert.AreEqual(3, goal.Progress, "hedefi aşan taşlar sayılmaya devam eder");
            Assert.AreEqual(0, goal.Remaining);
        }

        [Test]
        public void ClearBlocker_CountsOnlyItsPieceType()
        {
            ClearBlockerGoal goal = new ClearBlockerGoal(box, 2);
            Assert.IsFalse(Destroy(goal, red));
            Assert.IsTrue(Destroy(goal, box));
            Assert.AreEqual(1, goal.Progress);
            Assert.AreEqual(1, goal.Remaining);
            Destroy(goal, box);
            Assert.IsTrue(goal.IsComplete);
        }

        [Test]
        public void Constructors_ValidateArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CollectColorGoal(-1, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CollectColorGoal(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClearBlockerGoal(-1, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ClearBlockerGoal(box, 0));
        }

        [Test]
        public void Clone_KeepsProgress_AndIsIndependent()
        {
            CollectColorGoal goal = new CollectColorGoal(0, 5);
            Destroy(goal, red);
            IGoal copy = goal.Clone();
            Destroy(copy, red);
            Assert.AreEqual(1, goal.Progress);
            Assert.AreEqual(2, copy.Progress);
            Assert.AreEqual(5, copy.Target);
        }

        [Test]
        public void CreateFresh_ResetsProgress()
        {
            ClearBlockerGoal goal = new ClearBlockerGoal(box, 4);
            Destroy(goal, box);
            IGoal fresh = goal.CreateFresh();
            Assert.AreEqual(0, fresh.Progress);
            Assert.AreEqual(4, fresh.Target);
            Assert.AreEqual(1, goal.Progress);
        }

        [Test]
        public void Tracker_SumsTargetsAndRemaining()
        {
            GoalTracker tracker = new GoalTracker(new IGoal[] { new CollectColorGoal(0, 18), new ClearBlockerGoal(box, 6) });
            Assert.AreEqual(24, tracker.TotalUnits);
            Assert.AreEqual(24, tracker.RemainingUnits);
            Piece piece = reg.Create(red);
            tracker.OnPieceDestroyed(in piece, reg.Get(red));
            Assert.AreEqual(23, tracker.RemainingUnits);
            Assert.AreEqual(24, tracker.TotalUnits);
            Assert.AreEqual(2, tracker.Count);
        }

        [Test]
        public void Tracker_IsCompleteOnlyWhenEveryGoalIsComplete()
        {
            GoalTracker tracker = new GoalTracker(new IGoal[] { new CollectColorGoal(0, 1), new ClearBlockerGoal(box, 1) });
            Piece redPiece = reg.Create(red);
            tracker.OnPieceDestroyed(in redPiece, reg.Get(red));
            Assert.IsFalse(tracker.IsComplete);
            Piece boxPiece = reg.Create(box);
            tracker.OnPieceDestroyed(in boxPiece, reg.Get(box));
            Assert.IsTrue(tracker.IsComplete);
            Assert.AreEqual(0, tracker.RemainingUnits);
        }

        [Test]
        public void Tracker_ProgressSnapshot_FollowsGoalOrder()
        {
            GoalTracker tracker = new GoalTracker(new IGoal[] { new CollectColorGoal(0, 5), new ClearBlockerGoal(box, 5) });
            Piece boxPiece = reg.Create(box);
            tracker.OnPieceDestroyed(in boxPiece, reg.Get(box));
            tracker.OnPieceDestroyed(in boxPiece, reg.Get(box));
            CollectionAssert.AreEqual(new[] { 0, 2 }, tracker.ProgressSnapshot());
        }

        [Test]
        public void Tracker_Clone_IsIndependent()
        {
            GoalTracker tracker = new GoalTracker(new IGoal[] { new CollectColorGoal(0, 3) });
            GoalTracker copy = tracker.Clone();
            Piece piece = reg.Create(red);
            copy.OnPieceDestroyed(in piece, reg.Get(red));
            Assert.AreEqual(3, tracker.RemainingUnits);
            Assert.AreEqual(2, copy.RemainingUnits);
        }

        [Test]
        public void Tracker_RejectsEmptyAndNullGoals()
        {
            Assert.Throws<ArgumentNullException>(() => new GoalTracker(null));
            Assert.Throws<ArgumentException>(() => new GoalTracker(new IGoal[0]));
            Assert.Throws<ArgumentException>(() => new GoalTracker(new IGoal[] { null }));
        }
    }
}
