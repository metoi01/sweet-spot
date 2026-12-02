using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Bots
{
    [TestFixture]
    public sealed class BotTests
    {
        private static IBot NewBot(string name)
        {
            return BotFactory.Create(name);
        }

        // Hem asıl hamleler hem 5 uzatma hamlesi boyunca bot yalnız geçerli hamle seçer ve oturum hamleyi kabul eder.
        [TestCase("random", SimFixtures.SyntheticOne, 12)]
        [TestCase("random", SimFixtures.SyntheticTwo, 12)]
        [TestCase("greedy", SimFixtures.SyntheticOne, 4)]
        [TestCase("greedy", SimFixtures.SyntheticTwo, 4)]
        public void BotsPlayOnlyValidMoves(string botName, string levelText, int seeds)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            IBot bot = NewBot(botName);
            int played = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                GameSession session = SimFixtures.NewSession(pieces, levelText, seed);
                for (int phase = 0; phase < 2; phase++)
                {
                    while (session.State == SessionState.Playing)
                    {
                        SwapMove move = bot.ChooseMove(session);
                        IReadOnlyList<SwapMove> valid = session.GetValidMoves();
                        bool listed = false;
                        for (int i = 0; i < valid.Count; i++)
                        {
                            if (valid[i].A == move.A && valid[i].B == move.B) listed = true;
                        }

                        Assert.IsTrue(listed, botName + " geçerli listede olmayan hamle seçti, tohum " + seed);
                        Assert.IsTrue(session.IsValidMove(move.A, move.B));
                        Assert.IsTrue(session.TrySwap(move.A, move.B).Accepted, botName + " geçersiz hamle oynadı");
                        played++;
                    }

                    if (session.State == SessionState.Won) break;
                    session = session.Clone();
                    session.GrantMoves(5);
                }
            }

            Assert.Greater(played, seeds * 2, "oyunlar gerçekten oynandı");
        }

        [Test]
        public void FactoryCreatesKnownBotsAndRejectsUnknown()
        {
            Assert.IsInstanceOf<RandomBot>(BotFactory.Create("random"));
            Assert.IsInstanceOf<GreedyBot>(BotFactory.Create("greedy"));
            Assert.IsTrue(BotFactory.IsKnown("greedy"));
            Assert.IsFalse(BotFactory.IsKnown("Greedy"), "adlar ordinal ve küçük harf");
            Assert.IsFalse(BotFactory.IsKnown("lookahead"), "LookaheadBot genişletme listesinde, yazılmadı");
            Assert.Throws<ArgumentException>(() => BotFactory.Create("lookahead"));
            Assert.AreEqual("random", new RandomBot().Name);
            Assert.AreEqual("greedy", new GreedyBot().Name);
            Assert.AreNotEqual("greedy", new GreedyBot(false).Name, "hile yapan karşılaştırma botu deney adıyla karışmaz");
        }

        [Test]
        public void RandomBotIsDeterministicForTheSameState()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            for (int seed = 0; seed < 10; seed++)
            {
                GameSession a = SimFixtures.NewSession(pieces, SimFixtures.SyntheticOne, seed);
                GameSession b = SimFixtures.NewSession(pieces, SimFixtures.SyntheticOne, seed);
                SwapMove ma = new RandomBot().ChooseMove(a);
                SwapMove mb = new RandomBot().ChooseMove(b);
                Assert.AreEqual(ma.A, mb.A);
                Assert.AreEqual(ma.B, mb.B);
            }
        }

        [Test]
        public void RandomBotUsesTheBotStreamNotAConstant()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HashSet<string> distinct = new HashSet<string>();
            for (int seed = 0; seed < 40; seed++)
            {
                GameSession session = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(0), seed, null, SimFixtures.MaskRefill(Yellow(), Purple(), Blue()));
                SwapMove move = new RandomBot().ChooseMove(session);
                distinct.Add(move.A + ">" + move.B);
            }

            Assert.GreaterOrEqual(distinct.Count, 3, "sabit tahtada farklı tohumlar farklı hamle seçer");
        }

        [Test]
        public void RandomBotMatchesTheBotStreamFormula()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(0), 5, null, SimFixtures.MaskRefill(Yellow(), Purple(), Blue()));
            IReadOnlyList<SwapMove> valid = session.GetValidMoves();
            int index = CounterRng.Range(CounterRng.Hash(5, RngStream.Bot, 0UL, 0UL), valid.Count);
            SwapMove move = new RandomBot().ChooseMove(session);
            Assert.AreEqual(valid[index].A, move.A);
            Assert.AreEqual(valid[index].B, move.B);
        }

        [TestCase("random")]
        [TestCase("greedy")]
        public void BotDecisionIgnoresMovesLeft(string botName)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            IBot bot = NewBot(botName);
            for (int seed = 0; seed < 6; seed++)
            {
                GameSession few = SimFixtures.NewSession(pieces, SimFixtures.SyntheticOne, seed);
                GameSession many = few.Clone();
                many.GrantMoves(5);
                Assert.AreNotEqual(few.MovesLeft, many.MovesLeft);
                SwapMove a = bot.ChooseMove(few);
                SwapMove b = bot.ChooseMove(many);
                Assert.AreEqual(a.A, b.A, botName + " tohum " + seed);
                Assert.AreEqual(a.B, b.B, botName + " tohum " + seed);
            }
        }

        [Test]
        public void BotDecisionIgnoresMovesLeftAfterSeveralMoves()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GreedyBot bot = new GreedyBot();
            GameSession few = SimFixtures.NewSession(pieces, SimFixtures.SyntheticTwo, 3);
            GameSession many = few.Clone();
            many.GrantMoves(4);
            for (int i = 0; i < 6; i++)
            {
                SwapMove a = bot.ChooseMove(few);
                SwapMove b = bot.ChooseMove(many);
                Assert.AreEqual(a.A, b.A, "hamle " + i);
                Assert.AreEqual(a.B, b.B, "hamle " + i);
                few.TrySwap(a.A, a.B);
                many.TrySwap(b.A, b.B);
            }
        }

        [Test]
        public void RandomBotDoesNotLookAtThePreview()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            for (int seed = 0; seed < 8; seed++)
            {
                GameSession closed = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(0), seed, null, SimFixtures.MaskRefill(Yellow(), Purple(), Blue()));
                GameSession open = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(3), seed, null, SimFixtures.MaskRefill(Yellow(), Purple(), Blue()));
                SwapMove a = new RandomBot().ChooseMove(closed);
                SwapMove b = new RandomBot().ChooseMove(open);
                Assert.AreEqual(a.A, b.A);
                Assert.AreEqual(a.B, b.B);
            }
        }

        // Tüm geçerli hamleleri maskeli klonda dener; en iyi (kazanç, temizlenen) çiftine sahip İLK hamleyi ve eşit sayısını döner.
        private static SwapMove BruteForceBest(GameSession session, out int tied, out string dump)
        {
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            int bestGain = int.MinValue;
            int bestCleared = int.MinValue;
            SwapMove best = moves[0];
            tied = 0;
            System.Text.StringBuilder log = new System.Text.StringBuilder();
            int before = session.Goals.RemainingUnits;
            for (int i = 0; i < moves.Count; i++)
            {
                GameSession trial = MaskedOracle.CloneMasked(session);
                MoveResult result = trial.TrySwap(moves[i].A, moves[i].B);
                int gain = before - trial.Goals.RemainingUnits;
                int cleared = 0;
                for (int e = 0; e < result.Events.Count; e++)
                {
                    if (result.Events[e] is PieceDestroyedEvent) cleared++;
                }

                log.Append(moves[i].A).Append(">").Append(moves[i].B).Append(":").Append(gain).Append("/").Append(cleared).Append(" ");
                if (gain > bestGain || (gain == bestGain && cleared > bestCleared))
                {
                    bestGain = gain;
                    bestCleared = cleared;
                    best = moves[i];
                    tied = 1;
                }
                else if (gain == bestGain && cleared == bestCleared)
                {
                    tied++;
                }
            }

            dump = log.ToString();
            return best;
        }

        [Test]
        public void GreedyChoosesTheFirstOfTheBestMovesInRowColumnOrder()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(0), 0, null, SimFixtures.MaskRefill(Yellow(), Purple(), Blue()));
            int tied;
            string dump;
            SwapMove expected = BruteForceBest(session, out tied, out dump);
            Assert.GreaterOrEqual(tied, 2, "fikstürde eşit en iyi hamleler var: eşitlik bozma kuralı sınanıyor. Hamleler (kazanç/temizlenen): " + dump);
            SwapMove chosen = new GreedyBot().ChooseMove(session);
            Assert.AreEqual(expected.A, chosen.A);
            Assert.AreEqual(expected.B, chosen.B);
        }

        [Test]
        public void GreedyPrefersGoalProgressOverClearedCount()
        {
            // Üstte 3 kırmızı (kazanç 3, temizlenen 3) ile yan yana başka renkten 3 taş (kazanç 0, temizlenen 3): kırmızı seçilir.
            PieceRegistry pieces = SimFixtures.NewRegistry();
            string text = "id: pref\nmoves: 5\ncontinue: 0\ncolors: 5\npreview: 0\ngoal: collect red 9\ngrid:\n" +
                          "G G U Y P\nU Y G U Y\nR R P R Y\nY P U G R\n";
            GameSession session = SimFixtures.NewSession(pieces, text, 0, null, new SequenceRefill(
                new[] { SimFixtures.Purple }, new[] { SimFixtures.Yellow }, new[] { SimFixtures.Blue }, new[] { SimFixtures.Green }, new[] { SimFixtures.Purple }));
            SwapMove chosen = new GreedyBot().ChooseMove(session);
            GameSession trial = session.Clone();
            trial.TrySwap(chosen.A, chosen.B);
            Assert.Greater(session.Goals.RemainingUnits - trial.Goals.RemainingUnits, 0, "seçilen hamle hedefe ilerletir");
        }

        [Test]
        public void GreedyIsDeterministic()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            for (int seed = 0; seed < 4; seed++)
            {
                GameSession session = SimFixtures.NewSession(pieces, SimFixtures.SyntheticTwo, seed);
                SwapMove a = new GreedyBot().ChooseMove(session);
                SwapMove b = new GreedyBot().ChooseMove(session);
                Assert.AreEqual(a.A, b.A);
                Assert.AreEqual(a.B, b.B);
            }
        }

        [Test]
        public void GreedyDoesNotChangeTheRealSession()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.SyntheticOne, 2);
            int movesLeft = session.MovesLeft;
            int remaining = session.Goals.RemainingUnits;
            string board = BoardText(session);
            new GreedyBot().ChooseMove(session);
            Assert.AreEqual(movesLeft, session.MovesLeft);
            Assert.AreEqual(remaining, session.Goals.RemainingUnits);
            Assert.AreEqual(board, BoardText(session));
            Assert.AreEqual(0, session.MovesUsed);
        }

        internal static string BoardText(GameSession session)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int r = 0; r < session.Height; r++)
            {
                for (int c = 0; c < session.Width; c++) sb.Append(session.PieceAt(new GridPos(r, c)).ToString()).Append(' ');
                sb.Append('\n');
            }

            return sb.ToString();
        }

        private static int Yellow() { return SimFixtures.Yellow; }

        private static int Purple() { return SimFixtures.Purple; }

        private static int Blue() { return SimFixtures.Blue; }
    }

    [TestFixture]
    public sealed class MaskedOracleTests
    {
        private static List<int> SpawnTypes(MoveResult result)
        {
            List<int> types = new List<int>();
            for (int i = 0; i < result.Events.Count; i++)
            {
                SpawnEvent spawn = result.Events[i] as SpawnEvent;
                if (spawn != null) types.Add(spawn.Piece.Type);
            }

            return types;
        }

        private static GameSession MaskSession(PieceRegistry pieces, int preview, int s0, int s1, int s2)
        {
            return SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(preview), 0, null, SimFixtures.MaskRefill(s0, s1, s2));
        }

        [Test]
        public void RegisterUnknownAddsAColorlessTypeAndIsIdempotent()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            int count = pieces.Count;
            int colors = pieces.ColorCount;
            int type = MaskedOracle.RegisterUnknown(pieces);
            Assert.AreEqual(count, type);
            Assert.AreEqual(colors, pieces.ColorCount, "bilinmeyen taş renk sayılmaz");
            Assert.AreEqual(-1, pieces.Get(type).ColorId);
            Assert.AreEqual(type, MaskedOracle.RegisterUnknown(pieces));
            Assert.AreEqual(count + 1, pieces.Count);
        }

        [Test]
        public void UnknownPieceNeverMatchesAndIsNotABooster()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            int unknown;
            Assert.IsTrue(pieces.TryGetById(MaskedOracle.UnknownId, out unknown));
            Piece piece = pieces.Create(unknown);
            Assert.IsFalse(pieces.BehaviorOf(unknown).CanMatch(in piece));
            Assert.IsFalse(pieces.BehaviorOf(unknown).IsBooster);
        }

        [Test]
        public void MaskingWithoutARegisteredUnknownIsAnError()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.MaskLevel(0), 0, null, SimFixtures.MaskRefill(3, 4, 2));
            Assert.Throws<InvalidOperationException>(() => MaskedOracle.CloneMasked(session));
        }

        [Test]
        public void MaskedCloneKeepsTheBoardGoalsAndCounters()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = MaskSession(pieces, 2, 3, 4, 2);
            GameSession clone = MaskedOracle.CloneMasked(session);
            Assert.AreEqual(BotTests.BoardText(session), BotTests.BoardText(clone));
            Assert.AreEqual(session.Goals.RemainingUnits, clone.Goals.RemainingUnits);
            Assert.AreEqual(session.MovesLeft, clone.MovesLeft);
            Assert.AreEqual(session.MovesUsed, clone.MovesUsed);
            Assert.AreEqual(session.PreviewDepth, clone.PreviewDepth);
        }

        [Test]
        public void MaskedCloneKnowsExactlyThePreviewedFillTypes()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            int unknown;
            pieces.TryGetById(MaskedOracle.UnknownId, out unknown);
            GameSession session = MaskSession(pieces, 2, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue);
            GameSession clone = MaskedOracle.CloneMasked(session);
            for (int c = 0; c < session.Width; c++)
            {
                CollectionAssert.AreEqual(session.GetPreview(c), clone.GetPreview(c), "görünen önizleme aynı, sütun " + c);
            }

            // Önizleme 0: klon hiçbir dolum taşı görmez.
            GameSession closed = MaskedOracle.CloneMasked(MaskSession(pieces, 0, 3, 4, 2));
            for (int c = 0; c < closed.Width; c++) Assert.AreEqual(0, closed.GetPreview(c).Count);
        }

        [Test]
        public void FillBeyondThePreviewIsTheUnknownPiece()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            int unknown;
            pieces.TryGetById(MaskedOracle.UnknownId, out unknown);
            // Önizleme 1: ilk dolum görünür (kırmızı), ikincisi görünmez. Hamle sağ üstte iki kez dolum çeker (zincirleme).
            GameSession masked = MaskedOracle.CloneMasked(MaskSession(pieces, 1, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue));
            MoveResult maskedResult = masked.TrySwap(SimFixtures.MaskCascadeMove.A, SimFixtures.MaskCascadeMove.B);
            CollectionAssert.AreEqual(new[] { SimFixtures.Red, SimFixtures.Red, SimFixtures.Red, unknown, unknown, unknown }, SpawnTypes(maskedResult));

            // Maskesiz klon aynı hamlede gerçek ikinci dolumu görür.
            GameSession open = MaskSession(pieces, 1, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue).Clone();
            MoveResult openResult = open.TrySwap(SimFixtures.MaskCascadeMove.A, SimFixtures.MaskCascadeMove.B);
            List<int> openTypes = SpawnTypes(openResult);
            Assert.AreEqual(SimFixtures.Yellow, openTypes[3]);
            Assert.AreEqual(SimFixtures.Purple, openTypes[4]);
            Assert.AreEqual(SimFixtures.Blue, openTypes[5]);
        }

        [Test]
        public void MaskedClonesCannotLeakFillBeyondThePreview()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            // İki oturum yalnız görünmeyen (ikinci) dolum taşlarında ayrışır.
            GameSession a = MaskSession(pieces, 1, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue);
            GameSession b = MaskSession(pieces, 1, SimFixtures.Green, SimFixtures.Yellow, SimFixtures.Purple);
            SwapMove move = SimFixtures.MaskCascadeMove;

            List<int> maskedA = SpawnTypes(MaskedOracle.CloneMasked(a).TrySwap(move.A, move.B));
            List<int> maskedB = SpawnTypes(MaskedOracle.CloneMasked(b).TrySwap(move.A, move.B));
            CollectionAssert.AreEqual(maskedA, maskedB, "maskeli klon, görünmeyen dolum taşlarına bağlı değil");

            List<int> openA = SpawnTypes(a.Clone().TrySwap(move.A, move.B));
            List<int> openB = SpawnTypes(b.Clone().TrySwap(move.A, move.B));
            CollectionAssert.AreNotEqual(openA, openB, "kontrol: maskesiz klon ayrışır, yani test sızıntıyı yakalayabilir");
        }

        [Test]
        public void UnknownPiecesNeverCreateMatchesInTheClone()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession closed = MaskedOracle.CloneMasked(MaskSession(pieces, 0, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue));
            int before = closed.Goals.RemainingUnits;
            closed.TrySwap(SimFixtures.MaskCascadeMove.A, SimFixtures.MaskCascadeMove.B);
            Assert.AreEqual(3, before - closed.Goals.RemainingUnits, "bilinmeyen dolum zincirleme üretmez: yalnız ilk 3 kırmızı");
        }

        [Test]
        public void MaskHidesTheCascadeFromTheGreedyBotButNotFromTheOracleBot()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = MaskSession(pieces, 0, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue);
            SwapMove oracleMove = new GreedyBot(false).ChooseMove(session);
            SwapMove maskedMove = new GreedyBot().ChooseMove(session);
            Assert.AreEqual(SimFixtures.MaskCascadeMove.A, oracleMove.A, "maskesiz bot zinciri görür ve onu seçer");
            Assert.AreEqual(SimFixtures.MaskCascadeMove.B, oracleMove.B);
            Assert.IsFalse(maskedMove.A == oracleMove.A && maskedMove.B == oracleMove.B, "maskeli bot zinciri göremez, aynı hamleyi seçmez");
        }

        [Test]
        public void VisiblePreviewIsStillUsedByTheMaskedBot()
        {
            // Önizleme 2: zinciri doğuran ilk dolum (kırmızı x3) görünür; maskeli bot da hamleyi seçer.
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = MaskSession(pieces, 2, SimFixtures.Yellow, SimFixtures.Purple, SimFixtures.Blue);
            SwapMove maskedMove = new GreedyBot().ChooseMove(session);
            Assert.AreEqual(SimFixtures.MaskCascadeMove.A, maskedMove.A);
            Assert.AreEqual(SimFixtures.MaskCascadeMove.B, maskedMove.B);
        }
    }
}
