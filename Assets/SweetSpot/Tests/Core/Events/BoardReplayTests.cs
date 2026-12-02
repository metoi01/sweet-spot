using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Events
{
    public sealed class BoardReplayTests
    {
        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private string Apply(string start, params BoardEvent[] events)
        {
            Board board = TestBoard.Parse(start, reg);
            BoardReplay.Apply(board, events);
            return TestBoard.ToText(board, reg);
        }

        private Piece P(char glyph)
        {
            return reg.Create(Fixtures.TypeOf(reg, glyph));
        }

        [Test]
        public void Swap_ExchangesTheCells()
        {
            Assert.AreEqual(TestBoard.Normalize("GR"), Apply("RG", new SwapEvent(new GridPos(0, 0), new GridPos(0, 1))));
        }

        [Test]
        public void Destroyed_EmptiesTheCell()
        {
            Assert.AreEqual(TestBoard.Normalize(".G"), Apply("RG", new PieceDestroyedEvent(0, new GridPos(0, 0), P('R'))));
        }

        [Test]
        public void Damaged_WritesTheNewPiece()
        {
            int crate = reg.RegisterForReplayTest();
            Board board = new Board(1, 1);
            board.Set(new GridPos(0, 0), new Piece(crate, 2));
            BoardReplay.Apply(board, new PieceDamagedEvent(0, new GridPos(0, 0), new Piece(crate, 1)));
            Assert.AreEqual(new Piece(crate, 1), board.Get(0, 0));
        }

        [Test]
        public void BoosterCreated_FillsTheCell()
        {
            Assert.AreEqual(TestBoard.Normalize("HG"), Apply(".G", new BoosterCreatedEvent(0, new GridPos(0, 0), P('H'))));
        }

        [Test]
        public void Fall_MovesThePiece_LeavingTheSourceEmpty()
        {
            Assert.AreEqual(TestBoard.Normalize(".\nR"), Apply("R\n.", new FallEvent(0, new GridPos(0, 0), new GridPos(1, 0), P('R'))));
        }

        [Test]
        public void Spawn_PlacesThePieceAtRowAndColumn()
        {
            Assert.AreEqual(TestBoard.Normalize(".U\n.."), Apply("..\n..", new SpawnEvent(0, 1, 0, 0, P('U'))));
        }

        [Test]
        public void Shuffle_ReadsAllBeforeWritingAny()
        {
            // Üç döngü: (0,0)->(0,1)->(0,2)->(0,0)
            ShuffleMove[] moves =
            {
                new ShuffleMove(new GridPos(0, 0), new GridPos(0, 1)),
                new ShuffleMove(new GridPos(0, 1), new GridPos(0, 2)),
                new ShuffleMove(new GridPos(0, 2), new GridPos(0, 0))
            };
            Assert.AreEqual(TestBoard.Normalize("URG"), Apply("RGU", new ShuffleEvent(0, moves)), "(0,0) taşı (0,1)'e, (0,1) taşı (0,2)'ye, (0,2) taşı (0,0)'a geçer");
        }

        [Test]
        public void InformationalEvents_DoNotChangeTheBoard()
        {
            MatchGroup group = Groups3();
            BoardEvent[] info =
            {
                new MatchEvent(0, group),
                new BoosterActivatedEvent(0, new GridPos(0, 0), P('H')),
                new GoalProgressEvent(0, 0, 1, 5),
                new RescueOfferedEvent(0, RescueOffer.Free(3, "neden")),
                new ContinueOfferedEvent(0, new ContinueOffer(5)),
                new ExtraMovesGrantedEvent(0, ExtraMovesSource.Rescue, 3),
                new SwapRejectedEvent(new GridPos(0, 0), new GridPos(0, 1)),
                new SessionEndedEvent(0, false)
            };
            Assert.AreEqual(TestBoard.Normalize("RG"), Apply("RG", info));
        }

        private static MatchGroup Groups3()
        {
            return new MatchGroup(new[] { new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2) }, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, default(GridPos));
        }

        [Test]
        public void CascadeStep_IsCarriedByTheEvent_AndSwapIsStepZero()
        {
            Assert.AreEqual(4, new SpawnEvent(4, 0, 0, 0, Piece.Empty).CascadeStep);
            Assert.AreEqual(0, new SwapEvent(new GridPos(0, 0), new GridPos(0, 1)).CascadeStep);
            Assert.AreEqual(0, new SwapRejectedEvent(new GridPos(0, 0), new GridPos(0, 1)).CascadeStep);
        }

        [Test]
        public void SpawnEvent_ExposesQueueIndexAndType()
        {
            SpawnEvent e = new SpawnEvent(1, 3, 7, 2, new Piece(4, 1));
            Assert.AreEqual(3, e.Column);
            Assert.AreEqual(7, e.QueueIndex);
            Assert.AreEqual(2, e.Row);
            Assert.AreEqual(4, e.PieceType);
        }

        [Test]
        public void ShuffleEvent_CopiesItsMoves()
        {
            List<ShuffleMove> moves = new List<ShuffleMove> { new ShuffleMove(new GridPos(0, 0), new GridPos(0, 1)) };
            ShuffleEvent e = new ShuffleEvent(0, moves);
            moves.Clear();
            Assert.AreEqual(1, e.Moves.Count);
        }

        [Test]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchEvent(0, null));
            Assert.Throws<ArgumentNullException>(() => new ShuffleEvent(0, null));
            Assert.Throws<ArgumentNullException>(() => new ContinueOfferedEvent(0, null));
            Assert.Throws<ArgumentNullException>(() => BoardReplay.Apply(null, new BoardEvent[0]));
            Assert.Throws<ArgumentNullException>(() => BoardReplay.Apply(new Board(1, 1), (IEnumerable<BoardEvent>)null));
        }
    }

    internal static class ReplayTestRegistryExtensions
    {
        // Can'ı 2 olan, davranışı engel olan bir tanım kaydeder ve türünü döner.
        public static int RegisterForReplayTest(this PieceRegistry registry)
        {
            return registry.Register(new PieceDefinition("replay-crate", 'Q', DefaultPieces.BlockerBehaviorKey, -1, 2, false, false));
        }
    }
}
