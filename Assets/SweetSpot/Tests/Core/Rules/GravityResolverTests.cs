using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rules
{
    public sealed class GravityResolverTests
    {
        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private IReadOnlyList<FallMove> Resolve(string text, out string result)
        {
            Board board = TestBoard.Parse(text, reg);
            IReadOnlyList<FallMove> moves = GravityResolver.Apply(board, reg);
            result = TestBoard.ToText(board, reg);
            return moves;
        }

        [Test]
        public void SinglePiece_FallsToTheBottom()
        {
            string result;
            IReadOnlyList<FallMove> moves = Resolve("R\n.\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\n.\nR"), result);
            Assert.AreEqual(1, moves.Count);
            Assert.AreEqual(new GridPos(0, 0), moves[0].From);
            Assert.AreEqual(new GridPos(2, 0), moves[0].To);
        }

        [Test]
        public void SeveralPieces_KeepOrder_AndStackAtTheBottom()
        {
            string result;
            IReadOnlyList<FallMove> moves = Resolve("R\n.\nG\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\n.\nR\nG"), result);
            Assert.AreEqual(2, moves.Count);
            Assert.AreEqual(new GridPos(2, 0), moves[0].From, "alttaki taş önce hareket eder");
            Assert.AreEqual(new GridPos(3, 0), moves[0].To);
            Assert.AreEqual(new GridPos(0, 0), moves[1].From);
            Assert.AreEqual(new GridPos(2, 0), moves[1].To);
        }

        [Test]
        public void FullColumn_HasNoMoves()
        {
            string result;
            IReadOnlyList<FallMove> moves = Resolve("RG\nGR\nRG", out result);
            Assert.AreEqual(0, moves.Count);
            Assert.AreEqual(TestBoard.Normalize("RG\nGR\nRG"), result);
        }

        [Test]
        public void StackedPieces_AllDropByTheSameGap()
        {
            string result;
            Resolve("R\nG\nU\n.\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\n.\nR\nG\nU"), result);
        }

        [Test]
        public void Blocker_IsABarrier_PiecesAboveStopOnTopOfIt()
        {
            string result;
            IReadOnlyList<FallMove> moves = Resolve("R\n.\nB\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\nR\nB\n."), result, "kutunun altındaki boşluk bu çözümde doldurulmaz (dolum işi)");
            Assert.AreEqual(1, moves.Count);
            Assert.AreEqual(new GridPos(1, 0), moves[0].To);
        }

        [Test]
        public void Hole_IsABarrier()
        {
            string result;
            Resolve("R\n.\n#\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\nR\n#\n."), result);
        }

        [Test]
        public void PieceBelowABarrier_FallsWithinItsOwnSegment()
        {
            string result;
            Resolve("B\nR\n.\n.", out result);
            Assert.AreEqual(TestBoard.Normalize("B\n.\n.\nR"), result);
        }

        [Test]
        public void Columns_AreIndependent_AndMovesGoLeftToRight()
        {
            string result;
            IReadOnlyList<FallMove> moves = Resolve("RG\n..\n..", out result);
            Assert.AreEqual(TestBoard.Normalize("..\n..\nRG"), result);
            Assert.AreEqual(2, moves.Count);
            Assert.AreEqual(0, moves[0].From.Column);
            Assert.AreEqual(1, moves[1].From.Column);
        }

        [Test]
        public void Boosters_FallLikeColors()
        {
            string result;
            Resolve("H\n.\n.", out result);
            Assert.AreEqual(TestBoard.Normalize(".\n.\nH"), result);
        }

        [Test]
        public void MoveRecordsThePieceItself()
        {
            Board board = TestBoard.Parse("G\n.", reg);
            IReadOnlyList<FallMove> moves = GravityResolver.Apply(board, reg);
            Assert.AreEqual(reg.Create(Fixtures.TypeOf(reg, 'G')), moves[0].Piece);
        }

        [Test]
        public void MovesReplayedOneByOne_ReproduceTheResult()
        {
            Board start = TestBoard.Parse("RGU\n.B.\nU.R\n...", reg);
            Board resolved = start.Clone();
            IReadOnlyList<FallMove> moves = GravityResolver.Apply(resolved, reg);
            Board replay = start.Clone();
            foreach (FallMove move in moves)
            {
                Assert.IsTrue(replay.Get(move.To).IsEmpty, "hedef hücre sırayla uygulanırken boş olmalı");
                replay.Set(move.To, replay.Get(move.From));
                replay.Set(move.From, Piece.Empty);
            }

            Assert.AreEqual(resolved.Snapshot(), replay.Snapshot());
        }
    }
}
