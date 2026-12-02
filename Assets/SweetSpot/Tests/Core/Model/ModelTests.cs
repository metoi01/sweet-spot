using System;
using NUnit.Framework;
using SweetSpot.Core.Model;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Model
{
    public sealed class GridPosTests
    {
        [Test]
        public void Equality_And_HashCode_FollowRowAndColumn()
        {
            Assert.AreEqual(new GridPos(2, 3), new GridPos(2, 3));
            Assert.AreEqual(new GridPos(2, 3).GetHashCode(), new GridPos(2, 3).GetHashCode());
            Assert.IsTrue(new GridPos(2, 3) == new GridPos(2, 3));
            Assert.IsTrue(new GridPos(2, 3) != new GridPos(3, 2));
            Assert.AreNotEqual(new GridPos(2, 3), new GridPos(3, 2));
        }

        [Test]
        public void CompareTo_IsRowMajor()
        {
            Assert.Less(new GridPos(0, 5).CompareTo(new GridPos(1, 0)), 0);
            Assert.Greater(new GridPos(1, 1).CompareTo(new GridPos(1, 0)), 0);
            Assert.AreEqual(0, new GridPos(4, 4).CompareTo(new GridPos(4, 4)));
        }

        [TestCase(2, 3, 2, 4, true)]
        [TestCase(2, 3, 2, 2, true)]
        [TestCase(2, 3, 1, 3, true)]
        [TestCase(2, 3, 3, 3, true)]
        [TestCase(2, 3, 3, 4, false)]
        [TestCase(2, 3, 2, 3, false)]
        [TestCase(2, 3, 2, 5, false)]
        public void IsAdjacentTo_OnlyFourNeighbors(int r1, int c1, int r2, int c2, bool expected)
        {
            Assert.AreEqual(expected, new GridPos(r1, c1).IsAdjacentTo(new GridPos(r2, c2)));
        }

        [Test]
        public void Offset_MovesByDeltas()
        {
            Assert.AreEqual(new GridPos(1, 6), new GridPos(3, 5).Offset(-2, 1));
        }

        [Test]
        public void ToString_IsCultureIndependent()
        {
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("(12,34)", new GridPos(12, 34).ToString());
            }
        }
    }

    public sealed class PieceTests
    {
        [Test]
        public void EmptyAndHole_AreNotPieces()
        {
            Assert.IsTrue(Piece.Empty.IsEmpty);
            Assert.IsFalse(Piece.Empty.IsPiece);
            Assert.IsFalse(Piece.Empty.IsHole);
            Assert.IsTrue(Piece.Hole.IsHole);
            Assert.IsFalse(Piece.Hole.IsPiece);
            Assert.IsFalse(Piece.Hole.IsEmpty);
        }

        [Test]
        public void DefaultPiece_IsTypeZeroPiece_NotEmpty()
        {
            // Belgelenmiş tuzak: default(Piece) boş hücre değildir; Board boşluğu Piece.Empty ile doldurur.
            Assert.IsTrue(default(Piece).IsPiece);
            Assert.IsFalse(default(Piece).IsEmpty);
        }

        [Test]
        public void WithHp_KeepsTypeAndChangesHp()
        {
            Piece p = new Piece(5, 2).WithHp(1);
            Assert.AreEqual(5, p.Type);
            Assert.AreEqual(1, p.Hp);
        }

        [Test]
        public void Equality_UsesTypeAndHp()
        {
            Assert.AreEqual(new Piece(1, 2), new Piece(1, 2));
            Assert.AreNotEqual(new Piece(1, 2), new Piece(1, 1));
            Assert.AreNotEqual(new Piece(1, 2), new Piece(2, 2));
        }
    }

    public sealed class BoardTests
    {
        [Test]
        public void NewBoard_IsAllEmpty()
        {
            Board board = new Board(3, 2);
            for (int r = 0; r < 2; r++)
            {
                for (int c = 0; c < 3; c++) Assert.IsTrue(board.Get(r, c).IsEmpty, "hücre " + r + "," + c);
            }
        }

        [TestCase(0, 3)]
        [TestCase(3, 0)]
        [TestCase(-1, 3)]
        public void InvalidSize_Throws(int w, int h)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Board(w, h));
        }

        [Test]
        public void SetAndGet_RoundTrip()
        {
            Board board = new Board(3, 3);
            board.Set(new GridPos(1, 2), new Piece(4, 2));
            Assert.AreEqual(new Piece(4, 2), board.Get(new GridPos(1, 2)));
            Assert.AreEqual(new Piece(4, 2), board.Get(1, 2));
        }

        [Test]
        public void OutOfBounds_Throws_AndInBoundsReportsIt()
        {
            Board board = new Board(3, 2);
            Assert.IsTrue(board.InBounds(new GridPos(1, 2)));
            Assert.IsFalse(board.InBounds(new GridPos(2, 0)));
            Assert.IsFalse(board.InBounds(new GridPos(0, 3)));
            Assert.IsFalse(board.InBounds(new GridPos(-1, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => board.Get(new GridPos(2, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => board.Set(new GridPos(0, 3), Piece.Empty));
        }

        [Test]
        public void Swap_ExchangesCells()
        {
            Board board = new Board(2, 1);
            board.Set(new GridPos(0, 0), new Piece(1, 1));
            board.Set(new GridPos(0, 1), new Piece(2, 1));
            board.Swap(new GridPos(0, 0), new GridPos(0, 1));
            Assert.AreEqual(2, board.Get(0, 0).Type);
            Assert.AreEqual(1, board.Get(0, 1).Type);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            Board board = new Board(2, 2);
            board.Set(new GridPos(0, 0), new Piece(1, 1));
            Board copy = board.Clone();
            copy.Set(new GridPos(0, 0), new Piece(9, 1));
            Assert.AreEqual(1, board.Get(0, 0).Type);
            Assert.AreEqual(9, copy.Get(0, 0).Type);
        }

        [Test]
        public void Snapshot_IsImmutableCopy_AndFromSnapshotRoundTrips()
        {
            Board board = new Board(2, 2);
            board.Set(new GridPos(0, 1), new Piece(3, 2));
            BoardSnapshot snapshot = board.Snapshot();
            board.Set(new GridPos(0, 1), new Piece(7, 1));
            Assert.AreEqual(new Piece(3, 2), snapshot.Get(0, 1));

            Board restored = Board.FromSnapshot(snapshot);
            Assert.AreEqual(snapshot, restored.Snapshot());
            Assert.AreEqual(new Piece(3, 2), restored.Get(0, 1));
        }

        [Test]
        public void Snapshot_Equality_DetectsAnyCellDifference()
        {
            Board a = new Board(2, 2);
            Board b = new Board(2, 2);
            Assert.AreEqual(a.Snapshot(), b.Snapshot());
            b.Set(new GridPos(1, 1), new Piece(0, 1));
            Assert.AreNotEqual(a.Snapshot(), b.Snapshot());
            Assert.AreNotEqual(new Board(2, 2).Snapshot(), new Board(1, 4).Snapshot());
        }

        [Test]
        public void Digest_GoldenValues_AreStableAndCultureIndependent()
        {
            // Değerler bağımsız bir Python FNV-1a 64 gerçeklemesinden alındı (boyut + hücre başına tür ve can, 32 bit küçük-endian).
            Board board = new Board(2, 2);
            board.Set(new GridPos(0, 0), new Piece(0, 1));
            board.Set(new GridPos(0, 1), new Piece(1, 1));
            board.Set(new GridPos(1, 1), Piece.Hole);
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("8027fc16b59a57dd", board.Snapshot().Digest());
                Assert.AreEqual("dd6f01c91c498df1", new Board(1, 1).Snapshot().Digest());
            }
        }

        [Test]
        public void Digest_ChangesWhenAnyCellChanges()
        {
            Board board = new Board(3, 3);
            string before = board.Snapshot().Digest();
            board.Set(new GridPos(2, 2), new Piece(0, 1));
            Assert.AreNotEqual(before, board.Snapshot().Digest());
        }
    }
}
