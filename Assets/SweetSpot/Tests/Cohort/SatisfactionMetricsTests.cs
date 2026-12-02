using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SweetSpot.Cohort.Tests
{
    public sealed class SatisfactionMetricsTests
    {
        [Test]
        public void FrustrationEvent_IsTheStreakReachingThreshold_Once()
        {
            Assert.IsFalse(SatisfactionMetrics.IsFrustrationEvent(2));
            Assert.IsTrue(SatisfactionMetrics.IsFrustrationEvent(3));
            Assert.IsFalse(SatisfactionMetrics.IsFrustrationEvent(4), "uzun seri tek olay sayılır");
        }

        [Test]
        public void FrustrationPer100_IsEventsPerHundredAttempts()
        {
            CohortResult r = new CohortResult(10, 7);
            r.Attempts = 400;
            r.FrustrationEvents = 6;
            Assert.AreEqual(1.5, SatisfactionMetrics.FrustrationPer100(r), 1e-12);
            Assert.IsTrue(double.IsNaN(SatisfactionMetrics.FrustrationPer100(new CohortResult(10, 7))));
        }

        [Test]
        public void RescueMomentRatio_IsWinsOverGranted()
        {
            CohortResult r = new CohortResult(10, 7);
            r.RescuesGranted = 8;
            r.RescueWins = 6;
            Assert.AreEqual(0.75, SatisfactionMetrics.RescueMomentRatio(r), 1e-12);
            Assert.IsTrue(double.IsNaN(SatisfactionMetrics.RescueMomentRatio(new CohortResult(10, 7))), "telafi verilmediyse tanımsız");
        }

        [Test]
        public void FlowRecord_IsWonWithOneToThreeMovesLeft()
        {
            Assert.IsTrue(SatisfactionMetrics.IsFlowRecord(TestRecords.Won("01", "Greedy", 1, 5, 1)));
            Assert.IsTrue(SatisfactionMetrics.IsFlowRecord(TestRecords.Won("01", "Greedy", 1, 5, 3)));
            Assert.IsFalse(SatisfactionMetrics.IsFlowRecord(TestRecords.Won("01", "Greedy", 1, 5, 0)));
            Assert.IsFalse(SatisfactionMetrics.IsFlowRecord(TestRecords.Won("01", "Greedy", 1, 5, 4)));
            Assert.IsFalse(SatisfactionMetrics.IsFlowRecord(TestRecords.Lost("01", "Greedy", 1, TestRecords.Pad(5, 2))));
        }

        [Test]
        public void CelebrationMoments_CombineCascadeBoostersAndWin()
        {
            SimRecord rec = TestRecords.Won("01", "Greedy", 1, 5, 2, 10, 20, 2, 3, 2);
            Assert.AreEqual(4, SatisfactionMetrics.CelebrationMoments(rec, 0, true), "kaskad 3 (1) + 2 booster + kazanma");
            SimRecord shallow = TestRecords.Won("01", "Greedy", 1, 5, 2, 10, 20, 2, 2, 0);
            Assert.AreEqual(1, SatisfactionMetrics.CelebrationMoments(shallow, 0, true), "kaskad 2 < 3: yalnız kazanma");
            Assert.AreEqual(0, SatisfactionMetrics.CelebrationMoments(shallow, 0, false), "kayıpta ve sıradan oyunda kutlama yok");
        }

        [Test]
        public void CelebrationMoments_ExtraOutOfRange_Throws()
        {
            SimRecord rec = TestRecords.Won("01", "Greedy", 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => SatisfactionMetrics.CelebrationMoments(rec, 11, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => SatisfactionMetrics.CelebrationMoments(rec, -1, true));
        }

        private static List<SimRecord> LevelRecords(string level, int wins, int total)
        {
            List<SimRecord> list = new List<SimRecord>();
            for (int i = 0; i < total; i++)
            {
                list.Add(i < wins ? TestRecords.Won(level, "Greedy", i) : TestRecords.Lost(level, "Greedy", i, TestRecords.Pad(5, 4)));
            }

            return list;
        }

        [Test]
        public void Rhythm_PenalizesConsecutivePairsBothBelowThreshold()
        {
            List<SimRecord> all = new List<SimRecord>();
            all.AddRange(LevelRecords("L1", 2, 10));
            all.AddRange(LevelRecords("L2", 3, 10));
            all.AddRange(LevelRecords("L3", 5, 10));
            all.AddRange(LevelRecords("L4", 1, 10));
            RhythmReport report = SatisfactionMetrics.Rhythm(RecordTable.FromRecords(all), 2);
            Assert.AreEqual(3, report.PairCount);
            Assert.AreEqual(1, report.Penalty);
            Assert.AreEqual("L1 -> L2", report.PenaltyPairs[0]);
            Assert.AreEqual(0, report.UnverifiedLevels.Count);
        }

        [Test]
        public void Rhythm_ThresholdIsStrict_ExactlyZeroPointFourIsNotPenalized()
        {
            List<SimRecord> all = new List<SimRecord>();
            all.AddRange(LevelRecords("L1", 4, 10));
            all.AddRange(LevelRecords("L2", 3, 10));
            Assert.AreEqual(0, SatisfactionMetrics.Rhythm(RecordTable.FromRecords(all), 2).Penalty);
        }

        [Test]
        public void Rhythm_LevelWithoutGreedyRecords_IsListedAsUnverified()
        {
            List<SimRecord> all = new List<SimRecord>();
            all.AddRange(LevelRecords("L1", 1, 10));
            all.Add(TestRecords.Won("L2", "Random", 1));
            all.AddRange(LevelRecords("L3", 1, 10));
            RhythmReport report = SatisfactionMetrics.Rhythm(RecordTable.FromRecords(all), 2);
            Assert.AreEqual(0, report.PairCount, "L2 doğrulanamadı: komşu çiftler sayılmaz");
            Assert.AreEqual(0, report.Penalty);
            CollectionAssert.AreEqual(new[] { "L2" }, report.UnverifiedLevels);
        }

        [Test]
        public void Rhythm_HandFixture_UsesGreedyRatesOfPreviewTwo()
        {
            RecordTable t = RecordTable.Parse(System.IO.File.ReadAllText(
                System.IO.Path.Combine(UnityEngine.Application.dataPath, "SweetSpot", "Tests", "Cohort", "Fixtures", "hand-fixture.csv")));
            RhythmReport report = SatisfactionMetrics.Rhythm(t, 2);
            // 03: Greedy 1/3 kazanma (< 0,4); 04: Greedy 0/2 (< 0,4): tek çift, ceza 1.
            Assert.AreEqual(1, report.PairCount);
            Assert.AreEqual(1, report.Penalty);
        }
    }
}
