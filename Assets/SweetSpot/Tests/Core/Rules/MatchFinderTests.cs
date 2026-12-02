using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rules
{
    public sealed class MatchFinderTests
    {
        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private IReadOnlyList<MatchGroup> Find(string text)
        {
            return MatchFinder.Find(TestBoard.Parse(text, reg), reg);
        }

        private static void AssertCells(MatchGroup group, params GridPos[] expected)
        {
            Assert.AreEqual(expected.Length, group.Cells.Count, "hücre sayısı");
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], group.Cells[i], "hücre " + i);
        }

        [Test]
        public void ThreeInARow_Horizontal_IsALineGroup()
        {
            IReadOnlyList<MatchGroup> groups = Find("RRR\nGUG");
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(MatchShape.Line, groups[0].Shape);
            Assert.AreEqual(MatchDirection.Horizontal, groups[0].Direction);
            Assert.AreEqual(3, groups[0].Length);
            Assert.AreEqual(0, groups[0].ColorId);
            AssertCells(groups[0], new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2));
        }

        [Test]
        public void ThreeInARow_Vertical_IsALineGroup()
        {
            IReadOnlyList<MatchGroup> groups = Find("RGU\nRUG\nRGU");
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(MatchDirection.Vertical, groups[0].Direction);
            Assert.AreEqual(3, groups[0].Length);
            AssertCells(groups[0], new GridPos(0, 0), new GridPos(1, 0), new GridPos(2, 0));
        }

        [Test]
        public void FourAndFiveInARow_ReportTheirLength()
        {
            Assert.AreEqual(4, Find("RRRR\nGUGU")[0].Length);
            Assert.AreEqual(5, Find("GGGGG\nUYUYU")[0].Length);
            Assert.AreEqual(4, Find("RG\nRU\nRG\nRU")[0].Length);
        }

        [Test]
        public void TwoInARow_IsNotAMatch()
        {
            Assert.AreEqual(0, Find("RRG\nGUU\nURG").Count);
        }

        [Test]
        public void LShape_MergesIntoOneLOrTGroup()
        {
            IReadOnlyList<MatchGroup> groups = Find("RRR\nRGU\nRUG");
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(MatchShape.LOrT, groups[0].Shape);
            Assert.AreEqual(MatchDirection.Both, groups[0].Direction);
            Assert.AreEqual(3, groups[0].Length);
            AssertCells(groups[0], new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2), new GridPos(1, 0), new GridPos(2, 0));
            Assert.AreEqual(new GridPos(0, 0), groups[0].AnchorCell);
        }

        [Test]
        public void TShape_MergesIntoOneLOrTGroup()
        {
            IReadOnlyList<MatchGroup> groups = Find("RRR\nGRU\nURG");
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(MatchShape.LOrT, groups[0].Shape);
            AssertCells(groups[0], new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2), new GridPos(1, 1), new GridPos(2, 1));
            Assert.AreEqual(new GridPos(0, 1), groups[0].AnchorCell);
        }

        [Test]
        public void PlusShape_IsOneGroupAnchoredAtTheCenter()
        {
            IReadOnlyList<MatchGroup> groups = Find("GRG\nRRR\nGRG");
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(MatchShape.LOrT, groups[0].Shape);
            Assert.AreEqual(5, groups[0].Cells.Count);
            Assert.AreEqual(new GridPos(1, 1), groups[0].AnchorCell);
        }

        [Test]
        public void Hole_BreaksARun()
        {
            Assert.AreEqual(0, Find("RR#R\nGUGU").Count);
        }

        [Test]
        public void Blocker_BreaksARun()
        {
            Assert.AreEqual(0, Find("RRBR\nGUGU").Count);
        }

        [Test]
        public void EmptyCell_BreaksARun()
        {
            Assert.AreEqual(0, Find("RR.R\nGUGU").Count);
        }

        [Test]
        public void Boosters_NeverMatch()
        {
            Assert.AreEqual(0, Find("HHH\nGUG").Count);
        }

        [Test]
        public void DifferentColorRuns_AreSeparateGroups_InBoardOrder()
        {
            IReadOnlyList<MatchGroup> groups = Find("RRRGGG\nUYUYUY");
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(0, groups[0].ColorId);
            Assert.AreEqual(1, groups[1].ColorId);
            Assert.AreEqual(new GridPos(0, 0), groups[0].Cells[0]);
            Assert.AreEqual(new GridPos(0, 3), groups[1].Cells[0]);
        }

        [Test]
        public void StackedParallelRuns_OfTheSameColor_AreNotMerged()
        {
            IReadOnlyList<MatchGroup> groups = Find("RRR\nRRR");
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(MatchShape.Line, groups[0].Shape);
            Assert.AreEqual(MatchShape.Line, groups[1].Shape);
        }

        [Test]
        public void Groups_AreSortedByFirstCell_NotByDirection()
        {
            // Dikey grup (sütun 0, satır 0-2) yatay gruptan (satır 3) önce gelmeli; yatay satırlar önce taranır, sıralama bunu düzeltir.
            IReadOnlyList<MatchGroup> groups = Find("RGUY\nRUGP\nRGUY\nUUUG");
            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(new GridPos(0, 0), groups[0].Cells[0]);
            Assert.AreEqual(MatchDirection.Vertical, groups[0].Direction);
            Assert.AreEqual(new GridPos(3, 0), groups[1].Cells[0]);
        }

        [Test]
        public void SwapCell_IsTheSwappedCellInsideTheGroup()
        {
            Board board = TestBoard.Parse("RRR\nGUG", reg);
            IReadOnlyList<MatchGroup> viaB = MatchFinder.Find(board, reg, new GridPos(1, 1), new GridPos(0, 2));
            Assert.IsTrue(viaB[0].HasSwapCell);
            Assert.AreEqual(new GridPos(0, 2), viaB[0].SwapCell);
            IReadOnlyList<MatchGroup> viaA = MatchFinder.Find(board, reg, new GridPos(0, 0), new GridPos(0, 2));
            Assert.AreEqual(new GridPos(0, 0), viaA[0].SwapCell, "ikisi de grupta ise ilk verilen (a) seçilir");
            IReadOnlyList<MatchGroup> none = MatchFinder.Find(board, reg, new GridPos(1, 0), new GridPos(1, 1));
            Assert.IsFalse(none[0].HasSwapCell);
        }

        [Test]
        public void Find_DoesNotMutateTheBoard()
        {
            Board board = TestBoard.Parse("RRR\nRGU\nRUG", reg);
            string before = TestBoard.ToText(board, reg);
            MatchFinder.Find(board, reg);
            Assert.AreEqual(before, TestBoard.ToText(board, reg));
        }

        [Test]
        public void MatchColorAt_ReturnsColorOnlyForMatchablePieces()
        {
            Board board = TestBoard.Parse("RB#.H", reg);
            Assert.AreEqual(0, MatchFinder.MatchColorAt(board, reg, new GridPos(0, 0)));
            Assert.AreEqual(-1, MatchFinder.MatchColorAt(board, reg, new GridPos(0, 1)), "engel");
            Assert.AreEqual(-1, MatchFinder.MatchColorAt(board, reg, new GridPos(0, 2)), "delik");
            Assert.AreEqual(-1, MatchFinder.MatchColorAt(board, reg, new GridPos(0, 3)), "boş");
            Assert.AreEqual(-1, MatchFinder.MatchColorAt(board, reg, new GridPos(0, 4)), "booster");
            Assert.AreEqual(-1, MatchFinder.MatchColorAt(board, reg, new GridPos(5, 5)), "sınır dışı");
        }

        [Test]
        public void CreatesMatchAt_DetectsRunsThroughACell()
        {
            Board board = TestBoard.Parse("RRR\nGUG\nUGU", reg);
            Assert.IsTrue(MatchFinder.CreatesMatchAt(board, reg, new GridPos(0, 1)));
            Assert.IsTrue(MatchFinder.CreatesMatchAt(board, reg, new GridPos(0, 0)));
            Assert.IsFalse(MatchFinder.CreatesMatchAt(board, reg, new GridPos(1, 1)));
            Assert.IsFalse(MatchFinder.CreatesMatchAt(board, reg, new GridPos(5, 5)));
        }

        [Test]
        public void CreatesMatchAt_DetectsVerticalRuns()
        {
            Board board = TestBoard.Parse("RGU\nRUG\nRGU", reg);
            Assert.IsTrue(MatchFinder.CreatesMatchAt(board, reg, new GridPos(1, 0)));
            Assert.IsFalse(MatchFinder.CreatesMatchAt(board, reg, new GridPos(1, 1)));
        }
    }
}
