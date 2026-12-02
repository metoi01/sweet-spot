using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// Sözleşme testleri: başlangıç tahtası, dolum bağımsızlığı, olay sözleşmesi (100 tohum x 30 hamle),
    /// determinizm, altın tekrar ve kültür bağımsızlığı. Tahta 7x8; kutu (B), iki canlı engel (T) ve bir delik içerir.
    /// </summary>
    public sealed class SessionContractTests
    {
        private const string Grid = ".......\n..B..T.\n.......\n.T..#..\n.......\n...B...\n.......\n.......";

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
            reg.Register(new PieceDefinition("tough", 'T', DefaultPieces.BlockerBehaviorKey, -1, 2, false, false));
        }

        private LevelDefinition RandomLevel(int moves = 60, int colors = 5, string goals = "collect red 9999")
        {
            return Fixtures.Level(reg, Fixtures.LevelText("rnd", moves, 5, colors, goals, Grid));
        }

        private GameSession NewSession(LevelDefinition level, long seed, IRescuePolicy policy = null)
        {
            return Fixtures.NewSession(reg, level, seed, policy);
        }

        // ---- başlangıç tahtası ----

        [Test]
        public void InitialBoard_IsSettledWithAValidMove_ForManySeeds()
        {
            LevelDefinition level = RandomLevel();
            for (long seed = 0; seed < 200; seed++)
            {
                GameSession session = NewSession(level, seed);
                Board board = Board.FromSnapshot(session.Snapshot());
                Assert.AreEqual(0, MatchFinder.Find(board, reg).Count, "tohum " + seed + ": hazır eşleşme");
                Assert.IsTrue(MoveValidator.HasValidMove(board, reg), "tohum " + seed + ": geçerli hamle yok");
                for (int r = 0; r < board.Height; r++)
                {
                    for (int c = 0; c < board.Width; c++) Assert.IsFalse(board.Get(r, c).IsEmpty, "tohum " + seed + ": boş hücre");
                }
            }
        }

        [Test]
        public void InitialBoard_KeepsFixedCells_AndUsesOnlyTheLevelColorsElsewhere()
        {
            LevelDefinition level = RandomLevel(60, 3);
            int box = Fixtures.TypeOf(reg, 'B');
            int tough = Fixtures.TypeOf(reg, 'T');
            HashSet<int> allowed = new HashSet<int> { 0, 1, 2 };
            for (long seed = 0; seed < 50; seed++)
            {
                GameSession session = NewSession(level, seed);
                Assert.AreEqual(new Piece(box, 1), session.PieceAt(new GridPos(1, 2)));
                Assert.AreEqual(new Piece(tough, 2), session.PieceAt(new GridPos(1, 5)), "iki canlı engel tam canla başlar");
                Assert.IsTrue(session.PieceAt(new GridPos(3, 4)).IsHole);
                for (int r = 0; r < session.Height; r++)
                {
                    for (int c = 0; c < session.Width; c++)
                    {
                        if (level.GetCell(r, c) != LevelDefinition.RandomCell) continue;
                        Assert.IsTrue(allowed.Contains(session.PieceAt(new GridPos(r, c)).Type), "tohum " + seed + " hücre " + r + "," + c);
                    }
                }
            }
        }

        [Test]
        public void InitialBoard_IsDeterministic_AndDependsOnTheSeed()
        {
            LevelDefinition level = RandomLevel();
            HashSet<string> digests = new HashSet<string>();
            for (long seed = 0; seed < 20; seed++)
            {
                string first = NewSession(level, seed).Snapshot().Digest();
                Assert.AreEqual(first, NewSession(level, seed).Snapshot().Digest());
                digests.Add(first);
            }

            Assert.GreaterOrEqual(digests.Count, 18, "tohumlar neredeyse hep farklı tahta vermeli");
        }

        [Test]
        public void FixedLayoutThatCannotBeSettled_Throws()
        {
            LevelDefinition withMatch = Fixtures.Level(reg, Fixtures.LevelText("m", 5, 2, 3, "collect red 1", "RRR\nGUG"));
            Assert.Throws<InvalidOperationException>(() => NewSession(withMatch, 1));
            LevelDefinition stuck = Fixtures.Level(reg, Fixtures.LevelText("s", 5, 2, 5, "collect red 1", "PYP\nGUG\nYPY"));
            Assert.Throws<InvalidOperationException>(() => NewSession(stuck, 1));
        }

        // ---- dolum bağımsızlığı (Açık Dolum'un temeli) ----

        private static Dictionary<string, int> SpawnMap(IEnumerable<BoardEvent> events)
        {
            Dictionary<string, int> map = new Dictionary<string, int>();
            foreach (SpawnEvent spawn in events.OfType<SpawnEvent>()) map[spawn.Column + ":" + spawn.QueueIndex] = spawn.PieceType;
            return map;
        }

        [Test]
        public void TheKthRefillPieceOfAColumn_DoesNotDependOnThePlayersMoves()
        {
            LevelDefinition level = RandomLevel();
            List<BoardEvent> eventsA = Fixtures.Play(NewSession(level, 11), 1, 25, true, true);
            List<BoardEvent> eventsB = Fixtures.Play(NewSession(level, 11), 2, 25, true, true);
            Dictionary<string, int> a = SpawnMap(eventsA);
            Dictionary<string, int> b = SpawnMap(eventsB);

            int overlap = 0;
            foreach (KeyValuePair<string, int> pair in a)
            {
                int other;
                if (!b.TryGetValue(pair.Key, out other)) continue;
                overlap++;
                Assert.AreEqual(pair.Value, other, "sütun:sıra " + pair.Key);
            }

            Assert.Greater(overlap, 30, "karşılaştırılan ortak dolum taşı çok az");
            Assert.AreNotEqual(Describe(eventsA), Describe(eventsB), "iki oyuncu farklı oynamış olmalı; yoksa test bir şey ölçmüyor");
            Assert.AreNotEqual(a.Count, 0);
        }

        // ---- olay sözleşmesi ----

        private sealed class KindCounts
        {
            public int BoostersCreated, BoostersActivated, Damaged, Destroyed, Falls, Spawns, Shuffles, Rejected, Rescues, Continues, Ended;
        }

        private void RunContract(LevelDefinition level, int seeds, int moves, IRescuePolicy policyTemplate, KindCounts counts)
        {
            for (long seed = 0; seed < seeds; seed++)
            {
                GameSession session = NewSession(level, seed, policyTemplate);
                Board replay = Board.FromSnapshot(session.Snapshot());
                ulong step = 0;
                for (int move = 0; move < moves; move++)
                {
                    if (session.State == SessionState.Won || session.State == SessionState.Lost) break;
                    MoveResult result;
                    if (session.State == SessionState.OutOfMoves)
                    {
                        result = session.PendingRescue.HasValue ? session.RespondToRescue(true) : session.RespondToContinue(true);
                    }
                    else
                    {
                        IReadOnlyList<SwapMove> valid = session.GetValidMoves();
                        Assert.Greater(valid.Count, 0, "tohum " + seed + ": oynanabilir durumda geçerli hamle olmalı");
                        int pick = SweetSpot.Core.Rng.CounterRng.Range(SweetSpot.Core.Rng.CounterRng.Hash(seed, SweetSpot.Core.Rng.RngStream.Bot, step++, 0), valid.Count);
                        result = session.TrySwap(valid[pick].A, valid[pick].B);
                        if (move % 7 == 3)
                        {
                            // Zaman zaman geçersiz takas da dene: tahtayı değiştirmemeli.
                            MoveResult rejected = session.TrySwap(new GridPos(0, 0), new GridPos(0, 2));
                            Assert.IsFalse(rejected.Accepted);
                            BoardReplay.Apply(replay, rejected.Events);
                            counts.Rejected += rejected.Events.Count;
                        }
                    }

                    BoardReplay.Apply(replay, result.Events);
                    Assert.AreEqual(session.Snapshot(), replay.Snapshot(),
                        "tohum " + seed + " hamle " + move + ": olaylar uygulanınca çekirdek tahtası çıkmalı");
                    Count(result.Events, counts);
                }
            }
        }

        private static void Count(IEnumerable<BoardEvent> events, KindCounts counts)
        {
            foreach (BoardEvent e in events)
            {
                if (e is BoosterCreatedEvent) counts.BoostersCreated++;
                else if (e is BoosterActivatedEvent) counts.BoostersActivated++;
                else if (e is PieceDamagedEvent) counts.Damaged++;
                else if (e is PieceDestroyedEvent) counts.Destroyed++;
                else if (e is FallEvent) counts.Falls++;
                else if (e is SpawnEvent) counts.Spawns++;
                else if (e is ShuffleEvent) counts.Shuffles++;
                else if (e is RescueOfferedEvent) counts.Rescues++;
                else if (e is ContinueOfferedEvent) counts.Continues++;
                else if (e is SessionEndedEvent) counts.Ended++;
            }
        }

        [Test]
        public void EventContract_100Seeds_x30Moves_ReplayedEventsGiveTheCoreBoard()
        {
            KindCounts counts = new KindCounts();
            RunContract(RandomLevel(60), 100, 30, null, counts);
            // Test gerçekten çeşitli olaylar üretmiş mi (yoksa sözleşme bir şey ölçmez).
            Assert.Greater(counts.Spawns, 1000, "dolum");
            Assert.Greater(counts.Falls, 500, "düşme");
            Assert.Greater(counts.Destroyed, 1000, "yok olma");
            Assert.Greater(counts.Damaged, 0, "iki canlı engel hasar görmeli");
            Assert.Greater(counts.BoostersCreated, 0, "booster doğumu");
            Assert.Greater(counts.BoostersActivated, 0, "booster etkinleşmesi");
            Assert.Greater(counts.Rejected, 0, "reddedilen takaslar");
        }

        [Test]
        public void EventContract_HoldsAcrossRescueAndContinueFlows()
        {
            KindCounts counts = new KindCounts();
            RunContract(RandomLevel(6, 4, "collect red 40"), 60, 30, new FixedExtraMovesPolicy(), counts);
            Assert.Greater(counts.Continues, 0, "devam teklifleri akışa girmeli");
            Assert.Greater(counts.Ended, 0, "oturumlar bitmeli");
        }

        // ---- determinizm ----

        private static string Describe(IEnumerable<BoardEvent> events)
        {
            StringBuilder sb = new StringBuilder();
            foreach (BoardEvent e in events)
            {
                sb.Append(e.GetType().Name).Append('@').Append(e.CascadeStep);
                SpawnEvent spawn = e as SpawnEvent;
                if (spawn != null) sb.Append(':').Append(spawn.Column).Append('/').Append(spawn.QueueIndex).Append('/').Append(spawn.Row).Append('/').Append(spawn.PieceType);
                FallEvent fall = e as FallEvent;
                if (fall != null) sb.Append(':').Append(fall.From).Append(fall.To);
                SwapEvent swap = e as SwapEvent;
                if (swap != null) sb.Append(':').Append(swap.A).Append(swap.B);
                sb.Append(';');
            }

            return sb.ToString();
        }

        private string RunDescribed(long seed, long playerSeed, int moves, out string digest)
        {
            GameSession session = NewSession(RandomLevel(), seed);
            List<BoardEvent> events = Fixtures.Play(session, playerSeed, moves, true, true);
            digest = session.Snapshot().Digest();
            return Describe(events);
        }

        [Test]
        public void SameSeedAndMoves_GiveTheSameEventsAndBoard()
        {
            string digestA, digestB;
            string a = RunDescribed(42, 7, 20, out digestA);
            string b = RunDescribed(42, 7, 20, out digestB);
            Assert.AreEqual(a, b);
            Assert.AreEqual(digestA, digestB);
        }

        [Test]
        public void DifferentSeeds_GiveDifferentGames()
        {
            string digestA, digestB;
            RunDescribed(42, 7, 20, out digestA);
            RunDescribed(43, 7, 20, out digestB);
            Assert.AreNotEqual(digestA, digestB);
        }

        [Test]
        public void GoldenReplay_SeedAndMoveList_GiveAFixedFinalBoard()
        {
            // Altın değer: tohum 42, oyuncu tohumu 7, 20 hamle, 7x8 seviye. Kural, dolum ya da sıralama değişirse bu özet değişir.
            string digest;
            RunDescribed(42, 7, 20, out digest);
            Assert.AreEqual("69f4fa1fd78eb0dc", digest);
        }

        [Test]
        public void TurkishCulture_GivesTheSameGame()
        {
            string baselineDigest, turkishDigest;
            string baseline = RunDescribed(42, 7, 20, out baselineDigest);
            string turkish;
            using (new CultureScope("tr-TR")) turkish = RunDescribed(42, 7, 20, out turkishDigest);
            Assert.AreEqual(baseline, turkish);
            Assert.AreEqual(baselineDigest, turkishDigest);
        }
    }
}
