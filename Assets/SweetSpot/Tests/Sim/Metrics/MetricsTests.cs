using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Model;
using SweetSpot.Sim.Metrics;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Tests.Metrics
{
    [TestFixture]
    public sealed class WilsonIntervalTests
    {
        // Bilinen %95 Wilson değerleri (elle hesaplandı: merkez (p + z²/2n) / (1 + z²/n), yarı genişlik z·√(p(1-p)/n + z²/4n²) / (1 + z²/n)).
        [TestCase(500, 1000, 0.4691, 0.5309)]
        [TestCase(5, 10, 0.2366, 0.7634)]
        [TestCase(0, 10, 0.0, 0.2775)]
        [TestCase(10, 10, 0.7225, 1.0)]
        public void KnownValues(int successes, int trials, double expectedLow, double expectedHigh)
        {
            double low;
            double high;
            WilsonInterval.Compute(successes, trials, out low, out high);
            Assert.AreEqual(expectedLow, low, 0.0005);
            Assert.AreEqual(expectedHigh, high, 0.0005);
        }

        [Test]
        public void HalfWidthAtHalfWithThousandTrialsIsAboutThreePointOnePoints()
        {
            double low;
            double high;
            WilsonInterval.Compute(500, 1000, out low, out high);
            double half = (high - low) / 2.0;
            Assert.AreEqual(0.031, half, 0.0005, "tasarım belgesi §5: p = 0,5 ve N = 1000'de yarı genişlik ≈ ±3,1 puan");
        }

        [Test]
        public void ZIsTheNinetyFivePercentNormalQuantile()
        {
            Assert.AreEqual(1.959963984540054, WilsonInterval.Z95, 1e-12);
        }

        [Test]
        public void ZeroTrialsGiveTheWholeRange()
        {
            double low;
            double high;
            WilsonInterval.Compute(0, 0, out low, out high);
            Assert.AreEqual(0.0, low);
            Assert.AreEqual(1.0, high);
        }

        [Test]
        public void IntervalContainsTheObservedRateAndStaysInsideUnitRange()
        {
            for (int trials = 1; trials <= 40; trials++)
            {
                for (int successes = 0; successes <= trials; successes++)
                {
                    double low;
                    double high;
                    WilsonInterval.Compute(successes, trials, out low, out high);
                    double p = successes / (double)trials;
                    Assert.LessOrEqual(0.0, low);
                    Assert.GreaterOrEqual(1.0, high);
                    Assert.LessOrEqual(low, p + 1e-12, successes + "/" + trials);
                    Assert.GreaterOrEqual(high, p - 1e-12, successes + "/" + trials);
                }
            }
        }

        [Test]
        public void IntervalNarrowsAsTrialsGrow()
        {
            double lowSmall;
            double highSmall;
            double lowBig;
            double highBig;
            WilsonInterval.Compute(50, 100, out lowSmall, out highSmall);
            WilsonInterval.Compute(500, 1000, out lowBig, out highBig);
            Assert.Less(highBig - lowBig, highSmall - lowSmall);
        }

        [Test]
        public void InvalidArgumentsThrow()
        {
            double low;
            double high;
            Assert.Throws<ArgumentOutOfRangeException>(() => WilsonInterval.Compute(-1, 10, out low, out high));
            Assert.Throws<ArgumentOutOfRangeException>(() => WilsonInterval.Compute(11, 10, out low, out high));
            Assert.Throws<ArgumentOutOfRangeException>(() => WilsonInterval.Compute(0, -1, out low, out high));
        }
    }

    [TestFixture]
    public sealed class MetricsAggregatorTests
    {
        private static GameRecord Record(string level, string bot, int preview, long seed, bool won, int movesLeft, int remaining, int minExtra)
        {
            return new GameRecord(level, bot, preview, seed, won, 10 - movesLeft, movesLeft, remaining, 20, minExtra,
                new[] { remaining, 0 }, 1, 0, new[] { 0, 0 }, new[] { 0, 0 });
        }

        // Greedy, seviye "a", önizleme 2: 4 kazanım (kalan hamle 0,1,3,5) ve 6 kayıp (kalan birim 1,2,3,4,7,12).
        private static List<GameRecord> HandBuiltCell()
        {
            List<GameRecord> cell = new List<GameRecord>();
            int[] winMovesLeft = { 0, 1, 3, 5 };
            for (int i = 0; i < winMovesLeft.Length; i++) cell.Add(Record("a", "greedy", 2, i, true, winMovesLeft[i], 0, 0));
            int[] lossRemaining = { 1, 2, 3, 4, 7, 12 };
            int[] lossMinExtra = { 1, 3, 4, -1, -1, -1 };
            for (int i = 0; i < lossRemaining.Length; i++) cell.Add(Record("a", "greedy", 2, 4 + i, false, 0, lossRemaining[i], lossMinExtra[i]));
            return cell;
        }

        [Test]
        public void CellMetricsMatchHandComputedValues()
        {
            LevelMetrics m = MetricsAggregator.Compute(HandBuiltCell());
            Assert.AreEqual(10, m.Games);
            Assert.AreEqual(4, m.Wins);
            Assert.AreEqual(6, m.Losses);
            Assert.AreEqual(0.4, m.WinRate, 1e-12);
            Assert.AreEqual(2.25, m.AverageMovesLeftOnWins, 1e-12, "(0+1+3+5)/4");
            Assert.AreEqual(2, m.FlowGames, "yalnız kalan hamle 1 ve 3");
            Assert.AreEqual(0.2, m.FlowRate, 1e-12);
            Assert.AreEqual(3, m.NearMissLosses, "kalan 1, 2, 3 (k = 3)");
            Assert.AreEqual(0.3, m.NearMissRate, 1e-12);
            Assert.AreEqual(0.5, m.NearMissShareOfLosses, 1e-12);
            Assert.AreEqual(0.3, m.RescueOfferRate, 1e-12);
            Assert.AreEqual(2, m.ProbeWins, "kıl payı kayıplardan yalnız minExtra 1 ve 3 (<= 3)");
            Assert.AreEqual(2.0 / 3.0, m.PostRescueWinRate, 1e-12);
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1, 1 }, m.LossHistogram);
            double low;
            double high;
            WilsonInterval.Compute(4, 10, out low, out high);
            Assert.AreEqual(low, m.WinRateLow, 1e-12);
            Assert.AreEqual(high, m.WinRateHigh, 1e-12);
        }

        [Test]
        public void LossHistogramBucketBoundariesAreInclusiveAtFiveAndTen()
        {
            int[] remaining = { 4, 5, 6, 10, 11 };
            List<GameRecord> cell = new List<GameRecord>();
            for (int i = 0; i < remaining.Length; i++) cell.Add(Record("a", "greedy", 0, i, false, 0, remaining[i], -1));
            LevelMetrics m = MetricsAggregator.Compute(cell);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 2, 2, 1 }, m.LossHistogram, "4,5 → '4-5'; 6,10 → '6-10'; 11 → '11+'");
        }

        [Test]
        public void NearMissBoundaryIsInclusiveAtK()
        {
            LevelMetrics m = MetricsAggregator.Compute(new List<GameRecord>
            {
                Record("a", "greedy", 0, 0, false, 0, 3, -1),
                Record("a", "greedy", 0, 1, false, 0, 4, -1)
            });
            Assert.AreEqual(1, m.NearMissLosses, "k = 3: kalan 3 kıl payı, 4 değil");
        }

        [Test]
        public void RatesWithoutDenominatorAreNaN()
        {
            LevelMetrics noWinNoLoss = MetricsAggregator.Compute(new List<GameRecord> { Record("a", "greedy", 0, 0, true, 2, 0, 0) });
            Assert.IsTrue(double.IsNaN(noWinNoLoss.NearMissShareOfLosses));
            Assert.IsTrue(double.IsNaN(noWinNoLoss.PostRescueWinRate));
            LevelMetrics allLost = MetricsAggregator.Compute(new List<GameRecord> { Record("a", "greedy", 0, 0, false, 0, 9, -1) });
            Assert.IsTrue(double.IsNaN(allLost.AverageMovesLeftOnWins));
        }

        [Test]
        public void AggregateGroupsByLevelBotPreviewInFirstSeenOrder()
        {
            List<GameRecord> records = new List<GameRecord>
            {
                Record("b", "random", 0, 0, true, 1, 0, 0),
                Record("a", "greedy", 2, 0, true, 1, 0, 0),
                Record("b", "random", 0, 1, false, 0, 5, -1),
                Record("a", "greedy", 0, 0, false, 0, 5, -1)
            };
            IReadOnlyList<LevelMetrics> metrics = MetricsAggregator.Aggregate(records);
            Assert.AreEqual(3, metrics.Count);
            Assert.AreEqual("b", metrics[0].Level);
            Assert.AreEqual(2, metrics[0].Games);
            Assert.AreEqual("a", metrics[1].Level);
            Assert.AreEqual(2, metrics[1].Preview);
            Assert.AreEqual(0, metrics[2].Preview);
        }

        [Test]
        public void ComputeRejectsMixedCells()
        {
            Assert.Throws<ArgumentException>(() => MetricsAggregator.Compute(new List<GameRecord>
            {
                Record("a", "greedy", 0, 0, true, 1, 0, 0),
                Record("a", "random", 0, 1, true, 1, 0, 0)
            }));
        }

        [Test]
        public void SkillSensitivityIsGreedyMinusRandom()
        {
            List<GameRecord> records = HandBuiltCell();
            for (int i = 0; i < 10; i++) records.Add(Record("a", "random", 2, i, i == 0, i == 0 ? 2 : 0, i == 0 ? 0 : 6, i == 0 ? 0 : -1));
            IReadOnlyList<SkillSensitivityRow> rows = MetricsAggregator.SkillSensitivity(MetricsAggregator.Aggregate(records));
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual(0.4, rows[0].GreedyWinRate, 1e-12);
            Assert.AreEqual(0.1, rows[0].RandomWinRate, 1e-12);
            Assert.AreEqual(0.3, rows[0].Difference, 1e-12);
        }

        [Test]
        public void SkillSensitivityIsEmptyWithoutBothBots()
        {
            IReadOnlyList<SkillSensitivityRow> rows = MetricsAggregator.SkillSensitivity(MetricsAggregator.Aggregate(HandBuiltCell()));
            Assert.AreEqual(0, rows.Count);
        }

        private static void AddGreedyLevel(List<GameRecord> records, string level, int preview, int wins)
        {
            for (int i = 0; i < 10; i++) records.Add(Record(level, "greedy", preview, i, i < wins, i < wins ? 1 : 0, i < wins ? 0 : 8, -1));
        }

        [Test]
        public void RhythmListsConsecutivePairsBelowFortyPercentAndNotExactlyForty()
        {
            List<GameRecord> records = new List<GameRecord>();
            AddGreedyLevel(records, "L1", 2, 3);
            AddGreedyLevel(records, "L2", 2, 3);
            AddGreedyLevel(records, "L3", 2, 4);
            AddGreedyLevel(records, "L4", 2, 3);
            IReadOnlyList<RhythmPair> pairs = MetricsAggregator.RhythmPairs(MetricsAggregator.Aggregate(records));
            Assert.AreEqual(1, pairs.Count, "L1-L2 listelenir; 0,4 tam eşik 'zor' değildir, L3 ayırır");
            Assert.AreEqual("L1", pairs[0].FirstLevel);
            Assert.AreEqual("L2", pairs[0].SecondLevel);
            Assert.AreEqual(2, pairs[0].Preview);
        }

        [Test]
        public void RhythmIsPerPreviewAndIgnoresRandom()
        {
            List<GameRecord> records = new List<GameRecord>();
            AddGreedyLevel(records, "L1", 0, 1);
            AddGreedyLevel(records, "L2", 0, 9);
            AddGreedyLevel(records, "L1", 2, 1);
            AddGreedyLevel(records, "L2", 2, 1);
            for (int i = 0; i < 10; i++)
            {
                records.Add(Record("L1", "random", 2, i, false, 0, 9, -1));
                records.Add(Record("L2", "random", 2, i, false, 0, 9, -1));
            }

            IReadOnlyList<RhythmPair> pairs = MetricsAggregator.RhythmPairs(MetricsAggregator.Aggregate(records));
            Assert.AreEqual(1, pairs.Count);
            Assert.AreEqual(2, pairs[0].Preview);
        }
    }

    [TestFixture]
    public sealed class RecordHelpersTests
    {
        [TestCase(new[] { 3, 2, 0, 0 }, 2)]
        [TestCase(new[] { 0, 0, 0 }, 0)]
        [TestCase(new[] { 5, 4, 3 }, -1)]
        [TestCase(new[] { 3, 0 }, 1, TestName = "SonIndekste")]
        [TestCase(new[] { 7 }, -1)]
        [TestCase(new[] { 3, 2, 1, 0 }, 3, TestName = "BirdenKucukEsitDegil")]
        [TestCase(new[] { 1, 0 }, 1, TestName = "BirKalanBirimKazanmaDegil")]
        [TestCase(new[] { 2, 2, 2 }, -1, TestName = "HepsiPozitif")]
        [TestCase(new[] { 0 }, 0)]
        public void MinExtraMovesToWinIsFirstZeroIndexOrMinusOne(int[] remaining, int expected)
        {
            Assert.AreEqual(expected, GameRecord.FindMinExtraMovesToWin(remaining));
        }

        [Test]
        public void RecordRejectsMismatchedExtraArrays()
        {
            Assert.Throws<ArgumentException>(() => new GameRecord("a", "random", 0, 0, true, 1, 1, 0, 5, 0,
                new[] { 0, 0 }, 1, 0, new[] { 0 }, new[] { 0, 0 }));
        }

        [Test]
        public void RecordCopiesItsArrays()
        {
            int[] remaining = { 3, 0 };
            GameRecord record = new GameRecord("a", "random", 0, 0, false, 1, 0, 3, 5, 1, remaining, 1, 0, new[] { 0, 1 }, new[] { 0, 0 });
            remaining[0] = 99;
            Assert.AreEqual(3, record.RemainingByExtra[0]);
            Assert.AreEqual(1, record.MaxExtraMoves);
        }

        [Test]
        public void CascadeDepthIsOnePlusHighestMatchOrBoosterStep()
        {
            GridPos p = new GridPos(0, 0);
            MatchGroup group = new MatchGroup(new[] { new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2) }, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, p);
            List<BoardEvent> events = new List<BoardEvent>
            {
                new SwapEvent(p, new GridPos(0, 1)),
                new MatchEvent(0, group),
                new BoosterActivatedEvent(1, p, new Piece(6, 1)),
                new MatchEvent(2, group),
                new PieceDestroyedEvent(7, p, new Piece(0, 1)),
                new BoosterActivatedEvent(0, p, new Piece(6, 1))
            };
            Assert.AreEqual(3, CascadeStats.Depth(events), "en yüksek eşleşme/booster adımı 2 → derinlik 3; yok olma olayı sayılmaz");
            Assert.AreEqual(2, CascadeStats.BoostersActivated(events));
        }

        [Test]
        public void CascadeStatsOfAnEmptyOrSwapOnlyListAreZero()
        {
            Assert.AreEqual(0, CascadeStats.Depth(new List<BoardEvent>()));
            Assert.AreEqual(0, CascadeStats.BoostersActivated(new List<BoardEvent>()));
            GridPos p = new GridPos(0, 0);
            Assert.AreEqual(0, CascadeStats.Depth(new List<BoardEvent> { new SwapEvent(p, new GridPos(0, 1)) }));
        }

        [Test]
        public void SingleMatchMoveHasDepthOne()
        {
            GridPos p = new GridPos(0, 0);
            MatchGroup group = new MatchGroup(new[] { new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2) }, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, p);
            Assert.AreEqual(1, CascadeStats.Depth(new List<BoardEvent> { new MatchEvent(0, group) }));
        }
    }
}
