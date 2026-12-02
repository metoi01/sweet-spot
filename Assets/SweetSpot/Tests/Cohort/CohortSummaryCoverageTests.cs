using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// İkinci bağımsız inceleme turu: özetin ısı haritası Çatışmalarını kapsaması, hipotez §5 "koruma sağlanmayan bölgeler", ısı haritası
    /// hayal kırıklığı sütunları ve CSV'den hüküm doğrulama, '~' eşiği, matris CSV'sinin tamlığı, belirsiz kırılma satırı.
    /// </summary>
    public sealed class CohortSummaryCoverageTests
    {
        private static readonly CohortScale Small = new CohortScale(60, 10, 3, 3, 99UL, 2);
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static CohortStudy StudyOf(string[] names, RunSet matrixRuns, HeatMap heat, RunSet[] axisPoints)
        {
            int baseline = SensitivitySweep.BaselineIndex(names);
            MatrixCell probe = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, new PolicyVerdict[0]);
            VerdictBasis[] bases = VerdictBasis.ForPairs(ComparisonMatrix.Scope(new[] { probe }), names.Length, baseline);
            PolicyVerdict[] verdicts = new PolicyVerdict[names.Length];
            for (int i = 0; i < names.Length; i++) verdicts[i] = ConflictMarker.Evaluate(matrixRuns, i, baseline, bases[i]);
            MatrixCell cell = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), matrixRuns, verdicts);
            AxisSweep axis = new AxisSweep(CohortParam.BNear, new[] { 0.0, 0.1, 0.2 }, axisPoints);
            RhythmReport rhythm = new RhythmReport(new List<string>(), new List<string>(), 0);
            return new CohortStudy(CohortParams.Default(), Small, CohortParams.MidProfile, names, new[] { axis }, heat,
                new ComparisonMatrix(names, new[] { cell }), rhythm, 0, 0, 0, 0);
        }

        /// <summary>2 b_near x 3 g; yalnız (b_near 0,2; g 0,5) Çatışma (gelir önde, hayal kırıklığı fazla). Matris hücresi (0, 0): Çatışma yok.</summary>
        private static CohortStudy OneHeatConflict()
        {
            double[] bNear = { 0.0, 0.2 };
            double[] g = { 0.0, 0.25, 0.5 };
            RunSet[,] cells = new RunSet[2, 3];
            for (int b = 0; b < 2; b++)
            {
                for (int j = 0; j < 3; j++)
                {
                    int k = 10 * (b + 1) + (j + 1);
                    cells[b, j] = FakeRuns.Pair("P", 500, 500 + k, 3000, 3000 + 7 * k, 40, b == 1 && j == 2 ? 45 : 35);
                }
            }

            return StudyOf(new[] { "None", "P" }, cells[0, 0], new HeatMap(bNear, g, cells), new[] { cells[0, 0], cells[0, 1], cells[0, 2] });
        }

        // ---------------------------------------------------------------- E1 / E4c

        [Test]
        public void Summary_ListsHeatMapConflictsFirst_WithCountsComputedByCode()
        {
            string md = CohortReportWriter.Markdown(OneHeatConflict());
            StringAssert.Contains("Toplam: ısı haritasında 1, matriste 0 Çatışma hücresi.", md);
            StringAssert.Contains("ısı haritasında Çatışma hücresi: 1.", md);
            StringAssert.Contains("Bu koşuda matriste Çatışma hücresi yok.", md);
            string line = "- **Çatışma (ısı haritası)**: P, b_near = 0.2, g = 0.5: gelir/tutma önde, tatmin geride; D7 farkı +0.023 ±0.000, "
                + "ARPDAU farkı +0.023 ±0.000, hayal kırıklığı farkı +0.500 ±0.000; komşu hücreler: (0; 0.5) Ö/Ö, (0.2; 0.25) Ö/Ö; "
                + "kırılgan (§5): komşu hücrelerin hiçbirinde Çatışma yok\n";
            StringAssert.Contains(line, md);
            int heat = md.IndexOf("- **Çatışma (ısı haritası)**", StringComparison.Ordinal);
            Assert.Less(heat, md.IndexOf("Bu koşuda matriste Çatışma hücresi yok.", StringComparison.Ordinal), "ısı haritası Çatışmaları önce");
            Assert.Less(heat, md.IndexOf("### 1.2 Koruma", StringComparison.Ordinal), "Çatışmalar özetin §1.1'inde");
            StringAssert.DoesNotContain("Çatışma işaretlenen hücre yok", md);
        }

        // ---------------------------------------------------------------- E2

        [Test]
        public void ProtectionSection_NamesRegionsBehindNone_PerAxis_AndMarksFragileCells()
        {
            // ARPDAU farkı -0,010 (geride) olan hücreler: (0, 0), (0,2; 0,25), (0,2; 0,5); diğerleri +0,010. D7 farkı hep +.
            double[] bNear = { 0.0, 0.2 };
            double[] g = { 0.0, 0.25, 0.5 };
            RunSet[,] cells = new RunSet[2, 3];
            for (int b = 0; b < 2; b++)
            {
                for (int j = 0; j < 3; j++)
                {
                    bool behind = (b == 0 && j == 0) || (b == 1 && j >= 1);
                    cells[b, j] = FakeRuns.Pair("P", 500, 520, 3000, behind ? 2930 : 3070, 40, 35);
                }
            }

            CohortStudy s = StudyOf(new[] { "None", "P" }, cells[0, 0], new HeatMap(bNear, g, cells), new[] { cells[0, 0], cells[0, 1], cells[0, 2] });
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("### 1.2 Koruma sağlanmayan bölgeler (hipotez §5)", md);
            StringAssert.Contains("- **P**: None'un gerisinde ölçülen bölgeler; bu varsayım aralığında koruma sağlanmıyor (hipotez §5).\n", md);
            StringAssert.Contains("  - matris, ARPDAU proxy: Orta / orta (-0.010 ±0.000)\n", md);
            StringAssert.Contains("  - ısı haritası, ARPDAU proxy: b_near 0: g 0; b_near 0.2: g 0.25 - 0.5 (kırılgan, komşusunda aynı eksende aynı yönde ölçülmeyen tek hücre: b_near 0, g 0)\n", md);
            StringAssert.Contains("  - tek eksen taraması b_near, ARPDAU proxy: 0\n", md);
            string behindPart = md.Substring(md.IndexOf("### 1.2 Koruma", StringComparison.Ordinal));
            behindPart = behindPart.Substring(0, behindPart.IndexOf("#### Önde ölçülen bölgeler", StringComparison.Ordinal));
            StringAssert.DoesNotContain("ısı haritası, D7:", behindPart, "D7 farkı önde: geride bölge yok");

            // Hipotez §5: önde kalma da aynı kesinlikle (cila 5).
            string aheadPart = md.Substring(md.IndexOf("#### Önde ölçülen bölgeler", StringComparison.Ordinal));
            StringAssert.Contains("- **P**: None'un önünde ölçülen bölgeler:\n", aheadPart);
            StringAssert.Contains("  - ısı haritası, ARPDAU proxy: b_near 0: g 0.25 - 0.5; b_near 0.2: g 0 (kırılgan, komşusunda aynı eksende aynı yönde ölçülmeyen tek hücre: b_near 0.2, g 0)\n", aheadPart);
            StringAssert.Contains("  - tek eksen taraması b_near, ARPDAU proxy: 0.1 - 0.2\n", aheadPart);
            StringAssert.Contains("  - matris, D7: Orta / orta (+0.020 ±0.000)\n", aheadPart);
            StringAssert.Contains("  - ısı haritası, D7: b_near 0: g tüm değerler; b_near 0.2: g tüm değerler\n", aheadPart);
            StringAssert.Contains("  - matris, hayal kırıklığı sıklığı (100 denemede), düşük = önde: Orta / orta (-0.500 ±0.000)\n", aheadPart);
            StringAssert.Contains("  - tek eksen taraması b_near, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.2\n", aheadPart);
            // Değer yargısı yok ("telafiye kötümser" senaryo adıdır, kelime sınırıyla ayrılır).
            foreach (string word in new[] { "başarısız", "kötü", "sorunlu" })
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(md, @"(?<!\w)" + word + @"(?!\w)"), "değer yargısı: " + word);
        }

        /// <summary>ARPDAU farkı tekrarlar arasında -300/+200 (gelir birimi) zıplar: ortalama negatif (-60), aralık sıfırı kapsar (belirsiz). D7 +20, hayal kırıklığı -5.</summary>
        private static RunSet NegativeButUncertain()
        {
            int[] delta = { -300, 200, -300, 200, -100 };
            CohortResult[] none = new CohortResult[5], pol = new CohortResult[5];
            for (int r = 0; r < 5; r++)
            {
                int j = FakeRuns.Jitter[r];
                none[r] = FakeRuns.Result(500 + j, 3000 + j, 40 + j);
                pol[r] = FakeRuns.Result(520 + j, 3000 + j + delta[r], 35 + j);
            }

            return new RunSet(new[] { "None", "P" }, new[] { none, pol });
        }

        [Test]
        public void ProtectionSection_NegativeMeanWithIntervalCoveringZero_IsNotBehind_InEveryScope()
        {
            RunSet behind = FakeRuns.Pair("P", 500, 520, 3000, 2930, 40, 35);
            RunSet uncertain = NegativeButUncertain();
            RunSet ahead = FakeRuns.Pair("P", 500, 520, 3000, 3070, 40, 35);
            Interval check = uncertain.Diff(1, 0, CohortMetric.Arpdau);
            Assert.Less(check.Mean, 0.0, "fikstür: ortalama negatif");
            Assert.IsTrue(check.ContainsZero, "fikstür: aralık sıfırı kapsıyor");

            // Isı haritası: (0, 0) geride (anlamlı), komşusu (0; 0,25) ortalaması negatif ama belirsiz, diğerleri önde.
            RunSet[,] cells = { { behind, uncertain, ahead }, { ahead, ahead, ahead } };
            HeatMap heat = new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.25, 0.5 }, cells);
            // Matris: kötümser hücre geride (anlamlı), orta hücre negatif ama belirsiz.
            string[] names = { "None", "P" };
            RunSet[] matrixRuns = { behind, uncertain };
            ScenarioDef[] scenarios = { CohortParams.PessimisticScenario, CohortParams.MidScenario };
            MatrixCell[] probe = { new MatrixCell(CohortParams.MidProfile, scenarios[0], CohortParams.Default(), matrixRuns[0], new PolicyVerdict[0]),
                new MatrixCell(CohortParams.MidProfile, scenarios[1], CohortParams.Default(), matrixRuns[1], new PolicyVerdict[0]) };
            VerdictBasis[] bases = VerdictBasis.ForPairs(ComparisonMatrix.Scope(probe), 2, 0);
            MatrixCell[] matrixCells = new MatrixCell[2];
            for (int c = 0; c < 2; c++)
            {
                PolicyVerdict[] v = { ConflictMarker.Evaluate(matrixRuns[c], 0, 0, bases[0]), ConflictMarker.Evaluate(matrixRuns[c], 1, 0, bases[1]) };
                matrixCells[c] = new MatrixCell(CohortParams.MidProfile, scenarios[c], CohortParams.Default().WithScenario(scenarios[c]), matrixRuns[c], v);
            }

            // Tek eksen: 0 geride (anlamlı), 0,1 negatif ama belirsiz, 0,2 önde.
            AxisSweep axis = new AxisSweep(CohortParam.BNear, new[] { 0.0, 0.1, 0.2 }, new[] { behind, uncertain, ahead });
            CohortStudy s = new CohortStudy(CohortParams.Default(), Small, CohortParams.MidProfile, names, new[] { axis }, heat,
                new ComparisonMatrix(names, matrixCells), new RhythmReport(new List<string>(), new List<string>(), 0), 0, 0, 0, 0);
            string md = CohortReportWriter.Markdown(s);
            StringAssert.Contains("  - ısı haritası, ARPDAU proxy: b_near 0: g 0 (kırılgan, komşusunda aynı eksende aynı yönde ölçülmeyen tek hücre: b_near 0, g 0)\n", md,
                "belirsiz (0; 0,25) geride sayılmaz; anlamlı komşusu (0; 0) sayılır");
            StringAssert.Contains("  - tek eksen taraması b_near, ARPDAU proxy: 0\n", md, "belirsiz 0,1 noktası geride sayılmaz");
            StringAssert.Contains("  - matris, ARPDAU proxy: Orta / telafiye kötümser (-0.010 ±0.000)\n", md, "belirsiz orta hücre geride sayılmaz");
        }

        [Test]
        public void HeatConflictNeighbours_InteriorEdgeCorner_AndNeighbourConflictIsNotFragile()
        {
            // 3x3: Çatışma köşede (0,0), içte (0,1; 0,25) ve onun yanındaki kenarda (0,1; 0,5).
            double[] bNear = { 0.0, 0.1, 0.2 };
            double[] g = { 0.0, 0.25, 0.5 };
            RunSet[,] cells = new RunSet[3, 3];
            for (int b = 0; b < 3; b++)
            {
                for (int j = 0; j < 3; j++)
                {
                    bool conflict = (b == 0 && j == 0) || (b == 1 && j >= 1);
                    int k = 10 * (b + 1) + (j + 1);
                    cells[b, j] = FakeRuns.Pair("P", 500, 500 + k, 3000, 3000 + 7 * k, 40, conflict ? 45 : 35);
                }
            }

            string md = CohortReportWriter.Markdown(StudyOf(new[] { "None", "P" }, cells[0, 1], new HeatMap(bNear, g, cells), new[] { cells[0, 1], cells[0, 1], cells[0, 1] }));
            StringAssert.Contains("Toplam: ısı haritasında 3, matriste 0 Çatışma hücresi.", md);
            StringAssert.Contains("b_near = 0, g = 0: gelir/tutma önde, tatmin geride; D7 farkı +0.011 ±0.000, ARPDAU farkı +0.011 ±0.000, hayal kırıklığı farkı +0.500 ±0.000; "
                + "komşu hücreler: (0.1; 0) Ö/Ö, (0; 0.25) Ö/Ö; kırılgan (§5): komşu hücrelerin hiçbirinde Çatışma yok\n", md, "köşe: 2 komşu");
            StringAssert.Contains("b_near = 0.1, g = 0.25: gelir/tutma önde, tatmin geride; D7 farkı +0.022 ±0.000, ARPDAU farkı +0.022 ±0.000, hayal kırıklığı farkı +0.500 ±0.000; "
                + "komşu hücreler: (0; 0.25) Ö/Ö, (0.2; 0.25) Ö/Ö, (0.1; 0) Ö/Ö, (0.1; 0.5) Ö/G!; komşu Çatışma hücresi: 1\n", md, "iç hücre: 4 komşu, biri Çatışma: kırılgan değil");
            StringAssert.Contains("b_near = 0.1, g = 0.5: gelir/tutma önde, tatmin geride; D7 farkı +0.023 ±0.000, ARPDAU farkı +0.023 ±0.000, hayal kırıklığı farkı +0.500 ±0.000; "
                + "komşu hücreler: (0; 0.5) Ö/Ö, (0.2; 0.5) Ö/Ö, (0.1; 0.25) Ö/G!; komşu Çatışma hücresi: 1\n", md, "kenar: 3 komşu");
        }

        [Test]
        public void Breakpoints_OneSideFullyUncertain_WritesBelirsizForThatSide_AndApproximateValue()
        {
            // ARPDAU farkı: b_near 0'da +100/-... zıplar (ortalama +, belirsiz); 0,1 ve 0,2'de sabit -100 (anlamlı). Kırılma 0,05.
            int[] delta = { 300, -200, 300, -200, 300 };
            CohortResult[] none0 = new CohortResult[5], pol0 = new CohortResult[5];
            for (int r = 0; r < 5; r++)
            {
                int j = FakeRuns.Jitter[r];
                none0[r] = FakeRuns.Result(500 + j, 3000 + j, 40 + j);
                pol0[r] = FakeRuns.Result(520 + j, 3000 + j + delta[r], 35 + j);
            }

            RunSet noisyUp = new RunSet(new[] { "None", "FrustrationGated" }, new[] { none0, pol0 });
            RunSet down = FakeRuns.Pair("FrustrationGated", 500, 520, 3000, 2900, 40, 35);
            CohortStudy s = StudyOf(down.PolicyNames, down, new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { down, down }, { down, down } }),
                new[] { noisyUp, down, down });
            StringAssert.Contains("| b_near · ARPDAU proxy · FrustrationGated - None | ~0.05 | belirsiz | None |", CohortReportWriter.Markdown(s));
            StringAssert.Contains("\nb_near,ARPDAU proxy,FrustrationGated,None,~0.05,belirsiz,None,", CohortReportWriter.BreakpointsCsv(s));
        }

        [Test]
        public void ProtectionSection_SaysSoWhenNothingIsBehind()
        {
            RunSet ahead = FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 20);
            CohortStudy s = StudyOf(ahead.PolicyNames, ahead, new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { ahead, ahead }, { ahead, ahead } }),
                new[] { ahead, ahead, ahead });
            StringAssert.Contains("- **FrustrationGated**: D7 ve ARPDAU proxy bakımından None'un gerisinde ölçülen bölge ve Çatışma hücresi yok.\n", CohortReportWriter.Markdown(s));
        }

        // ---------------------------------------------------------------- E3

        [Test]
        public void HeatMapZoneVerdicts_AreRecomputableFromHeatMapCsv()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            CohortStudy s = SensitivitySweep.RunMvp(table, Small, new IRescuePolicy[] { new NoRescuePolicy(), new FrustrationGatedPolicy(), new FixedExtraMovesPolicy() });
            string csv = CohortReportWriter.HeatMapCsv(s);
            string md = CohortReportWriter.Markdown(s);
            string frustration = CohortMetrics.Name(CohortMetric.FrustrationPer100);

            // (policy, bNear, g) -> metric -> (sign, information)
            Dictionary<string, Dictionary<string, int>> signs = new Dictionary<string, Dictionary<string, int>>();
            Dictionary<string, Dictionary<string, bool>> info = new Dictionary<string, Dictionary<string, bool>>();
            string[] lines = csv.TrimEnd('\n').Split('\n');
            Assert.AreEqual("bNear,g,policy,baseline,metric,diffMean,halfWidth,lower,upper,uncertain,information", lines[1]);
            int frustrationRows = 0, lowerUpperChecked = 0;
            for (int i = 2; i < lines.Length; i++)
            {
                string[] f = lines[i].Split(',');
                string key = f[2] + "|" + f[0] + "|" + f[1];
                if (!signs.ContainsKey(key))
                {
                    signs[key] = new Dictionary<string, int>();
                    info[key] = new Dictionary<string, bool>();
                }

                if (f[6].Length > 0)
                {
                    // cila 1: lower = mean - halfWidth, upper = mean + halfWidth, lower <= upper; uncertain = aralık sıfırı kapsıyor.
                    double mean = double.Parse(f[5], Inv), hw = double.Parse(f[6], Inv), lower = double.Parse(f[7], Inv), upper = double.Parse(f[8], Inv);
                    Assert.AreEqual(mean - hw, lower, 2e-6, "lower: " + lines[i]);
                    Assert.AreEqual(mean + hw, upper, 2e-6, "upper: " + lines[i]);
                    Assert.LessOrEqual(lower, upper, lines[i]);
                    if (Math.Abs(lower) > 1e-6 && Math.Abs(upper) > 1e-6)
                        Assert.AreEqual(lower < 0 && upper > 0 ? "1" : "0", f[9], "uncertain: " + lines[i]);
                    lowerUpperChecked++;
                }

                int sign = f[9] == "1" || f[5].Length == 0 ? 0 : Math.Sign(double.Parse(f[5], Inv));
                signs[key][f[4]] = sign;
                info[key][f[4]] = f[10] == "var";
                if (f[4] == frustration) frustrationRows++;
            }

            Assert.AreEqual(2 * 9, frustrationRows, "hayal kırıklığı farkı her hücre ve politika için CSV'de");
            Assert.Greater(lowerUpperChecked, 50);

            HeatMap h = s.HeatMap;
            int checkedCells = 0;
            for (int p = 1; p < s.PolicyNames.Length; p++)
            {
                string heading = "### 5." + p.ToString(Inv) + ".5 " + s.PolicyNames[p] + " - None: bölge haritası\n";
                int at = md.IndexOf(heading, StringComparison.Ordinal);
                Assert.Greater(at, 0, heading);
                string[] mdLines = md.Substring(at).Split('\n');
                int row = 0;
                for (int li = 0; li < mdLines.Length && row < h.BNearValues.Length; li++)
                {
                    if (!mdLines[li].StartsWith("| ", StringComparison.Ordinal) || mdLines[li].StartsWith("| b_near", StringComparison.Ordinal)) continue;
                    string[] zone = mdLines[li].Trim('|', ' ').Split(new[] { " | " }, StringSplitOptions.None);
                    for (int g = 0; g < h.GValues.Length; g++)
                    {
                        string key = s.PolicyNames[p] + "|" + h.BNearValues[row].ToString("F6", Inv) + "|" + h.GValues[g].ToString("F6", Inv);
                        Dictionary<string, int> sg = signs[key];
                        Dictionary<string, bool> inf = info[key];
                        Assert.AreEqual(Letters(sg, inf, frustration), zone[1 + g], key);
                        checkedCells++;
                    }

                    row++;
                }
            }

            Assert.AreEqual(2 * 9, checkedCells);
        }

        /// <summary>§4 kural 3-5'in bağımsız yeniden hesabı: yalnız CSV'deki anlamlılık ve bilgi sütunlarından.</summary>
        private static string Letters(Dictionary<string, int> sg, Dictionary<string, bool> inf, string frustration)
        {
            bool d7Info = inf["D7"], arInfo = inf["ARPDAU proxy"], frInfo = inf[frustration];
            int s1 = d7Info ? sg["D7"] : 0, s2 = arInfo ? sg["ARPDAU proxy"] : 0;
            string econ;
            if (!d7Info && !arInfo) econ = "-";
            else if (s1 == 0 && s2 == 0) econ = "B";
            else if (s1 >= 0 && s2 >= 0) econ = "Ö";
            else if (s1 <= 0 && s2 <= 0) econ = "G";
            else econ = "K";
            string sat = !frInfo ? "-" : (sg[frustration] == 0 ? "B" : (sg[frustration] < 0 ? "Ö" : "G"));
            bool conflict = (econ == "Ö" && sat == "G") || (econ == "G" && sat == "Ö");
            return econ + "/" + sat + (conflict ? "!" : string.Empty);
        }

        // ---------------------------------------------------------------- E4a: '~' eşiği

        [Test]
        public void MatrixDiff_TildeOnlyWhenIntervalCoversZero_NotAtTwiceTheHalfWidth()
        {
            // D7 farkı (binde): 5, 25, 5, 25, 10 -> ortalama 14, yarı genişlik 12,7: aralık sıfırı dışlar (~ yok), ama 2x yarı genişlik kapsar.
            int[] diffs = { 5, 25, 5, 25, 10 };
            CohortResult[] none = new CohortResult[5], pol = new CohortResult[5];
            for (int r = 0; r < 5; r++)
            {
                int j = FakeRuns.Jitter[r];
                none[r] = FakeRuns.Result(500 + j, 3000 + j, 40 + j);
                pol[r] = FakeRuns.Result(500 + j + diffs[r], 3400 + j, 60 + j);
            }

            RunSet runs = new RunSet(new[] { "None", "FrustrationGated" }, new[] { none, pol });
            string md = CohortReportWriter.Markdown(StudyOf(runs.PolicyNames, runs, new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { runs, runs }, { runs, runs } }), new[] { runs, runs, runs }));
            StringAssert.Contains("| +0.014 ±0.013 | +0.057 ±0.000 | önde | geride | Çatışma |", md);
            StringAssert.DoesNotContain("+0.014 ±0.013~", md);
        }

        // ---------------------------------------------------------------- E4b: matris CSV tamlığı

        [Test]
        public void MatrixCsv_HasEveryPolicyForEveryCellAndMetric()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            CohortStudy s = SensitivitySweep.RunMvp(table, Small, SensitivitySweep.MvpPolicies());
            string[] lines = CohortReportWriter.MatrixCsv(s).TrimEnd('\n').Split('\n');
            int metrics = 8;
            for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
            {
                int count = 0;
                for (int i = 2; i < lines.Length; i++)
                {
                    if (lines[i].Split(',')[2] == s.Matrix.PolicyNames[p]) count++;
                }

                Assert.AreEqual(s.Matrix.Cells.Length * metrics, count, s.Matrix.PolicyNames[p]);
            }

            Assert.AreEqual(2 + s.Matrix.Cells.Length * s.Matrix.PolicyNames.Length * metrics, lines.Length);
        }

        // ---------------------------------------------------------------- cila 1: tamamen belirsiz kırılma satırı

        [Test]
        public void Breakpoints_AllUncertainRange_WritesBelirsiz_NotALeader()
        {
            RunSet noisy = FakeRuns.NoisyPair("FrustrationGated");
            CohortStudy s = StudyOf(noisy.PolicyNames, noisy, new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { noisy, noisy }, { noisy, noisy } }),
                new[] { noisy, noisy, noisy });
            StringAssert.Contains("| b_near · ARPDAU proxy · FrustrationGated - None | yok (işaret değişmedi) | belirsiz | belirsiz | tüm tarama aralığı [0, 0.2] |",
                CohortReportWriter.Markdown(s));
            StringAssert.Contains("b_near,ARPDAU proxy,FrustrationGated,None,,belirsiz,belirsiz,tüm tarama aralığı [0  0.2]\n", CohortReportWriter.BreakpointsCsv(s));
        }
    }
}
