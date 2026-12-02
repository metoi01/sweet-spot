using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    public sealed class SensitivitySweepTests
    {
        private static readonly CohortScale Small = new CohortScale(60, 10, 3, 3, 99UL, 2);

        private static RecordTable Table()
        {
            return RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
        }

        private static IRescuePolicy[] ThreePolicies()
        {
            return new IRescuePolicy[] { new NoRescuePolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy() };
        }

        // ---------------------------------------------------------------- Çatışma işaretleme

        [Test]
        public void Conflict_EconomicAhead_SatisfactionBehind_IsMarked()
        {
            // P: D7 ve gelir önde; hayal kırıklığı sıklığı None'dan yüksek (tatmin geride).
            RunSet runs = FakeRuns.Pair("P", 500, 580, 3000, 3400, 40, 60);
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 1, 0);
            Assert.AreEqual(Verdict.Ahead, v.Economic);
            Assert.AreEqual(Verdict.Behind, v.Satisfaction);
            Assert.IsTrue(v.IsConflict, "gelir/tutma sıralaması ile tatmin sıralaması çelişiyor: Çatışma");
        }

        [Test]
        public void Conflict_EconomicBehind_SatisfactionAhead_IsMarked()
        {
            RunSet runs = FakeRuns.Pair("P", 500, 430, 3000, 2600, 40, 20);
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 1, 0);
            Assert.AreEqual(Verdict.Behind, v.Economic);
            Assert.AreEqual(Verdict.Ahead, v.Satisfaction);
            Assert.IsTrue(v.IsConflict);
        }

        [Test]
        public void NoConflict_WhenBothAgree()
        {
            RunSet runs = FakeRuns.Pair("P", 500, 580, 3000, 3400, 40, 20);
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 1, 0);
            Assert.AreEqual(Verdict.Ahead, v.Economic);
            Assert.AreEqual(Verdict.Ahead, v.Satisfaction);
            Assert.IsFalse(v.IsConflict);
        }

        [Test]
        public void NoConflict_WhenDifferenceIsWithinNoise()
        {
            RunSet runs = FakeRuns.NoisyPair("P");
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 1, 0);
            Assert.AreEqual(Verdict.Unclear, v.Economic, "güven aralığı sıfırı kapsıyor: yön yok");
            Assert.AreEqual(Verdict.Unclear, v.Satisfaction);
            Assert.IsFalse(v.IsConflict);
        }

        [Test]
        public void Economic_MixedWhenD7AndArpdauDisagree_AndIsNotAConflict()
        {
            RunSet runs = FakeRuns.Pair("P", 500, 580, 3000, 2600, 40, 60);
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 1, 0);
            Assert.AreEqual(Verdict.Mixed, v.Economic);
            Assert.IsFalse(v.IsConflict);
        }

        [Test]
        public void Baseline_IsNeverMarked()
        {
            RunSet runs = FakeRuns.Pair("P", 500, 580, 3000, 3400, 40, 60);
            PolicyVerdict v = ConflictMarker.Evaluate(runs, 0, 0);
            Assert.IsTrue(v.IsBaseline);
            Assert.IsFalse(v.IsConflict);
        }

        [Test]
        public void ConflictRule_TruthTable()
        {
            Assert.IsTrue(ConflictMarker.IsConflict(Verdict.Ahead, Verdict.Behind));
            Assert.IsTrue(ConflictMarker.IsConflict(Verdict.Behind, Verdict.Ahead));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.Ahead, Verdict.Ahead));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.Behind, Verdict.Behind));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.Mixed, Verdict.Behind));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.Unclear, Verdict.Ahead));
        }

        // ---------------------------------------------------------------- Tarama

        [Test]
        public void RunPoint_NoneResultsDoNotDependOnOtherPoliciesInTheList()
        {
            CohortModel model = new CohortModel(Table(), 2);
            CohortParams p = CohortParams.Default();
            RunSet only = SensitivitySweep.RunPoint(model, p, CohortParams.MidProfile, new IRescuePolicy[] { new NoRescuePolicy() }, Small);
            RunSet withOthers = SensitivitySweep.RunPoint(model, p, CohortParams.MidProfile, ThreePolicies(), Small);
            for (int r = 0; r < Small.Repeats; r++)
            {
                Assert.AreEqual(only.Results[0][r].Revenue, withOthers.Results[0][r].Revenue);
                CollectionAssert.AreEqual(only.Results[0][r].ActiveAtDayStart, withOthers.Results[0][r].ActiveAtDayStart);
            }
        }

        [Test]
        public void RunPoint_RepeatsUseDistinctSeeds_PoliciesShareThem()
        {
            CohortModel model = new CohortModel(Table(), 2);
            RunSet runs = SensitivitySweep.RunPoint(model, CohortParams.Default(), CohortParams.MidProfile, ThreePolicies(), Small);
            Assert.AreEqual(3, runs.PolicyCount);
            Assert.AreEqual(Small.Repeats, runs.Repeats);
            bool anyDifferent = false;
            for (int r = 1; r < Small.Repeats; r++)
            {
                if (runs.Results[0][r].Attempts != runs.Results[0][0].Attempts) anyDifferent = true;
            }

            Assert.IsTrue(anyDifferent, "tekrarlar farklı tohum kullanmalı");
        }

        [Test]
        public void RunMvp_HasExpectedStructure_AndRunCount()
        {
            CohortStudy s = SensitivitySweep.RunMvp(Table(), Small, ThreePolicies());
            Assert.AreEqual(3, s.Axes.Length);
            Assert.AreEqual(CohortParam.BNear, s.Axes[0].Axis);
            Assert.AreEqual(CohortParam.G, s.Axes[1].Axis);
            Assert.AreEqual(CohortParam.QZero, s.Axes[2].Axis);
            for (int a = 0; a < 3; a++)
            {
                Assert.AreEqual(3, s.Axes[a].Values.Length);
                Assert.AreEqual(CohortParams.Range(s.Axes[a].Axis).Low, s.Axes[a].Values[0], 1e-12);
                Assert.AreEqual(CohortParams.Range(s.Axes[a].Axis).High, s.Axes[a].Values[2], 1e-12);
            }

            Assert.AreEqual(3, s.HeatMap.Cells.GetLength(0));
            Assert.AreEqual(3, s.HeatMap.Cells.GetLength(1));
            Assert.AreEqual(3, s.Matrix.Cells.Length);
            Assert.AreEqual("telafiye kötümser", s.Matrix.Cells[0].Scenario.Name);
            Assert.AreEqual("orta", s.Matrix.Cells[1].Scenario.Name);
            Assert.AreEqual("telafiye iyimser", s.Matrix.Cells[2].Scenario.Name);
            // 3 eksen x 3 nokta x 3 politika x 3 tekrar + 9 hücre x 3 x 3 + 3 senaryo x 3 x 3
            Assert.AreEqual(81 + 81 + 27, s.TotalRuns);
            Assert.Greater(s.TotalAttempts, 0);
            Assert.AreEqual(3, s.LevelCount);
        }

        [Test]
        public void RunMvp_SamePointIsReproducedAcrossStructures()
        {
            // Matrisin 'orta' senaryosu (b_near = 0,10, g = 0,25) ile eksen taramasındaki aynı değer aynı koşuyu vermeli.
            CohortStudy s = SensitivitySweep.RunMvp(Table(), new CohortScale(60, 10, 3, 5, 99UL, 2), ThreePolicies());
            RunSet matrixMid = s.Matrix.Cells[1].Runs;
            RunSet axisMid = s.Axes[0].Points[2];
            Assert.AreEqual(0.10, s.Axes[0].Values[2], 1e-12, "5 noktalı ızgarada b_near ortası 0,10");
            for (int r = 0; r < 3; r++)
            {
                for (int p = 0; p < 3; p++)
                {
                    Assert.AreEqual(matrixMid.Results[p][r].Revenue, axisMid.Results[p][r].Revenue);
                    Assert.AreEqual(matrixMid.Results[p][r].Attempts, axisMid.Results[p][r].Attempts);
                }
            }
        }

        [Test]
        public void RunMvp_IsDeterministic_ReportsIdentical()
        {
            string a = CohortReportWriter.Markdown(SensitivitySweep.RunMvp(Table(), Small, ThreePolicies()));
            string b = CohortReportWriter.Markdown(SensitivitySweep.RunMvp(Table(), Small, ThreePolicies()));
            Assert.AreEqual(a, b);
        }

        [Test]
        public void RunMvp_WithoutNoneBaseline_ThrowsNamedError()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() =>
                SensitivitySweep.RunMvp(Table(), Small, new IRescuePolicy[] { new FrustrationGatedPolicy() }));
            StringAssert.Contains("None", ex.Message);
        }

        [Test]
        public void RunSet_RejectsRaggedInput()
        {
            CohortResult one = FakeRuns.Result(500, 3000, 40);
            Assert.Throws<ArgumentException>(() => new RunSet(new[] { "None", "P" }, new[] { new[] { one, one }, new[] { one } }));
            Assert.Throws<ArgumentException>(() => new RunSet(new[] { "None" }, new[] { new CohortResult[0] }));
            Assert.Throws<ArgumentException>(() => new RunSet(new string[0], new CohortResult[0][]));
        }

        [Test]
        public void ParamRange_PointsAreEvenlySpacedAndIncludeEnds()
        {
            double[] pts = CohortParams.Range(CohortParam.BNear).Points(5);
            Assert.AreEqual(5, pts.Length);
            Assert.AreEqual(0.0, pts[0], 1e-12);
            Assert.AreEqual(0.05, pts[1], 1e-12);
            Assert.AreEqual(0.10, pts[2], 1e-12);
            Assert.AreEqual(0.20, pts[4], 1e-12);
            Assert.Throws<ArgumentOutOfRangeException>(() => CohortParams.Range(CohortParam.BNear).Points(1));
        }

        [Test]
        public void CohortParams_DefaultIsRangeMidpoints_AndWithValidates()
        {
            CohortParams d = CohortParams.Default();
            for (int i = 0; i < CohortParams.Ranges.Length; i++)
                Assert.AreEqual(CohortParams.Ranges[i].Mid, d.Get(CohortParams.Ranges[i].Param), 1e-12, CohortParams.Ranges[i].Symbol);
            Assert.AreEqual(0.08, d.QZero, 1e-12);
            Assert.AreEqual(9.0, d.A, 1e-12);
            Assert.Throws<ArgumentOutOfRangeException>(() => d.With(CohortParam.PAd, 1.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => d.With(CohortParam.G, -0.1));
            Assert.Throws<ArgumentOutOfRangeException>(() => d.With(CohortParam.QZero, double.NaN));
            Assert.AreEqual(0.0, d.With(CohortParam.QZero, 0.0).QZero, 0.0, "tarama aralığı dışı (uç durum) serbest");
            Assert.AreEqual(0.08, d.QZero, 1e-12, "With özgün nesneyi değiştirmez");
        }

        [Test]
        public void Scenarios_PessimisticHasHighBNearLowG_OptimisticTheReverse()
        {
            ScenarioDef pess = CohortParams.PessimisticScenario;
            ScenarioDef mid = CohortParams.MidScenario;
            ScenarioDef opt = CohortParams.OptimisticScenario;
            Assert.Greater(pess.BNear, mid.BNear);
            Assert.Greater(mid.BNear, opt.BNear);
            Assert.Less(pess.G, mid.G);
            Assert.Less(mid.G, opt.G);
            Assert.AreEqual(CohortParams.Range(CohortParam.BNear).Mid, mid.BNear, 1e-12);
            CohortParams p = CohortParams.Default().WithScenario(pess);
            Assert.AreEqual(pess.BNear, p.BNear, 0.0);
            Assert.AreEqual(pess.G, p.G, 0.0);
        }
    }
}
