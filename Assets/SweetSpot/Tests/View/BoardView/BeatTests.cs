using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.Tests.BoardView
{
    public class BeatTests
    {
        private static GameSession NewSession(long seed = 7)
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            LevelDefinition level = LevelTextParser.Parse(DemoLevel.Text, pieces);
            return new GameSession(level, seed, pieces, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), new LossStreakSignals());
        }

        [Test]
        public void Planner_ReplayingBeatsInOrderEqualsReplayingEvents()
        {
            for (long seed = 1; seed <= 12; seed++)
            {
                GameSession session = NewSession(seed);
                Board board = Board.FromSnapshot(session.Snapshot());
                Board viaBeats = Board.FromSnapshot(session.Snapshot());
                for (int m = 0; m < 6 && session.State == SessionState.Playing; m++)
                {
                    SwapMove move = session.GetValidMoves()[0];
                    MoveResult result = session.TrySwap(move.A, move.B);
                    BoardReplay.Apply(board, result.Events);
                    List<Beat> beats = BeatPlanner.Plan(result.Events);
                    int total = 0;
                    foreach (Beat beat in beats)
                    {
                        total += beat.Events.Count;
                        BoardReplay.Apply(viaBeats, beat.Events);
                    }

                    Assert.That(total, Is.EqualTo(result.Events.Count), "vuruşlar olayları kaybetti");
                    Assert.That(viaBeats.Snapshot().Equals(session.Snapshot()), Is.True, "seed " + seed + " hamle " + m);
                }

                Assert.That(board.Snapshot().Equals(session.Snapshot()), Is.True);
            }
        }

        [Test]
        public void Planner_FirstBeatIsTheSwap_AndFallAndSpawnShareOneDropBeat()
        {
            GameSession session = NewSession();
            SwapMove move = session.GetValidMoves()[0];
            MoveResult result = session.TrySwap(move.A, move.B);
            List<Beat> beats = BeatPlanner.Plan(result.Events);
            Assert.That(beats[0].Kind, Is.EqualTo(BeatKind.Swap));
            Assert.That(beats[1].Kind, Is.EqualTo(BeatKind.Clear));
            int drops = 0;
            foreach (Beat b in beats)
            {
                if (b.Kind != BeatKind.Drop) continue;
                drops++;
                bool hasSpawn = false;
                foreach (BoardEvent e in b.Events) hasSpawn |= e is SpawnEvent;
                Assert.That(hasSpawn, Is.True, "her düşme vuruşu dolum da taşır");
            }

            Assert.That(drops, Is.GreaterThanOrEqualTo(1));
            for (int i = 1; i < beats.Count; i++)
            {
                Assert.That(beats[i].Kind == BeatKind.Swap, Is.False, "takas yalnız başta");
                Assert.That(beats[i].Kind == beats[i - 1].Kind && beats[i].CascadeStep == beats[i - 1].CascadeStep, Is.False, "bitişik aynı vuruşlar birleşmeliydi");
            }
        }

        [Test]
        public void Planner_RejectedSwapIsOneRejectBeat()
        {
            GameSession session = NewSession();
            GridPos a = new GridPos(0, 0);
            GridPos b = new GridPos(0, 1);
            if (session.IsValidMove(a, b)) b = new GridPos(1, 0);
            Assume.That(session.IsValidMove(a, b), Is.False);
            MoveResult result = session.TrySwap(a, b);
            List<Beat> beats = BeatPlanner.Plan(result.Events);
            Assert.That(beats.Count, Is.EqualTo(1));
            Assert.That(beats[0].Kind, Is.EqualTo(BeatKind.Reject));
        }

        [Test]
        public void Planner_OutcomeBeatsComeLast_AndWaitForSettle()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            LevelDefinition level = LevelTextParser.Parse(DemoLevel.Text.Replace("moves: 18", "moves: 1"), pieces);
            GameSession session = new GameSession(level, 3, pieces, DefaultPieces.CreateRecipes(), new FixedExtraMovesPolicy(), new LossStreakSignals());
            SwapMove move = session.GetValidMoves()[0];
            MoveResult result = session.TrySwap(move.A, move.B);
            Assert.That(session.State, Is.EqualTo(SessionState.OutOfMoves));
            List<Beat> beats = BeatPlanner.Plan(result.Events);
            Beat last = beats[beats.Count - 1];
            Assert.That(last.Kind, Is.EqualTo(BeatKind.Offer));
            Assert.That(last.WaitsForSettle, Is.True);
            Assert.That(beats[0].WaitsForSettle, Is.False);
        }

        [Test]
        public void CascadeDepth_CountsDistinctStepsWithMatches()
        {
            GameSession session = NewSession(5);
            int deepest = 0;
            for (int m = 0; m < 12 && session.State == SessionState.Playing; m++)
            {
                SwapMove move = session.GetValidMoves()[0];
                MoveResult result = session.TrySwap(move.A, move.B);
                int depth = BeatPlanner.CascadeDepth(result.Events);
                HashSet<int> steps = new HashSet<int>();
                foreach (BoardEvent e in result.Events)
                {
                    if (e is MatchEvent || e is BoosterActivatedEvent) steps.Add(e.CascadeStep);
                }

                Assert.That(depth, Is.EqualTo(steps.Count));
                deepest = System.Math.Max(deepest, depth);
            }

            Assert.That(deepest, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void ReleaseFractions_AreStateGatesPerKind()
        {
            Beat clear = new Beat(BeatKind.Clear, 0, new BoardEvent[0]);
            Beat drop = new Beat(BeatKind.Drop, 0, new BoardEvent[0]);
            Beat swap = new Beat(BeatKind.Swap, 0, new BoardEvent[0]);
            Assert.That(clear.ReleaseFraction, Is.LessThan(swap.ReleaseFraction), "boşluk açılırken düşme başlayabilir");
            Assert.That(drop.ReleaseFraction, Is.GreaterThan(swap.ReleaseFraction), "kaskad, taşlar inmeden açılmaz");
        }
    }
}
