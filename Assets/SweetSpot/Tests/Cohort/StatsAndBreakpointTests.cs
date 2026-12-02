using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SweetSpot.Cohort.Tests
{
    public sealed class StatsAndBreakpointTests
    {
        private static Interval[] Intervals(double halfWidth, params double[] means)
        {
            Interval[] result = new Interval[means.Length];
            for (int i = 0; i < means.Length; i++) result[i] = new Interval(means[i], halfWidth, 5);
            return result;
        }

        // ---------------------------------------------------------------- Stats

        [Test]
        public void TCritical_KnownValues()
        {
            Assert.AreEqual(12.706, Stats.TCritical(1), 1e-9);
            Assert.AreEqual(2.776, Stats.TCritical(4), 1e-9);
            Assert.AreEqual(2.042, Stats.TCritical(30), 1e-9);
            Assert.AreEqual(1.96, Stats.TCritical(31), 1e-9);
            Assert.Throws<ArgumentOutOfRangeException>(() => Stats.TCritical(0));
        }

        [Test]
        public void Of_KnownSample_HasMeanAndStudentHalfWidth()
        {
            Interval v = Stats.Of(FakeRuns.Doubles(1, 2, 3, 4, 5));
            Assert.AreEqual(3.0, v.Mean, 1e-12);
            // sd = sqrt(2,5) = 1,5811; yarı genişlik = 2,776 * 1,5811 / sqrt(5) = 1,9629
            Assert.AreEqual(1.96292, v.HalfWidth, 1e-4);
            Assert.AreEqual(5, v.N);
            Assert.IsFalse(v.ContainsZero);
            Assert.AreEqual(1, v.SignificantSign);
        }

        [Test]
        public void Of_SingleSample_IsInfinitelyWide_AndCountsAsUncertain()
        {
            Interval v = Stats.Of(FakeRuns.Doubles(4.0));
            Assert.IsTrue(double.IsPositiveInfinity(v.HalfWidth));
            Assert.IsTrue(v.ContainsZero);
            Assert.AreEqual(0, v.SignificantSign);
        }

        [Test]
        public void Of_SkipsNaN_AndAllNaNIsUndefined()
        {
            Interval v = Stats.Of(FakeRuns.Doubles(1, double.NaN, 3));
            Assert.AreEqual(2, v.N);
            Assert.AreEqual(2.0, v.Mean, 1e-12);
            Interval none = Stats.Of(FakeRuns.Doubles(double.NaN, double.NaN));
            Assert.IsFalse(none.IsDefined);
            Assert.IsTrue(none.ContainsZero);
        }

        [Test]
        public void OfDifference_IsPairedAndSkipsNaNPairs()
        {
            Interval d = Stats.OfDifference(FakeRuns.Doubles(5, 7, double.NaN, 9), FakeRuns.Doubles(4, 5, 1, 7));
            Assert.AreEqual(3, d.N);
            Assert.AreEqual((1.0 + 2.0 + 2.0) / 3.0, d.Mean, 1e-12);
            Assert.Throws<ArgumentException>(() => Stats.OfDifference(FakeRuns.Doubles(1, 2), FakeRuns.Doubles(1)));
        }

        [Test]
        public void ConstantDifference_HasZeroWidth_AndIsSignificant()
        {
            Interval d = Stats.OfDifference(FakeRuns.Doubles(2, 3, 4), FakeRuns.Doubles(1, 2, 3));
            Assert.AreEqual(1.0, d.Mean, 1e-12);
            Assert.AreEqual(0.0, d.HalfWidth, 1e-12);
            Assert.AreEqual(1, d.SignificantSign);
        }

        // ---------------------------------------------------------------- BreakpointFinder

        [Test]
        public void Breakpoint_KnownLinearExample_IsExact()
        {
            // Fark = x - 2,5 (x = 0..6): işaret 2 ile 3 arasında değişir, doğrusal ara değer tam 2,5.
            double[] xs = { 0, 1, 2, 3, 4, 5, 6 };
            Interval[] d = Intervals(0.1, -2.5, -1.5, -0.5, 0.5, 1.5, 2.5, 3.5);
            BreakpointAnalysis a = BreakpointFinder.Analyze(xs, d);
            Assert.AreEqual(1, a.Breakpoints.Count);
            Assert.AreEqual(2.5, a.Breakpoints[0].X, 1e-12);
            Assert.AreEqual(-1, a.Breakpoints[0].SignBelow, "altında B önde");
            Assert.AreEqual(1, a.Breakpoints[0].SignAbove, "üstünde A önde");
            Assert.AreEqual(0, a.Uncertain.Count, "±0,1 aralıkları sıfırı kapsamıyor");
            Assert.IsFalse(a.AllUncertain);
            Assert.AreEqual(-1, a.LeaderAtLow);
            Assert.AreEqual(1, a.LeaderAtHigh);
        }

        [Test]
        public void Breakpoint_UsesLinearInterpolation_OnUnevenGrid()
        {
            // x = 0, 1, 3; fark -1, 3, 5: kesişim 0 + 1·(-1)/(-1-3) = 0,25.
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 3 }, Intervals(0.0, -1, 3, 5));
            Assert.AreEqual(1, a.Breakpoints.Count);
            Assert.AreEqual(0.25, a.Breakpoints[0].X, 1e-12);
        }

        [Test]
        public void Breakpoint_AtExactZeroPoint_IsThatPoint()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2 }, Intervals(0.0, -1, 0, 1));
            Assert.AreEqual(1, a.Breakpoints.Count);
            Assert.AreEqual(1.0, a.Breakpoints[0].X, 1e-12);
        }

        [Test]
        public void Breakpoint_FlatZeroStretch_ReportsMiddleOfStretch()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2, 3 }, Intervals(0.0, -1, 0, 0, 1));
            Assert.AreEqual(1, a.Breakpoints.Count);
            Assert.AreEqual(1.5, a.Breakpoints[0].X, 1e-12);
        }

        [Test]
        public void Breakpoint_TouchingZeroWithoutCrossing_IsNotABreakpoint()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2 }, Intervals(0.0, 1, 0, 1));
            Assert.AreEqual(0, a.Breakpoints.Count);
        }

        [Test]
        public void Breakpoint_MultipleCrossings_AreAllFound()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2, 3 }, Intervals(0.0, 1, -1, -1, 3));
            Assert.AreEqual(2, a.Breakpoints.Count);
            Assert.AreEqual(0.5, a.Breakpoints[0].X, 1e-12);
            Assert.AreEqual(2.25, a.Breakpoints[1].X, 1e-12);
        }

        [Test]
        public void Breakpoint_NoSignChange_ReportsLeaderOnBothEnds()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2 }, Intervals(0.0, 1, 2, 3));
            Assert.AreEqual(0, a.Breakpoints.Count);
            Assert.AreEqual(1, a.LeaderAtLow);
            Assert.AreEqual(1, a.LeaderAtHigh);
        }

        [Test]
        public void UncertainRegion_IsRunOfPointsWhoseIntervalContainsZero()
        {
            // Fark -2, -0,5, 0,5, 2 ve yarı genişlik 0,6: ortadaki iki nokta (x = 1, 2) belirsiz.
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2, 3 }, Intervals(0.6, -2, -0.5, 0.5, 2));
            Assert.AreEqual(1, a.Uncertain.Count);
            Assert.AreEqual(1.0, a.Uncertain[0].From, 1e-12);
            Assert.AreEqual(2.0, a.Uncertain[0].To, 1e-12);
            Assert.AreEqual(1, a.Breakpoints.Count, "işaret yine de değişiyor; belirsiz bölge ayrıca bildirilir");
            Assert.AreEqual(1.5, a.Breakpoints[0].X, 1e-12);
        }

        [Test]
        public void UncertainRegion_CanSplitIntoSeveralRanges()
        {
            Interval[] d =
            {
                new Interval(5, 1, 5), new Interval(0.1, 1, 5), new Interval(5, 1, 5), new Interval(-0.2, 1, 5), new Interval(5, 1, 5)
            };
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2, 3, 4 }, d);
            Assert.AreEqual(2, a.Uncertain.Count);
            Assert.AreEqual(1.0, a.Uncertain[0].From, 1e-12);
            Assert.AreEqual(3.0, a.Uncertain[1].To, 1e-12);
        }

        [Test]
        public void AllZeroDifference_IsAllUncertain_NoLeader()
        {
            BreakpointAnalysis a = BreakpointFinder.Analyze(new double[] { 0, 1, 2 }, Intervals(0.0, 0, 0, 0));
            Assert.IsTrue(a.AllUncertain);
            Assert.AreEqual(0, a.Breakpoints.Count);
            Assert.AreEqual(0, a.LeaderAtLow);
            Assert.AreEqual(0, a.LeaderAtHigh);
        }

        [Test]
        public void Analyze_RejectsBadInput()
        {
            Assert.Throws<ArgumentException>(() => BreakpointFinder.Analyze(new double[] { 0, 1 }, Intervals(0, 1)));
            Assert.Throws<ArgumentException>(() => BreakpointFinder.Analyze(new double[] { 0 }, Intervals(0, 1)));
            Assert.Throws<ArgumentException>(() => BreakpointFinder.Analyze(new double[] { 1, 0 }, Intervals(0, 1, 2)));
        }

        [Test]
        public void AxisSweep_ThroughRunSets_FindsKnownLinearBreakpoint()
        {
            // None sabit D7 = 0,55; P'nin D7'si 0,500 + 0,020·x: fark sıfırı x = 2,5'te geçer.
            double[] xs = { 0, 1, 2, 3, 4, 5, 6 };
            RunSet[] points = new RunSet[xs.Length];
            for (int i = 0; i < xs.Length; i++)
                points[i] = FakeRuns.Pair("P", 550, 500 + 20 * (long)xs[i], 3000, 3000, 40, 40);
            AxisSweep axis = new AxisSweep(CohortParam.BNear, xs, points);
            BreakpointAnalysis a = axis.Breakpoints(1, 0, CohortMetric.D7);
            Assert.AreEqual(1, a.Breakpoints.Count);
            Assert.AreEqual(2.5, a.Breakpoints[0].X, 1e-9);
            Assert.AreEqual(-1, a.Breakpoints[0].SignBelow, "altında None önde");
            Assert.AreEqual(1, a.Breakpoints[0].SignAbove, "üstünde P önde");
            BreakpointAnalysis revenue = axis.Breakpoints(1, 0, CohortMetric.Arpdau);
            Assert.AreEqual(0, revenue.Breakpoints.Count, "gelir farkı sabit sıfır: kırılma yok");
            Assert.IsTrue(revenue.AllUncertain);
        }
    }
}
