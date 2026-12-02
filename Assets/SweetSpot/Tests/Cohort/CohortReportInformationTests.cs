using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// İlk bağımsız inceleme turu: ısı haritası yönü (satır = b_near, sütun = g), "bilgi yok" kuralı, hayatta kalma eğrisi,
    /// CSV yorum satırı, sentetik kayıt şeridi ve FixedExtraMoves notu.
    /// </summary>
    public sealed class CohortReportInformationTests
    {
        private static readonly CohortScale Small = new CohortScale(60, 10, 3, 3, 99UL, 2);

        private static CohortStudy StudyOf(string[] names, RunSet matrixRuns, HeatMap heat, RunSet[] axisPoints)
        {
            int baseline = SensitivitySweep.BaselineIndex(names);
            MatrixCell probe = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, new PolicyVerdict[0]);
            VerdictBasis basis = VerdictBasis.From(ComparisonMatrix.Scope(new[] { probe }));
            PolicyVerdict[] verdicts = new PolicyVerdict[names.Length];
            for (int i = 0; i < names.Length; i++) verdicts[i] = ConflictMarker.Evaluate(matrixRuns, i, baseline, basis);
            MatrixCell cell = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, verdicts);
            ComparisonMatrix matrix = new ComparisonMatrix(names, new[] { cell });
            AxisSweep axis = new AxisSweep(CohortParam.BNear, new[] { 0.0, 0.1, 0.2 }, axisPoints);
            RhythmReport rhythm = new RhythmReport(new List<string>(), new List<string>(), 0);
            return new CohortStudy(CohortParams.Default(), Small, CohortParams.MidProfile, names, new[] { axis }, heat, matrix, rhythm, 0, 0, 0, 0);
        }

        private static CohortStudy Uniform(RunSet runs)
        {
            HeatMap heat = new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { runs, runs }, { runs, runs } });
            return StudyOf(runs.PolicyNames, runs, heat, new[] { runs, runs, runs });
        }

        // ---------------------------------------------------------------- E2: ısı haritası yönü

        /// <summary>D7 ve ARPDAU farkı k/1000; tatmin farkı +0,5 (Çatışma) ya da -0,5.</summary>
        private static RunSet HeatCell(int k, bool conflict)
        {
            return FakeRuns.Pair("P", 500, 500 + k, 3000, 3000 + 7 * k, 40, conflict ? 45 : 35);
        }

        /// <summary>Asimetrik ısı haritası: 2 b_near x 3 g; hücre (b, g) değeri k = 10·(b+1) + (g+1), yalnız (1, 2) Çatışma.</summary>
        private static CohortStudy Asymmetric()
        {
            double[] bNear = { 0.0, 0.2 };
            double[] g = { 0.0, 0.25, 0.5 };
            RunSet[,] cells = new RunSet[bNear.Length, g.Length];
            for (int b = 0; b < bNear.Length; b++)
            {
                for (int j = 0; j < g.Length; j++) cells[b, j] = HeatCell(10 * (b + 1) + (j + 1), b == 1 && j == 2);
            }

            return StudyOf(new[] { "None", "P" }, cells[0, 0], new HeatMap(bNear, g, cells), new[] { cells[0, 0], cells[0, 1], cells[0, 2] });
        }

        [Test]
        public void HeatMapMarkdown_RowsAreBNear_ColumnsAreG_EachCellBoundToItsOwnValue()
        {
            string md = CohortReportWriter.Markdown(Asymmetric());
            StringAssert.Contains("| b_near \\ g | 0 | 0.25 | 0.5 |", md);
            StringAssert.Contains("| 0 | +0.011 | +0.012 | +0.013 |", md, "satır b_near = 0, sütunlar g sırasıyla");
            StringAssert.Contains("| 0.2 | +0.021 | +0.022 | +0.023 |", md, "satır b_near = 0,2");
            StringAssert.Contains("| 0 | Ö/Ö | Ö/Ö | Ö/Ö |", md, "bölge haritası: ilk satırda Çatışma yok");
            StringAssert.Contains("| 0.2 | Ö/Ö | Ö/Ö | Ö/G! |", md, "bölge haritası: Çatışma yalnız (b_near 0,2; g 0,5) hücresinde");
        }

        [Test]
        public void HeatMapCsv_EachRowCarriesItsOwnBNearAndG()
        {
            string csv = CohortReportWriter.HeatMapCsv(Asymmetric());
            StringAssert.Contains("\n0.000000,0.000000,P,None,D7,0.011000,", csv);
            StringAssert.Contains("\n0.000000,0.500000,P,None,ARPDAU proxy,0.013000,", csv);
            StringAssert.Contains("\n0.200000,0.000000,P,None,ARPDAU proxy,0.021000,", csv);
            StringAssert.Contains("\n0.200000,0.250000,P,None,D7,0.022000,", csv);
            StringAssert.Contains("\n0.200000,0.500000,P,None,D7,0.023000,", csv);
            Assert.AreEqual(2 + 1 * 4 * 6, csv.TrimEnd('\n').Split('\n').Length, "yorum + başlık + 1 politika x 4 ölçüt x 6 hücre");
        }

        // ---------------------------------------------------------------- "bilgi yok" kuralı

        /// <summary>D7 her koşuda 0 (sabit); gelir ve hayal kırıklığı tekrarlar arasında oynar.</summary>
        private static RunSet ConstantD7(double revenueNone, double revenuePolicy, long frustNone, long frustPolicy)
        {
            CohortResult[] none = new CohortResult[FakeRuns.Jitter.Length];
            CohortResult[] pol = new CohortResult[FakeRuns.Jitter.Length];
            for (int r = 0; r < none.Length; r++)
            {
                none[r] = FakeRuns.Result(0, revenueNone + FakeRuns.Jitter[r], frustNone + FakeRuns.Jitter[r]);
                pol[r] = FakeRuns.Result(0, revenuePolicy + FakeRuns.Jitter[r], frustPolicy + FakeRuns.Jitter[r]);
            }

            return new RunSet(new[] { "None", "FrustrationGated" }, new[] { none, pol });
        }

        [Test]
        public void ConstantD7_IsMarkedNoInformation_AndVerdictRestsOnArpdauOnly()
        {
            CohortStudy s = Uniform(ConstantD7(3000, 3400, 40, 60));
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("> **Bilgi taşımayan eksenler (bu koşu).**", md);
            StringAssert.Contains("> - matris: D7: bilgi yok (tüm hücrelerde sabit: 0.000)", md);
            StringAssert.Contains("> - ısı haritası: D7: bilgi yok (tüm hücrelerde sabit: 0.000)", md);
            StringAssert.Contains("> - matris, FrustrationGated - None: gelir/tutma = yalnız ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)\n", md);
            StringAssert.Contains("> - ısı haritası, FrustrationGated - None: gelir/tutma = yalnız ARPDAU proxy;", md);
            StringAssert.Contains("| D7 | bilgi yok (tüm hücrelerde sabit: 0.000) | bilgi yok (tüm hücrelerde sabit: 0.000) |", md);
            StringAssert.Contains("| ARPDAU proxy | bilgi var | bilgi var |", md);
            StringAssert.DoesNotContain("+0.000 ±0.000", md, "sabit ölçütün sıfır farkı 'belirsiz' gibi gösterilmez");
            StringAssert.Contains("- **Çatışma**: Orta / orta / FrustrationGated: gelir/tutma önde (yalnız ARPDAU proxy), tatmin geride", md, "Çatışma ARPDAU ve hayal kırıklığından");
            StringAssert.Contains("| Orta / orta | FrustrationGated | önde (yalnız ARPDAU proxy) | geride | Çatışma |", md);
            StringAssert.Contains("| b_near · D7 · FrustrationGated - None | bilgi yok (tüm noktalarda sabit: 0.000) | - | - | - |", md);
            StringAssert.Contains("bilgi yok (tüm hücrelerde sabit: 0.000); fark her hücrede sıfırdır, tablo verilmedi.", md);
            Assert.AreEqual(Verdict.Ahead, s.Matrix.Cells[0].Verdicts[1].Economic);
            Assert.IsFalse(s.Matrix.BasisFor(1).D7);
            Assert.IsTrue(s.Matrix.BasisFor(1).Arpdau);

            StringAssert.Contains("b_near,D7,FrustrationGated,None,,bilgi yok,bilgi yok,sabit 0.000000\n", CohortReportWriter.BreakpointsCsv(s));
            string matrixCsv = CohortReportWriter.MatrixCsv(s);
            StringAssert.Contains(",FrustrationGated,D7,0.000000,0.000000,0.000000,0.000000,önde,geride,Çatışma,yok\n", matrixCsv);
            StringAssert.Contains(",FrustrationGated,ARPDAU proxy,", matrixCsv);
            StringAssert.Contains(",önde,geride,Çatışma,var\n", matrixCsv);
        }

        [Test]
        public void D7ConstantOnlyForOneComparison_IsNoInformationThere_OtherPolicyKeepsD7()
        {
            // Tam ölçekli koşunun biçimi: None ve Gated'de D7 her koşuda 0; yalnız FixedExtraMoves'ta birkaç oyuncu 7. güne kalıyor.
            // Üçüncü politikanın değişmesi Gated - None karşılaştırmasına bilgi kazandırmaz.
            int n = FakeRuns.Jitter.Length;
            CohortResult[] none = new CohortResult[n], gated = new CohortResult[n], fixedMoves = new CohortResult[n];
            for (int r = 0; r < n; r++)
            {
                int j = FakeRuns.Jitter[r];
                none[r] = FakeRuns.Result(0, 3000 + j, 40 + j);
                gated[r] = FakeRuns.Result(0, 3400 + j, 60 + j);
                fixedMoves[r] = FakeRuns.Result(5 + j, 2800 + j, 30 + j);
            }

            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated", "FixedExtraMoves" }, new[] { none, gated, fixedMoves }));
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("> - matris: D7: şu karşılaştırmalarda bilgi yok (iki politika da tüm hücrelerde sabit; değer çift başına parantez içinde): FrustrationGated - None (sabit 0.000); diğer karşılaştırmalarda bilgi var\n", md);
            StringAssert.Contains("> - matris, FrustrationGated - None: gelir/tutma = yalnız ARPDAU proxy;", md);
            StringAssert.Contains("> - matris, FixedExtraMoves - None: gelir/tutma = D7 ve ARPDAU proxy;", md);
            StringAssert.Contains("| bilgi yok | +0.057 ±0.000 | önde (yalnız ARPDAU proxy) | geride | Çatışma |", md, "Gated satırında fark D7 'bilgi yok'");
            StringAssert.Contains("| Orta / orta | FrustrationGated | önde (yalnız ARPDAU proxy) | geride | Çatışma |", md);
            StringAssert.Contains("| b_near · D7 · FrustrationGated - None | bilgi yok (tüm noktalarda sabit: 0.000) | - | - | - |", md);
            StringAssert.DoesNotContain("| b_near · D7 · FixedExtraMoves - None | bilgi yok", md);
            StringAssert.DoesNotContain("| b_near · D7 · FixedExtraMoves - FrustrationGated | bilgi yok", md);
            Assert.IsFalse(s.Matrix.BasisFor(1).D7);
            Assert.IsTrue(s.Matrix.BasisFor(2).D7);
            StringAssert.Contains(",FrustrationGated,D7,0.000000,0.000000,0.000000,0.000000,önde,geride,Çatışma,yok\n", CohortReportWriter.MatrixCsv(s));        }

        [Test]
        public void NoVerdictAxisCarriesInformation_WritesNoVerdict_AndNoConflict()
        {
            CohortResult[] none = new CohortResult[3];
            CohortResult[] pol = new CohortResult[3];
            for (int r = 0; r < 3; r++)
            {
                none[r] = FakeRuns.Result(0, 0, 0);
                pol[r] = FakeRuns.Result(0, 0, 0);
            }

            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated" }, new[] { none, pol }));
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("Matriste Çatışma için hüküm yok", md);
            StringAssert.Contains("| Orta / orta | FrustrationGated | hüküm yok | hüküm yok | - |", md);
            StringAssert.Contains("gelir/tutma = hüküm yok (D7 ve ARPDAU proxy bilgi taşımıyor)", md);
            StringAssert.Contains("| 0 | -/- | -/- |", md, "bölge haritası: hüküm yok");
            StringAssert.DoesNotContain("**Çatışma**", md);
        }

        [Test]
        public void VaryingD7_IsNotMarkedNoInformation()
        {
            string md = CohortReportWriter.Markdown(Uniform(FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60)));
            StringAssert.DoesNotContain("matris: D7: bilgi yok", md);
            StringAssert.Contains("gelir/tutma = D7 ve ARPDAU proxy", md);
            StringAssert.Contains("| D7 | bilgi var | bilgi var |", md);
        }

        [Test]
        public void ConflictMarker_WithBasis_IgnoresAxesWithoutInformation()
        {
            Interval up = new Interval(0.1, 0.01, 5);
            Interval down = new Interval(-0.1, 0.01, 5);
            Assert.AreEqual(Verdict.Mixed, ConflictMarker.Economic(up, down));
            Assert.AreEqual(Verdict.Behind, ConflictMarker.Economic(up, down, new VerdictBasis(false, true, true)), "D7 yok sayılır");
            Assert.AreEqual(Verdict.Ahead, ConflictMarker.Economic(up, down, new VerdictBasis(true, false, true)), "ARPDAU yok sayılır");
            Assert.AreEqual(Verdict.NoInformation, ConflictMarker.Economic(up, down, new VerdictBasis(false, false, true)));
            Assert.AreEqual(Verdict.NoInformation, ConflictMarker.Satisfaction(up, false));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.NoInformation, Verdict.Behind));
            Assert.IsFalse(ConflictMarker.IsConflict(Verdict.Ahead, Verdict.NoInformation));
        }

        [Test]
        public void InformationRule_ConstantAndNaN()
        {
            RunSet zero = ConstantD7(3000, 3000, 40, 40);
            double value;
            Assert.IsTrue(InformationRule.IsConstant(new[] { zero }, CohortMetric.D7, out value));
            Assert.AreEqual(0.0, value);
            Assert.IsFalse(InformationRule.IsConstant(new[] { zero }, CohortMetric.Arpdau, out value), "gelir tekrarlar arasında oynuyor");
            Assert.IsTrue(InformationRule.IsConstant(new[] { zero }, CohortMetric.ContinueConversion, out value), "hepsi tanımsız = sabit");
            Assert.IsTrue(double.IsNaN(value));
            RunSet other = FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60);
            Assert.IsFalse(InformationRule.IsConstant(new[] { zero, other }, CohortMetric.D7, out value), "kapsamın bir hücresinde farklıysa bilgi var");
        }

        // ---------------------------------------------------------------- hayatta kalma eğrisi

        private static CohortResult Curve(params long[] active)
        {
            CohortResult r = new CohortResult(1000, active.Length - 1);
            for (int d = 0; d < active.Length; d++) r.ActiveAtDayStart[d] = active[d];
            r.Attempts = 1000;
            return r;
        }

        [Test]
        public void SurvivalCurve_IsInSummary_AsOneLinePerPolicy()
        {
            CohortResult[] none = { Curve(1000, 500, 250, 0, 0, 0, 0, 0), Curve(1000, 500, 250, 0, 0, 0, 0, 0) };
            CohortResult[] pol = { Curve(1000, 600, 300, 100, 50, 0, 0, 0), Curve(1000, 600, 300, 100, 50, 0, 0, 0) };
            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated" }, new[] { none, pol }));
            string md = CohortReportWriter.Markdown(s);
            int curve = md.IndexOf("### 1.5 Günlük hayatta kalma eğrisi", StringComparison.Ordinal);
            Assert.Greater(curve, 0);
            Assert.Less(curve, md.IndexOf("## 2. Varsayımlar", StringComparison.Ordinal), "eğri özet bölümünde");
            StringAssert.Contains("| hücre (profil / senaryo) | politika | eğri (gün 1..7) | gün 1 | gün 2 | gün 3 | gün 7 | herkesin ayrıldığı ilk gün |", md);
            StringAssert.Contains("| Orta / orta | None | ▅▃····· | 0.500 ±0.000 | 0.250 ±0.000 | 0.000 ±0.000 | 0.000 ±0.000 | 3 |", md);
            StringAssert.Contains("| Orta / orta | FrustrationGated | ▅▃▂▁··· | 0.600 ±0.000 | 0.300 ±0.000 | 0.100 ±0.000 | 0.000 ±0.000 | 5 |", md);
            StringAssert.Contains("| None | 0.500 ±0.000 | 0.000 ±0.000 | bilgi yok |", md, "matris: D1, D3 kendi günlerinden; D7 sabit 0");
            StringAssert.Contains("\nOrta,orta,FrustrationGated,3,0.100000,0.000000\n", CohortReportWriter.SurvivalCsv(s));
        }

        // ---------------------------------------------------------------- CSV yorum satırı, sentetik şerit, dil

        [Test]
        public void EveryCsv_StartsWithSimulatedComment_AndRecordTableSkipsIt()
        {
            CohortStudy s = Uniform(FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60));
            string[] csvs =
            {
                CohortReportWriter.SweepCsv(s), CohortReportWriter.BreakpointsCsv(s), CohortReportWriter.HeatMapCsv(s),
                CohortReportWriter.MatrixCsv(s), CohortReportWriter.SurvivalCsv(s)
            };
            for (int i = 0; i < csvs.Length; i++) StringAssert.StartsWith("# Simüle; gerçek oyuncu verisi değildir.\n", csvs[i], "CSV " + i);
            Assert.IsTrue(RecordTable.IsComment(csvs[0].Split('\n')[0]));
        }

        [Test]
        public void SyntheticSource_PutsBannerRightAfterTheSimulatedLine()
        {
            CohortStudy s = Uniform(FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60));
            foreach (string source in new[] { "SENTETİK fikstür (TestRecords)", "sentetik kayıt" })
            {
                s.RecordSource = source;
                string[] lines = CohortReportWriter.Markdown(s).Split('\n');
                Assert.AreEqual(CohortReportWriter.TableNote, lines[0]);
                StringAssert.StartsWith(CohortReportWriter.SyntheticBanner, lines[2], source);
                StringAssert.Contains("SENTETİK KAYIT: sonuç değildir, yalnız düzenek denemesi", lines[2]);
            }

            s.RecordSource = "paket (b) çıktısı";
            string md = CohortReportWriter.Markdown(s);
            StringAssert.StartsWith(CohortReportWriter.TableNote + "\n\n# ", md);
            StringAssert.DoesNotContain("SENTETİK KAYIT", md);
        }

        [Test]
        public void Language_SaysOndeGeride_NotOndeki()
        {
            string md = CohortReportWriter.Markdown(Uniform(FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60)));
            StringAssert.Contains("politikanın önde/geride olduğu", md);
            StringAssert.DoesNotContain("öndeki", md);
            StringAssert.Contains(CohortParams.PerLossNote, md);
            StringAssert.Contains("q0 ve δ kayıp başına uygulanır (model tanımı: her kayıptan sonra ayrılma kararı)", md);
        }

        [Test]
        public void PerLossNote_IsAModellingNote_WithoutNumericResultClaims()
        {
            // Sembol adları (q0, D7) sayı değildir; bunların dışında rakam = sayısal iddia.
            string note = CohortParams.PerLossNote.Replace("q0", string.Empty).Replace("D7", string.Empty);
            foreach (char ch in note) Assert.IsFalse(char.IsDigit(ch), "not sayısal sonuç iddiası içermemeli: " + CohortParams.PerLossNote);
            StringAssert.DoesNotContain("sıfıra yakın", CohortParams.PerLossNote);
            StringAssert.Contains("Bilgi taşımayan eksenler", CohortParams.PerLossNote);
            StringAssert.DoesNotContain("sıfıra yakın", CohortReportWriter.Markdown(Uniform(FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60))));
        }

        [Test]
        public void MatrixDiff_MarksIntervalCoveringZero_AndNamesTheAxisThatGaveTheDirection()
        {
            // D7 farkı tekrarlar arasında +30/-30 zıplar (aralık sıfırı kapsar); ARPDAU farkı sabit +400 (anlamlı).
            int n = FakeRuns.Jitter.Length;
            CohortResult[] none = new CohortResult[n], pol = new CohortResult[n];
            for (int r = 0; r < n; r++)
            {
                int j = FakeRuns.Jitter[r];
                none[r] = FakeRuns.Result(500 + j, 3000 + j, 40 + j);
                pol[r] = FakeRuns.Result((r % 2 == 0 ? 530 : 470) + j, 3400 + j, 60 + j);
            }

            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated" }, new[] { none, pol }));
            string md = CohortReportWriter.Markdown(s);
            Assert.IsTrue(s.Matrix.BasisFor(1).D7, "D7 bilgi taşıyor (sabit değil), ama yönü belirsiz");
            StringAssert.Contains("~ | +0.057 ±0.000 | önde (ARPDAU proxy; D7 belirsiz) | geride | Çatışma |", md, "fark D7 hücresinde ~; dayanak ARPDAU");
            StringAssert.Contains("| Orta / orta | FrustrationGated | önde (ARPDAU proxy; D7 belirsiz) | geride | Çatışma |", md);
            StringAssert.DoesNotContain("+0.057 ±0.000~", md, "anlamlı fark ~ almaz");
        }

        [Test]
        public void InformationText_WritesEachConstantComparisonWithItsOwnValue()
        {
            int n = FakeRuns.Jitter.Length;
            CohortResult[] none = new CohortResult[n], gated = new CohortResult[n], ad = new CohortResult[n], fixedMoves = new CohortResult[n];
            for (int r = 0; r < n; r++)
            {
                int j = FakeRuns.Jitter[r];
                none[r] = FakeRuns.Result(0, 3000 + j, 40 + j);
                gated[r] = FakeRuns.Result(0, 3400 + j, 60 + j);
                ad[r] = FakeRuns.Result(0, 3100 + j, 45 + j);
                fixedMoves[r] = FakeRuns.Result(5 + j, 2800 + j, 30 + j);
            }

            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated", "RewardedAd", "FixedExtraMoves" }, new[] { none, gated, ad, fixedMoves }));
            StringAssert.Contains("): FrustrationGated - None (sabit 0.000), RewardedAd - None (sabit 0.000); diğer karşılaştırmalarda bilgi var", CohortReportWriter.Markdown(s));
        }

        [Test]
        public void AdaptiveNote_SaysOwnerCriterionFileStatus()
        {
            RunSet pair = FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60);
            Assert.IsFalse(CohortReportWriter.Markdown(Uniform(pair)).Contains("owner-failure-criterion"), "Adaptive listede yoksa not yok");
            CohortStudy s = Uniform(new RunSet(new[] { "None", "FrustrationGated", "Adaptive" }, new[] { pair.Results[0], pair.Results[1], pair.Results[0] }));
            StringAssert.Contains("Adaptive politikası bu koşuda None ile aynı sayaçları verdi", CohortReportWriter.Markdown(s));
            StringAssert.Contains("docs/owner-failure-criterion.md dosyasını bekler; bu dosya bu koşuda yoktu, ölçütler değerlendirilmedi", CohortReportWriter.Markdown(s));
            StringAssert.DoesNotContain("Genel sonuç (öncelik", CohortReportWriter.Markdown(s), "dosya yokken ölçüt değerlendirilmez");
            s.OwnerCriterionPresent = true;
            string md = CohortReportWriter.Markdown(s);
            StringAssert.DoesNotContain("bu dosya bu koşuda yoktu", md);
            StringAssert.Contains("### 1.6 Adaptive: ölçüt kontrolü (docs/owner-failure-criterion.md)", md);
            StringAssert.Contains("Genel sonuç (öncelik", md, "dosya varken ölçüt kontrolü kodla üretilir");
            StringAssert.DoesNotContain("iskelet", md, "rapor Adaptive'in iskelet olduğunu sabit yazmaz");
        }

        // ---------------------------------------------------------------- FixedExtraMoves

        [Test]
        public void MvpPolicies_IncludeFixedExtraMoves_AsNaiveBaseline()
        {
            IRescuePolicy[] mvp = SensitivitySweep.MvpPolicies();
            string[] names = new string[mvp.Length];
            for (int i = 0; i < mvp.Length; i++) names[i] = mvp[i].Name;
            CollectionAssert.AreEqual(new[] { "None", "FrustrationGated", "RewardedAd", "Adaptive", "FixedExtraMoves" }, names);

            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            CohortStudy s = SensitivitySweep.RunMvp(table, Small, new IRescuePolicy[] { new NoRescuePolicy(), new FixedExtraMovesPolicy() });
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("FixedExtraMoves (naif cömertlik tabanı (ürün adayı değil))", md);
            StringAssert.Contains("| FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) |", md, "7.1 izleme listesi satırı");
            StringAssert.DoesNotContain("bu koşunun politika listesinde yok", md);

            CohortStudy without = SensitivitySweep.RunMvp(table, Small, new IRescuePolicy[] { new NoRescuePolicy(), new FrustrationGatedPolicy() });
            StringAssert.Contains("FixedExtraMoves (naif cömertlik tabanı (ürün adayı değil)) bu koşunun politika listesinde yok; satırı ölçülmedi.", CohortReportWriter.Markdown(without));
        }

        [Test]
        public void RetentionByAxisPoint_ShowsD7InformationPerPoint_AndDeltaNotSwept()
        {
            RunSet flat = ConstantD7(3000, 3400, 40, 60);
            RunSet varying = FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60);
            HeatMap heat = new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { flat, flat }, { flat, flat } });
            CohortStudy s = StudyOf(flat.PolicyNames, flat, heat, new[] { varying, flat, flat });
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("| eksen | değer | D1 | D3 | D7 | D7 bilgi |", md);
            StringAssert.Contains("| b_near | 0 | 1.000 - 1.000 | 1.000 - 1.000 | 0.500 - 0.580 | var |", md);
            StringAssert.Contains("| b_near | 0.1 | 1.000 - 1.000 | 1.000 - 1.000 | 0.000 - 0.000 | yok (sabit 0.000) |", md);
            StringAssert.Contains("δ bu koşuda taranmadı", md);
        }
    }
}
