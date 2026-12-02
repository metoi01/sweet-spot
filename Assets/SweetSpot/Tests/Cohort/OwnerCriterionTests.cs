using System.Collections.Generic;
using NUnit.Framework;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// docs/owner-failure-criterion.md ölçütlerinin kodla değerlendirilmesi (<see cref="OwnerCriterion"/>) ve raporun §1.6 bölümü.
    /// Sentetik, elle kurulmuş sonuçlarla her ölçütün hem tetiklendiği hem tetiklenmediği durum sınanır. Politika sırası:
    /// None, RewardedAd, Adaptive. Tekrarlar arası ortak gürültü eşli farkı sabit tutar (fark 0 = belirsiz, fark ≠ 0 = anlamlı).
    /// </summary>
    public sealed class OwnerCriterionTests
    {
        private static readonly CohortScale Small = new CohortScale(60, 10, 3, 3, 99UL, 2);
        private static readonly string[] Names = { "None", "RewardedAd", "Adaptive" };

        /// <summary>Bir politikanın 7 günlük sonucu: D1 = d1/1000, D7 = d7/1000, ARPDAU = gelir / oyuncu-gün, hayal kırıklığı = olay/1000 deneme.</summary>
        private struct P
        {
            public long D1, D7, Frust;
            public double Revenue;

            public P(long d7, double revenue, long frust, long d1 = 1000)
            {
                D1 = d1;
                D7 = d7;
                Revenue = revenue;
                Frust = frust;
            }
        }

        private static readonly P Base = new P(500, 3000, 40);
        private static readonly P Good = new P(520, 3100, 30);

        private static CohortResult Result(P p, int jitter)
        {
            CohortResult r = new CohortResult(FakeRuns.Players, 7);
            for (int d = 0; d <= 7; d++) r.ActiveAtDayStart[d] = d == 0 ? FakeRuns.Players : d == 1 ? p.D1 : d < 7 ? 900 : p.D7 + jitter;
            r.Revenue = p.Revenue + jitter;
            r.Attempts = 1000;
            r.FrustrationEvents = p.Frust + jitter;
            return r;
        }

        private static RunSet Runs(P none, P ad, P adaptive)
        {
            P[] ps = { none, ad, adaptive };
            CohortResult[][] results = new CohortResult[ps.Length][];
            for (int i = 0; i < ps.Length; i++)
            {
                results[i] = new CohortResult[FakeRuns.Jitter.Length];
                for (int r = 0; r < FakeRuns.Jitter.Length; r++) results[i][r] = Result(ps[i], FakeRuns.Jitter[r]);
            }

            return new RunSet((string[])Names.Clone(), results);
        }

        /// <summary>Tek hücreli matris (Orta / orta), 2x2 ısı haritası, 3 noktalı b_near ekseni.</summary>
        private static CohortStudy Study(RunSet matrixRuns, RunSet[,] heat, RunSet[] axis, string[] names = null)
        {
            names = names ?? matrixRuns.PolicyNames;
            int baseline = SensitivitySweep.BaselineIndex(names);
            MatrixCell probe = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, new PolicyVerdict[0]);
            PolicyVerdict[] verdicts = new PolicyVerdict[names.Length];
            VerdictBasis[] bases = VerdictBasis.ForPairs(ComparisonMatrix.Scope(new[] { probe }), names.Length, baseline);
            for (int i = 0; i < names.Length; i++) verdicts[i] = ConflictMarker.Evaluate(matrixRuns, i, baseline, bases[i]);
            MatrixCell cell = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, verdicts);
            ComparisonMatrix matrix = new ComparisonMatrix(names, new[] { cell });
            HeatMap h = new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, heat);
            AxisSweep a = new AxisSweep(CohortParam.BNear, new[] { 0.0, 0.1, 0.2 }, axis);
            RhythmReport rhythm = new RhythmReport(new List<string>(), new List<string>(), 0);
            CohortStudy s = new CohortStudy(CohortParams.Default(), Small, CohortParams.MidProfile, names, new[] { a }, h, matrix, rhythm, 0, 0, 0, 0);
            s.OwnerCriterionPresent = true;
            return s;
        }

        private static CohortStudy Uniform(RunSet runs)
        {
            return Study(runs, new[,] { { runs, runs }, { runs, runs } }, new[] { runs, runs, runs });
        }

        /// <summary>Her yerde <paramref name="everywhere"/>; yalnız ısı haritasının (b_near 0,2; g 0,5) hücresi <paramref name="cell"/>.</summary>
        private static CohortStudy OneHeatCell(RunSet everywhere, RunSet cell)
        {
            return Study(everywhere, new[,] { { everywhere, everywhere }, { everywhere, cell } }, new[] { everywhere, everywhere, everywhere });
        }

        private static OwnerCriterionResult Eval(CohortStudy s)
        {
            OwnerCriterionResult r = OwnerCriterion.Evaluate(s);
            Assert.IsNotNull(r);
            return r;
        }

        // ---------------------------------------------------------------- genel sonuç

        [Test]
        public void Good_NoFailureTriggered_AndSatisfactionAhead_IsSuccess()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, Base, Good)));
            Assert.AreEqual(CriterionStatus.NotTriggered, r.A.Status);
            Assert.AreEqual(CriterionStatus.NotTriggered, r.B.Status);
            Assert.AreEqual(CriterionStatus.NotTriggered, r.C.Status);
            Assert.AreEqual(CriterionStatus.NotTriggered, r.D.Status);
            Assert.AreEqual(CriterionStatus.Triggered, r.Success.Status);
            Assert.AreEqual(OwnerCriterion.Succeeded, r.Overall);
        }

        [Test]
        public void Good_ButSatisfactionUnclear_IsInconclusive()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, Base, new P(520, 3100, 40))));
            Assert.AreEqual(CriterionStatus.NotTriggered, r.Success.Status);
            Assert.AreEqual(OwnerCriterion.Inconclusive, r.Overall);
        }

        [Test]
        public void IdenticalToNone_TriggersB_AndFails()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, Base, Base)));
            Assert.AreEqual(CriterionStatus.Triggered, r.B.Status);
            Assert.AreEqual(CriterionStatus.NotTriggered, r.A.Status);
            Assert.AreEqual(OwnerCriterion.Failed, r.Overall);
        }

        [Test]
        public void Priority_BAndA_IsFailed_NotPartiallyFailed()
        {
            OwnerCriterionResult r = Eval(OneHeatCell(Runs(Base, Base, Base), Runs(Base, Base, new P(480, 3000, 40))));
            Assert.AreEqual(CriterionStatus.Triggered, r.A.Status);
            Assert.AreEqual(CriterionStatus.Triggered, r.B.Status);
            Assert.AreEqual(OwnerCriterion.Failed, r.Overall);
        }

        // ---------------------------------------------------------------- (a)

        [Test]
        public void A_MatrixArpdauBehind_Triggers()
        {
            RunSet good = Runs(Base, Base, Good);
            CohortStudy s = Study(Runs(Base, Base, new P(520, 2900, 30)), new[,] { { good, good }, { good, good } }, new[] { good, good, good });
            OwnerCriterionResult r = Eval(s);
            Assert.AreEqual(CriterionStatus.Triggered, r.A.Status);
            Assert.AreEqual(1, r.A.Evidence.Count, string.Join(" | ", r.A.Evidence));
            StringAssert.StartsWith("matris, Orta / orta, ARPDAU proxy: -", r.A.Evidence[0]);
            Assert.AreEqual(OwnerCriterion.PartiallyFailed, r.Overall);
        }

        [Test]
        public void A_SingleHeatCellD7Behind_Triggers_AndMatchesTheHeatMapCsvRow()
        {
            CohortStudy s = OneHeatCell(Runs(Base, Base, Good), Runs(Base, Base, new P(480, 3100, 30)));
            OwnerCriterionResult r = Eval(s);
            Assert.AreEqual(CriterionStatus.Triggered, r.A.Status);
            Assert.AreEqual(1, r.A.Evidence.Count, string.Join(" | ", r.A.Evidence));
            StringAssert.StartsWith("ısı haritası, b_near 0.2, g 0.5, D7: -0.020", r.A.Evidence[0]);
            StringAssert.Contains("\n0.200000,0.500000,Adaptive,None,D7,-0.020000,0.000000,-0.020000,-0.020000,0,var\n", CohortReportWriter.HeatMapCsv(s),
                "dayanak hücre, raporun CSV satırıyla aynı değer");
            Assert.AreEqual(CriterionStatus.NotTriggered, r.C.Status, "D7 geride, ARPDAU önde: karışık, Çatışma değil");
            Assert.AreEqual(OwnerCriterion.PartiallyFailed, r.Overall);
        }

        [Test]
        public void A_SingleAxisPointBehind_Triggers()
        {
            RunSet good = Runs(Base, Base, Good);
            CohortStudy s = Study(good, new[,] { { good, good }, { good, good } }, new[] { good, good, Runs(Base, Base, new P(520, 2900, 30)) });
            OwnerCriterionResult r = Eval(s);
            Assert.AreEqual(CriterionStatus.Triggered, r.A.Status);
            Assert.AreEqual(1, r.A.Evidence.Count, string.Join(" | ", r.A.Evidence));
            StringAssert.StartsWith("tek eksen b_near = 0.2, ARPDAU proxy: -", r.A.Evidence[0]);
        }

        [Test]
        public void A_UnclearDifference_DoesNotTrigger()
        {
            RunSet noisy = Runs(Base, Base, Good);
            // Adaptive geliri tekrar başına +200/-200 zıplar: ortalama fark sıfıra yakın, aralık sıfırı kapsar.
            for (int k = 0; k < noisy.Repeats; k++) noisy.Results[2][k].Revenue = noisy.Results[0][k].Revenue + (k % 2 == 0 ? 200 : -200);
            OwnerCriterionResult r = Eval(Study(noisy, new[,] { { noisy, noisy }, { noisy, noisy } }, new[] { noisy, noisy, noisy }));
            Assert.AreEqual(CriterionStatus.NotTriggered, r.A.Status, string.Join(" | ", r.A.Evidence));
        }

        // ---------------------------------------------------------------- (b)

        [Test]
        public void B_OnlyArpdauPositive_DoesNotTrigger()
        {
            Assert.AreEqual(CriterionStatus.NotTriggered, Eval(Uniform(Runs(Base, Base, new P(500, 3100, 30)))).B.Status);
        }

        [Test]
        public void B_OnlyD7Positive_DoesNotTrigger()
        {
            Assert.AreEqual(CriterionStatus.NotTriggered, Eval(Uniform(Runs(Base, Base, new P(520, 3000, 30)))).B.Status);
        }

        [Test]
        public void B_OnlyD1Positive_DoesNotTrigger()
        {
            P none = new P(500, 3000, 40, 900), ad = none;
            OwnerCriterionResult r = Eval(Uniform(Runs(none, ad, new P(500, 3000, 30, 950))));
            Assert.AreEqual(CriterionStatus.NotTriggered, r.B.Status, string.Join(" | ", r.B.Evidence));
            StringAssert.Contains("D1 (Adaptive - None): +0.050", string.Join(" | ", r.B.Evidence));
        }

        [Test]
        public void B_AllBehindOrUnclear_Triggers()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, Base, new P(480, 3000, 30))));
            Assert.AreEqual(CriterionStatus.Triggered, r.B.Status);
            Assert.AreEqual(3, r.B.Evidence.Count, "ARPDAU proxy, D7 ve D1 dayanağı");
        }

        // ---------------------------------------------------------------- (c)

        [Test]
        public void C_HeatConflict_Triggers()
        {
            CohortStudy s = OneHeatCell(Runs(Base, Base, Good), Runs(Base, Base, new P(480, 2900, 30)));
            OwnerCriterionResult r = Eval(s);
            Assert.AreEqual(CriterionStatus.Triggered, r.C.Status);
            Assert.AreEqual(1, r.C.Evidence.Count);
            StringAssert.StartsWith("ısı haritası, b_near 0.2, g 0.5: gelir/tutma geride, tatmin önde", r.C.Evidence[0]);
            StringAssert.Contains("| 0.2 | Ö/Ö | G/Ö! |", CohortReportWriter.Markdown(s), "raporun bölge haritasındaki ! ile aynı hücre");
        }

        [Test]
        public void C_MatrixConflict_Triggers()
        {
            RunSet good = Runs(Base, Base, Good);
            CohortStudy s = Study(Runs(Base, Base, new P(520, 3100, 50)), new[,] { { good, good }, { good, good } }, new[] { good, good, good });
            OwnerCriterionResult r = Eval(s);
            Assert.AreEqual(CriterionStatus.Triggered, r.C.Status);
            Assert.AreEqual(1, r.C.Evidence.Count);
            StringAssert.StartsWith("matris, Orta / orta: gelir/tutma önde, tatmin geride", r.C.Evidence[0]);
            Assert.AreEqual(OwnerCriterion.PartiallyFailed, r.Overall);
        }

        // ---------------------------------------------------------------- (d)

        [Test]
        public void D_WorseThanRewardedAdOnBothAxes_Triggers()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, new P(540, 3200, 30), Good)));
            Assert.AreEqual(CriterionStatus.Triggered, r.D.Status);
            StringAssert.Contains("ARPDAU proxy (Adaptive - RewardedAd): -", string.Join(" | ", r.D.Evidence));
            StringAssert.Contains("D7 (Adaptive - RewardedAd): -0.020", string.Join(" | ", r.D.Evidence));
            Assert.AreEqual(OwnerCriterion.Failed, r.Overall);
        }

        [Test]
        public void D_WorseThanRewardedAdOnlyOnArpdau_DoesNotTrigger()
        {
            OwnerCriterionResult r = Eval(Uniform(Runs(Base, new P(500, 3200, 30), Good)));
            Assert.AreEqual(CriterionStatus.NotTriggered, r.D.Status);
        }

        [Test]
        public void D_WithoutRewardedAd_IsNotEvaluable_AndOverallSaysSo()
        {
            RunSet two = new RunSet(new[] { "None", "Adaptive" }, new[] { Runs(Base, Base, Good).Results[0], Runs(Base, Base, Good).Results[2] });
            OwnerCriterionResult r = Eval(Uniform(two));
            Assert.AreEqual(CriterionStatus.NotEvaluable, r.D.Status);
            Assert.AreEqual(OwnerCriterion.NotEvaluated, r.Overall);
        }

        // ---------------------------------------------------------------- rapor bölümü

        [Test]
        public void Report_WithoutAdaptive_HasNoCriterionSection()
        {
            RunSet pair = FakeRuns.Pair("RewardedAd", 500, 520, 3000, 3100, 40, 30);
            CohortStudy s = Uniform(pair);
            Assert.IsNull(OwnerCriterion.Evaluate(s));
            StringAssert.DoesNotContain("1.6 Adaptive: ölçüt kontrolü", CohortReportWriter.Markdown(s));
        }

        [Test]
        public void Report_CriterionSection_IsGeneratedFromTheData()
        {
            string good = CohortReportWriter.Markdown(Uniform(Runs(Base, Base, Good)));
            StringAssert.Contains("### 1.6 Adaptive: ölçüt kontrolü (docs/owner-failure-criterion.md)", good);
            StringAssert.Contains("| (a) | ARPDAU proxy ya da D7, None'a göre anlamlı negatif (matris, ısı haritası, tek eksen); tetiklenirse KISMİ BAŞARISIZ | tetiklenmedi | 0 |", good);
            StringAssert.Contains("| başarı koşulu | orta senaryoda hayal kırıklığı sıklığı None'a göre anlamlı negatif (tatmin önde) | sağlandı | 1 |", good);
            StringAssert.Contains("): **BAŞARILI**.", good);

            string bad = CohortReportWriter.Markdown(OneHeatCell(Runs(Base, Base, Good), Runs(Base, Base, new P(480, 2900, 30))));
            StringAssert.Contains("- **(a)** tetiklendi: dayanak:\n  - ısı haritası, b_near 0.2, g 0.5, ARPDAU proxy: -", bad);
            StringAssert.Contains("- **(c)** tetiklendi: dayanak:\n  - ısı haritası, b_near 0.2, g 0.5: gelir/tutma geride, tatmin önde", bad);
            StringAssert.Contains("): **KISMİ BAŞARISIZ**.", bad);
            StringAssert.DoesNotContain("**BAŞARILI**", bad);
        }
    }
}
