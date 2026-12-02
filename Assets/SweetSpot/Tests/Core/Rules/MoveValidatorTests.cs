using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rules
{
    public sealed class MoveValidatorTests
    {
        private const string TwoMoves = "RRG\nGUR\nUGU";

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        [Test]
        public void SwapThatCreatesAMatch_IsValid()
        {
            Board board = TestBoard.Parse(TwoMoves, reg);
            Assert.IsTrue(MoveValidator.IsValidMove(board, reg, new GridPos(0, 2), new GridPos(1, 2)));
            Assert.IsTrue(MoveValidator.IsValidMove(board, reg, new GridPos(1, 2), new GridPos(0, 2)), "yön önemsiz");
        }

        [Test]
        public void SwapWithoutMatch_IsInvalid()
        {
            Board board = TestBoard.Parse(TwoMoves, reg);
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 0), new GridPos(1, 0)));
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 0), new GridPos(0, 1)), "aynı renk takası bir şey değiştirmez");
        }

        [Test]
        public void NonAdjacentDiagonalAndOutOfBounds_AreInvalid()
        {
            Board board = TestBoard.Parse(TwoMoves, reg);
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 0), new GridPos(0, 2)));
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 1), new GridPos(1, 2)));
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 2), new GridPos(0, 3)));
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 0), new GridPos(0, 0)));
        }

        [Test]
        public void Blocker_EmptyAndHole_CannotBeSwapped()
        {
            Board board = TestBoard.Parse("RRB.#\nGUR.G", reg);
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 1), new GridPos(0, 2)), "engel takas edilemez");
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 2), new GridPos(1, 2)));
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 3), new GridPos(1, 3)), "boş hücre");
            Assert.IsFalse(MoveValidator.IsValidMove(board, reg, new GridPos(0, 4), new GridPos(1, 4)), "delik");
        }

        [Test]
        public void BoosterSwap_IsValidWithoutAMatch()
        {
            Board board = TestBoard.Parse("RGU\nGHR\nURG", reg);
            Assert.IsTrue(MoveValidator.IsValidMove(board, reg, new GridPos(1, 1), new GridPos(1, 0)));
            Assert.IsTrue(MoveValidator.IsValidMove(board, reg, new GridPos(0, 1), new GridPos(1, 1)));
        }

        [Test]
        public void FindValidMoves_ListsEveryMoveInRowMajorOrder()
        {
            Board board = TestBoard.Parse(TwoMoves, reg);
            List<SwapMove> moves = MoveValidator.FindValidMoves(board, reg);
            Assert.AreEqual(2, moves.Count);
            Assert.AreEqual(new GridPos(0, 2), moves[0].A);
            Assert.AreEqual(new GridPos(1, 2), moves[0].B);
            Assert.AreEqual(new GridPos(1, 1), moves[1].A);
            Assert.AreEqual(new GridPos(2, 1), moves[1].B);
        }

        [Test]
        public void HasValidMove_FalseWhenNoSwapMatches()
        {
            Board board = TestBoard.Parse("PYP\nGUG\nYPY", reg);
            Assert.IsFalse(MoveValidator.HasValidMove(board, reg));
            Assert.AreEqual(0, MoveValidator.FindValidMoves(board, reg).Count);
        }

        [Test]
        public void HasValidMove_TrueWhenAMoveExists()
        {
            Assert.IsTrue(MoveValidator.HasValidMove(TestBoard.Parse(TwoMoves, reg), reg));
        }

        [Test]
        public void Validation_LeavesTheBoardUntouched()
        {
            Board board = TestBoard.Parse(TwoMoves, reg);
            BoardSnapshot before = board.Snapshot();
            MoveValidator.FindValidMoves(board, reg);
            MoveValidator.HasValidMove(board, reg);
            MoveValidator.IsValidMove(board, reg, new GridPos(0, 2), new GridPos(1, 2));
            Assert.AreEqual(before, board.Snapshot());
        }
    }

    public sealed class ShufflerTests
    {
        private const string Stuck = "PYP\nGUG\nYPY";

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private static List<int> Multiset(Board board)
        {
            List<int> all = new List<int>();
            for (int r = 0; r < board.Height; r++)
            {
                for (int c = 0; c < board.Width; c++) all.Add(board.Get(r, c).Type);
            }

            all.Sort();
            return all;
        }

        [Test]
        public void Shuffle_YieldsASettledBoardWithAValidMove()
        {
            Board board = TestBoard.Parse(Stuck, reg);
            Assert.IsFalse(MoveValidator.HasValidMove(board, reg), "fikstür: başta hamle yok");
            Shuffler.Shuffle(board, reg, 17, 0);
            Assert.AreEqual(0, MatchFinder.Find(board, reg).Count, "karıştırma sonrası hazır eşleşme olmamalı");
            Assert.IsTrue(MoveValidator.HasValidMove(board, reg));
        }

        [Test]
        public void Shuffle_KeepsTheSamePieces()
        {
            Board board = TestBoard.Parse(Stuck, reg);
            List<int> before = Multiset(board);
            Shuffler.Shuffle(board, reg, 17, 0);
            CollectionAssert.AreEqual(before, Multiset(board));
        }

        [Test]
        public void Shuffle_IsDeterministic_ForSameSeedAndIndex()
        {
            Board a = TestBoard.Parse(Stuck, reg);
            Board b = TestBoard.Parse(Stuck, reg);
            Shuffler.Shuffle(a, reg, 17, 3);
            Shuffler.Shuffle(b, reg, 17, 3);
            Assert.AreEqual(a.Snapshot(), b.Snapshot());
        }

        [Test]
        public void Shuffle_DependsOnSeed()
        {
            HashSet<string> results = new HashSet<string>();
            for (long seed = 0; seed < 12; seed++)
            {
                Board board = TestBoard.Parse(Stuck, reg);
                Shuffler.Shuffle(board, reg, seed, 0);
                results.Add(TestBoard.ToText(board, reg));
            }

            Assert.Greater(results.Count, 1, "tohum karıştırmayı etkilemeli");
        }

        [Test]
        public void Shuffle_LeavesBlockersAndHolesInPlace()
        {
            Board board = TestBoard.Parse("PYPB\nGUG#\nYPYB", reg);
            Shuffler.Shuffle(board, reg, 5, 0);
            Assert.AreEqual(reg.Create(Fixtures.TypeOf(reg, 'B')), board.Get(0, 3));
            Assert.IsTrue(board.Get(1, 3).IsHole);
            Assert.AreEqual(reg.Create(Fixtures.TypeOf(reg, 'B')), board.Get(2, 3));
        }

        [Test]
        public void ReportedMoves_ReplayToTheSameBoard()
        {
            Board start = TestBoard.Parse(Stuck, reg);
            Board shuffled = start.Clone();
            IReadOnlyList<ShuffleMove> moves = Shuffler.Shuffle(shuffled, reg, 17, 0);
            Board replay = start.Clone();
            BoardReplay.Apply(replay, new ShuffleEvent(0, moves));
            Assert.AreEqual(shuffled.Snapshot(), replay.Snapshot());
        }

        [Test]
        public void TooFewMovablePieces_Throws()
        {
            Board board = TestBoard.Parse("RB\nBB", reg);
            Assert.Throws<InvalidOperationException>(() => Shuffler.Shuffle(board, reg, 1, 0));
        }

        [Test]
        public void NegativeIndex_Throws()
        {
            Board board = TestBoard.Parse(Stuck, reg);
            Assert.Throws<ArgumentOutOfRangeException>(() => Shuffler.Shuffle(board, reg, 1, -1));
        }
    }
}
