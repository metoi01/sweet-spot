using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Runner;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Runner
{
    [TestFixture]
    public sealed class HeadlessRunnerTests
    {
        private static HeadlessRunner NewRunner(PieceRegistry pieces)
        {
            return new HeadlessRunner(pieces, DefaultPieces.CreateRecipes());
        }

        // --- Elle kurulmuş fikstür ("Two", 5x3): her hamle tam 3 kırmızı yok eder, zincirleme yok. ---

        [Test]
        public void FixtureLostInTheMainMovesAndWonAtTheFirstExtraMove()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.TwoLevel(6), 0, null, SimFixtures.TwoRefill());
            GameRecord r = HeadlessRunner.PlayOut(session, new ScriptedBot(SimFixtures.TwoFirstMove, SimFixtures.TwoSecondMove));

            Assert.IsFalse(r.Won);
            Assert.AreEqual(1, r.MovesUsed);
            Assert.AreEqual(0, r.MovesLeft);
            Assert.AreEqual(3, r.RemainingUnits);
            Assert.AreEqual(6, r.TotalUnits);
            Assert.AreEqual(1, r.MinExtraMovesToWin, "ikinci hamle (ilk uzatma hamlesi) hedefi tamamlar");
            CollectionAssert.AreEqual(new[] { 3, 0, 0, 0, 0, 0 }, r.RemainingByExtra, "E_max = 5 + 0 → 6 değer; kazanılınca sıfırda kalır");
            Assert.AreEqual(1, r.MaxCascadeDepth, "tek eşleşme, zincirleme yok");
            Assert.AreEqual(0, r.BoostersActivated);
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 1, 1, 1 }, r.MaxCascadeDepthByExtra, "e = 0 için 0; sonra birikimli en büyük derinlik");
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, r.BoostersActivatedByExtra);
            Assert.AreEqual("two", r.Level);
            Assert.AreEqual("scripted", r.Bot);
            Assert.AreEqual(0, r.Preview);
            Assert.AreEqual(0L, r.Seed);
        }

        [Test]
        public void FixtureWonInTheMainMovesHasNoExtensionData()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.TwoLevel(3), 0, null, SimFixtures.TwoRefill());
            GameRecord r = HeadlessRunner.PlayOut(session, new ScriptedBot(SimFixtures.TwoFirstMove));

            Assert.IsTrue(r.Won);
            Assert.AreEqual(0, r.RemainingUnits);
            Assert.AreEqual(0, r.MinExtraMovesToWin);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, r.RemainingByExtra);
            Assert.AreEqual(1, r.MaxCascadeDepth);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, r.MaxCascadeDepthByExtra, "kazanılmış oyunda uzatma hamlesi yok");
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, r.BoostersActivatedByExtra);
        }

        [Test]
        public void UnreachableGoalGivesMinusOneAndAFullLengthNonIncreasingTrace()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.TwoLevel(99), 0, null, SimFixtures.TwoRefill());
            GameRecord r = HeadlessRunner.PlayOut(session, new ScriptedBot(SimFixtures.TwoFirstMove, SimFixtures.TwoSecondMove));

            Assert.IsFalse(r.Won);
            Assert.AreEqual(-1, r.MinExtraMovesToWin);
            Assert.AreEqual(6, r.RemainingByExtra.Count);
            Assert.AreEqual(96, r.RemainingByExtra[0]);
            Assert.AreEqual(93, r.RemainingByExtra[1]);
            for (int e = 1; e < r.RemainingByExtra.Count; e++) Assert.LessOrEqual(r.RemainingByExtra[e], r.RemainingByExtra[e - 1]);
            Assert.Greater(r.RemainingByExtra[5], 0);
            Assert.LessOrEqual(r.RemainingByExtra[5], r.RemainingByExtra[1]);
        }

        // --- Gerçek botlarla genel tutarlılık ---

        [TestCase("random", SimFixtures.SyntheticOne, 25)]
        [TestCase("random", SimFixtures.SyntheticTwo, 25)]
        [TestCase("greedy", SimFixtures.SyntheticOne, 6)]
        [TestCase("greedy", SimFixtures.SyntheticTwo, 6)]
        public void RecordInvariantsHold(string botName, string levelText, int seeds)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HeadlessRunner runner = NewRunner(pieces);
            LevelDefinition level = LevelTextParser.Parse(levelText, pieces);
            IBot bot = BotFactory.Create(botName);
            int emax = RescueLimits.MaxExtraMoves + level.ContinueMoves;
            for (int seed = 0; seed < seeds; seed++)
            {
                GameRecord r = runner.Play(level, bot, seed);
                string who = botName + " " + level.Id + " tohum " + seed;
                Assert.AreEqual(emax + 1, r.RemainingByExtra.Count, who + ": uzunluk E_max + 1");
                Assert.AreEqual(emax + 1, r.MaxCascadeDepthByExtra.Count, who);
                Assert.AreEqual(emax + 1, r.BoostersActivatedByExtra.Count, who);
                Assert.AreEqual(r.RemainingUnits, r.RemainingByExtra[0], who);
                Assert.AreEqual(r.Won, r.RemainingUnits == 0, who);
                Assert.AreEqual(GameRecord.FindMinExtraMovesToWin(r.RemainingByExtra), r.MinExtraMovesToWin, who);
                Assert.AreEqual(r.Won, r.MinExtraMovesToWin == 0, who);
                Assert.LessOrEqual(r.MovesUsed, level.Moves, who);
                if (r.Won) Assert.AreEqual(level.Moves - r.MovesUsed, r.MovesLeft, who);
                else Assert.AreEqual(0, r.MovesLeft, who);
                Assert.AreEqual(level.Preview, r.Preview, who);
                Assert.AreEqual((long)seed, r.Seed, who);
                Assert.AreEqual(0, r.MaxCascadeDepthByExtra[0], who + ": e = 0 için 0");
                Assert.AreEqual(0, r.BoostersActivatedByExtra[0], who);
                for (int e = 1; e <= emax; e++)
                {
                    Assert.LessOrEqual(r.RemainingByExtra[e], r.RemainingByExtra[e - 1], who + ": kalan birim artmaz, e = " + e);
                    Assert.GreaterOrEqual(r.MaxCascadeDepthByExtra[e], r.MaxCascadeDepthByExtra[e - 1], who);
                    Assert.GreaterOrEqual(r.BoostersActivatedByExtra[e], r.BoostersActivatedByExtra[e - 1], who);
                }

                if (r.Won)
                {
                    for (int e = 0; e <= emax; e++) Assert.AreEqual(0, r.RemainingByExtra[e], who);
                }
            }
        }

        [Test]
        public void ExtensionLengthFollowsTheLevelsContinueMoves()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HeadlessRunner runner = NewRunner(pieces);
            GameRecord one = runner.Play(LevelTextParser.Parse(SimFixtures.SyntheticOne, pieces), new RandomBot(), 1);
            GameRecord two = runner.Play(LevelTextParser.Parse(SimFixtures.SyntheticTwo, pieces), new RandomBot(), 1);
            Assert.AreEqual(RescueLimits.MaxExtraMoves + 3, one.MaxExtraMoves);
            Assert.AreEqual(RescueLimits.MaxExtraMoves + 4, two.MaxExtraMoves);
        }

        // Bölünmezlik kuralı (§5): "önce +R telafi, sonra +N devam" gerçek akışı, ham kayıttaki tek seferde +(R+N) ile aynı oyunu verir.
        [TestCase("random", 25)]
        [TestCase("greedy", 6)]
        public void RescueThenContinueFlowMatchesTheRawRecord(string botName, int seeds)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            BoosterRecipeRegistry recipes = DefaultPieces.CreateRecipes();
            HeadlessRunner runner = new HeadlessRunner(pieces, recipes);
            LevelDefinition level = LevelTextParser.Parse(SimFixtures.SyntheticHard, pieces);
            IBot bot = BotFactory.Create(botName);
            int lostGames = 0;
            int withRescue = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                GameRecord record = runner.Play(level, bot, seed);
                GameSession s = new GameSession(level, seed, pieces, recipes, new AlwaysRescuePolicy(), null);
                int granted = 0;
                while (s.State != SessionState.Won && s.State != SessionState.Lost)
                {
                    if (s.State == SessionState.Playing)
                    {
                        PlayOne(s, bot);
                    }
                    else if (s.PendingRescue.HasValue)
                    {
                        granted += s.PendingRescue.Value.ExtraMoves;
                        withRescue++;
                        s.RespondToRescue(true);
                    }
                    else if (s.PendingContinue != null)
                    {
                        granted += s.PendingContinue.ExtraMoves;
                        s.RespondToContinue(true);
                    }
                    else
                    {
                        Assert.Fail("beklenmedik durum: " + s.State);
                    }
                }

                if (!record.Won) lostGames++;
                Assert.AreEqual(record.RemainingByExtra[granted], s.Goals.RemainingUnits, botName + " tohum " + seed + ", verilen ek hamle " + granted);
                Assert.AreEqual(record.RemainingByExtra[granted] == 0, s.State == SessionState.Won, botName + " tohum " + seed);
            }

            Assert.Greater(lostGames, 0, "uzatma yolu gerçekten sınandı");
            Assert.Greater(withRescue, 0, "telafi + devam birlikte sınandı");
        }

        private static void PlayOne(GameSession s, IBot bot)
        {
            SweetSpot.Core.Rules.SwapMove move = bot.ChooseMove(s);
            Assert.IsTrue(s.TrySwap(move.A, move.B).Accepted);
        }

        // --- Deney düzeni ---

        [Test]
        public void RunProducesLevelBotPreviewSeedOrderAndAppliesThePreview()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HeadlessRunner runner = NewRunner(pieces);
            List<LevelDefinition> levels = new List<LevelDefinition>
            {
                LevelTextParser.Parse(SimFixtures.SyntheticOne, pieces),
                LevelTextParser.Parse(SimFixtures.SyntheticTwo, pieces)
            };
            ExperimentConfig config = new ExperimentConfig(string.Empty, string.Empty, new[] { "random", "greedy" }, new[] { 0, 2 }, 3, 10);
            int progressCalls = 0;
            int lastDone = 0;
            int lastTotal = 0;
            List<GameRecord> records = runner.Run(config, levels, (done, total) =>
            {
                progressCalls++;
                lastDone = done;
                lastTotal = total;
            });

            Assert.AreEqual(2 * 2 * 2 * 3, records.Count);
            Assert.AreEqual(24, progressCalls);
            Assert.AreEqual(24, lastDone);
            Assert.AreEqual(24, lastTotal);
            int index = 0;
            for (int li = 0; li < 2; li++)
            {
                foreach (string bot in new[] { "random", "greedy" })
                {
                    foreach (int preview in new[] { 0, 2 })
                    {
                        for (int s = 0; s < 3; s++)
                        {
                            GameRecord r = records[index++];
                            Assert.AreEqual(levels[li].Id, r.Level);
                            Assert.AreEqual(bot, r.Bot);
                            Assert.AreEqual(preview, r.Preview);
                            Assert.AreEqual(10L + s, r.Seed, "tüm hücreler aynı tohumları kullanır (eşli tasarım)");
                        }
                    }
                }
            }
        }

        [Test]
        public void RandomBotRecordsDoNotDependOnThePreview()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HeadlessRunner runner = NewRunner(pieces);
            LevelDefinition level = LevelTextParser.Parse(SimFixtures.SyntheticTwo, pieces);
            ExperimentConfig config = new ExperimentConfig(string.Empty, string.Empty, new[] { "random" }, new[] { 0, 2 }, 6, 0);
            List<GameRecord> records = runner.Run(config, new[] { level }, null);
            for (int s = 0; s < 6; s++)
            {
                GameRecord closed = records[s];
                GameRecord open = records[6 + s];
                Assert.AreEqual(0, closed.Preview);
                Assert.AreEqual(2, open.Preview);
                Assert.AreEqual(closed.Won, open.Won);
                Assert.AreEqual(closed.MovesUsed, open.MovesUsed);
                CollectionAssert.AreEqual(closed.RemainingByExtra, open.RemainingByExtra);
                CollectionAssert.AreEqual(closed.MaxCascadeDepthByExtra, open.MaxCascadeDepthByExtra);
            }
        }

        [Test]
        public void SameConfigurationGivesByteIdenticalCsvAndMarkdown()
        {
            string firstCsv = RunSmall(out string firstMd);
            string secondCsv = RunSmall(out string secondMd);
            Assert.AreEqual(firstCsv, secondCsv);
            Assert.AreEqual(firstMd, secondMd);
            Assert.Greater(firstCsv.Length, 200);
        }

        [Test]
        public void TurkishAndHostileCulturesGiveTheSameCsvAndMarkdown()
        {
            string baselineMd;
            string baseline = RunSmall(out baselineMd);
            foreach (System.Globalization.CultureInfo culture in new[] { new System.Globalization.CultureInfo("tr-TR"), CultureScope.Hostile() })
            {
                using (new CultureScope(culture))
                {
                    string md;
                    string csv = RunSmall(out md);
                    Assert.AreEqual(baseline, csv, culture.Name);
                    Assert.AreEqual(baselineMd, md, culture.Name);
                }
            }
        }

        private static string RunSmall(out string markdown)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            HeadlessRunner runner = NewRunner(pieces);
            List<LevelDefinition> levels = new List<LevelDefinition>
            {
                LevelTextParser.Parse(SimFixtures.SyntheticOne, pieces),
                LevelTextParser.Parse(SimFixtures.SyntheticTwo, pieces)
            };
            ExperimentConfig config = new ExperimentConfig(string.Empty, string.Empty, new[] { "random", "greedy" }, new[] { 0, 2 }, 4, 0);
            List<GameRecord> records = runner.Run(config, levels, null);
            markdown = MarkdownReportWriter.Write(records);
            return CsvReportWriter.Write(records);
        }

        // --- Koruma ve yardımcılar ---

        [Test]
        public void PlayOutRejectsFinishedSessionsAndNulls()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession won = SimFixtures.NewSession(pieces, SimFixtures.TwoLevel(3), 0, null, SimFixtures.TwoRefill());
            won.TrySwap(SimFixtures.TwoFirstMove.A, SimFixtures.TwoFirstMove.B);
            Assert.AreEqual(SessionState.Won, won.State);
            Assert.Throws<ArgumentException>(() => HeadlessRunner.PlayOut(won, new RandomBot()));
            Assert.Throws<ArgumentNullException>(() => HeadlessRunner.PlayOut(null, new RandomBot()));
            Assert.Throws<ArgumentNullException>(() => HeadlessRunner.PlayOut(won, null));
        }

        [Test]
        public void ABotThatPicksAnInvalidMoveStopsTheRun()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            GameSession session = SimFixtures.NewSession(pieces, SimFixtures.TwoLevel(6), 0, null, SimFixtures.TwoRefill());
            SweetSpot.Core.Rules.SwapMove bad = new SweetSpot.Core.Rules.SwapMove(new SweetSpot.Core.Model.GridPos(0, 0), new SweetSpot.Core.Model.GridPos(2, 4));
            Assert.Throws<InvalidOperationException>(() => HeadlessRunner.PlayOut(session, new ScriptedBot(bad)));
        }

        [Test]
        public void WithPreviewChangesOnlyThePreview()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            LevelDefinition level = LevelTextParser.Parse(SimFixtures.SyntheticTwo, pieces);
            Assert.AreSame(level, LevelVariants.WithPreview(level, level.Preview));
            LevelDefinition variant = LevelVariants.WithPreview(level, 0);
            Assert.AreEqual(0, variant.Preview);
            Assert.AreEqual(level.Id, variant.Id);
            Assert.AreEqual(level.Tier, variant.Tier);
            Assert.AreEqual(level.Moves, variant.Moves);
            Assert.AreEqual(level.ContinueMoves, variant.ContinueMoves);
            Assert.AreEqual(level.Colors, variant.Colors);
            Assert.AreEqual(level.Width, variant.Width);
            Assert.AreEqual(level.Height, variant.Height);
            Assert.AreEqual(level.GoalCount, variant.GoalCount);
            for (int r = 0; r < level.Height; r++)
            {
                for (int c = 0; c < level.Width; c++) Assert.AreEqual(level.GetCell(r, c), variant.GetCell(r, c));
            }

            Assert.AreEqual(level.CreateGoalTracker().TotalUnits, variant.CreateGoalTracker().TotalUnits);
        }

        [Test]
        public void PreviewsAreViewsOntoTheSameFillQueue()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            LevelDefinition level = LevelTextParser.Parse(SimFixtures.SyntheticOne, pieces);
            GameSession two = new GameSession(LevelVariants.WithPreview(level, 2), 7, pieces, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), null);
            GameSession four = new GameSession(LevelVariants.WithPreview(level, 4), 7, pieces, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), null);
            for (int c = 0; c < two.Width; c++)
            {
                IReadOnlyList<int> a = two.GetPreview(c);
                IReadOnlyList<int> b = four.GetPreview(c);
                Assert.AreEqual(2, a.Count);
                Assert.AreEqual(4, b.Count);
                Assert.AreEqual(a[0], b[0]);
                Assert.AreEqual(a[1], b[1]);
            }
        }
    }
}
