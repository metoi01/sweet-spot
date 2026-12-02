using System;
using System.Linq;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// GameSession.Goals hedef başına tür, taş adı, miktar ve ilerleme verir (HUD çipleri için); seviye başında da, hamle yapılmadan.
    /// </summary>
    public sealed class GoalInfoTests
    {
        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private GameSession Make(string goals, string grid)
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("gi", 5, 2, 3, goals, grid));
            return Fixtures.NewSession(reg, level, 1, null, Fixtures.ColumnRefill(reg, level.Width));
        }

        [Test]
        public void BeforeAnyMove_EachGoalReportsItsKindPieceAndTarget()
        {
            GameSession session = Make("collect red 12; clear box 6", "RRGR\nGBRU\nUGUG");
            Assert.AreEqual(2, session.Goals.GoalCount);

            GoalInfo red = session.Goals.GetGoal(0);
            Assert.AreEqual(GoalKind.CollectColor, red.Kind);
            Assert.AreEqual("red", red.PieceId);
            Assert.AreEqual(12, red.Target);
            Assert.AreEqual(0, red.Progress);
            Assert.AreEqual(12, red.Remaining);

            GoalInfo box = session.Goals.GetGoal(1);
            Assert.AreEqual(GoalKind.ClearBlocker, box.Kind);
            Assert.AreEqual("box", box.PieceId);
            Assert.AreEqual(6, box.Target);
            Assert.AreEqual(0, box.Progress);
            Assert.AreEqual(6, box.Remaining);
        }

        [TestCase("collect green 7", "green", 7)]
        [TestCase("collect blue 4", "blue", 4)]
        public void AColorGoalReportsTheNameOfItsColor(string goal, string id, int target)
        {
            GameSession session = Make(goal, "RRGR\nGBRU\nUGUG");
            GoalInfo info = session.Goals.GetGoal(0);
            Assert.AreEqual(GoalKind.CollectColor, info.Kind);
            Assert.AreEqual(id, info.PieceId);
            Assert.AreEqual(target, info.Target);
        }

        [Test]
        public void ProgressAndRemaining_FollowTheMoves_AndAgreeWithTheSnapshotAndEvents()
        {
            GameSession session = Make("collect red 12; clear box 6", "RRGR\nGBRU\nUGUG");
            MoveResult result = session.TrySwap(new GridPos(0, 2), new GridPos(0, 3));
            Assert.IsTrue(result.Accepted);

            GoalInfo red = session.Goals.GetGoal(0);
            GoalInfo box = session.Goals.GetGoal(1);
            Assert.AreEqual(3, red.Progress, "üç kırmızı yok oldu");
            Assert.AreEqual(9, red.Remaining);
            Assert.AreEqual(1, box.Progress, "komşu eşleşmeyle kutu kırıldı");
            Assert.AreEqual(5, box.Remaining);
            Assert.AreEqual(12, red.Target, "hedef miktarı değişmez");
            Assert.AreEqual(6, box.Target);

            CollectionAssert.AreEqual(session.Goals.ProgressSnapshot(), new[] { red.Progress, box.Progress });
            Assert.AreEqual(session.Goals.RemainingUnits, red.Remaining + box.Remaining);
            GoalProgressEvent lastRed = result.Events.OfType<GoalProgressEvent>().Last(e => e.GoalIndex == 0);
            Assert.AreEqual(lastRed.Progress, red.Progress);
            Assert.AreEqual(lastRed.Target, red.Target);
        }

        [Test]
        public void ARetrievedGoalInfo_IsASnapshot_NotALiveView()
        {
            GameSession session = Make("collect red 12; clear box 6", "RRGR\nGBRU\nUGUG");
            GoalInfo before = session.Goals.GetGoal(0);
            session.TrySwap(new GridPos(0, 2), new GridPos(0, 3));
            Assert.AreEqual(0, before.Progress, "önceden alınan özet değişmez");
            Assert.AreEqual(3, session.Goals.GetGoal(0).Progress);
        }

        [Test]
        public void AClonedSession_HasItsOwnGoalView()
        {
            GameSession session = Make("collect red 12; clear box 6", "RRGR\nGBRU\nUGUG");
            GameSession clone = session.Clone();
            clone.TrySwap(new GridPos(0, 2), new GridPos(0, 3));
            Assert.AreEqual(0, session.Goals.GetGoal(0).Progress);
            Assert.AreEqual(3, clone.Goals.GetGoal(0).Progress);
        }

        [Test]
        public void AnOutOfRangeGoalIndex_Throws()
        {
            GameSession session = Make("collect red 12; clear box 6", "RRGR\nGBRU\nUGUG");
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Goals.GetGoal(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Goals.GetGoal(2));
        }
    }
}
