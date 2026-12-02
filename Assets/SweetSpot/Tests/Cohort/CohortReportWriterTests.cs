using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    public sealed class CohortReportWriterTests
    {
        private static readonly CohortScale Small = new CohortScale(60, 10, 3, 3, 99UL, 2);
        private CohortStudy study;

        [OneTimeSetUp]
        public void BuildStudy()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            IRescuePolicy[] policies = { new NoRescuePolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy() };
            study = SensitivitySweep.RunMvp(table, Small, policies);
        }

        /// <summary>Elle kurulmuş çalışma: matriste tek hücre, iki politika; conflict = true ise gelir önde / tatmin geride.</summary>
        private static CohortStudy Fabricated(bool conflict)
        {
            RunSet runs = conflict
                ? FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 60)
                : FakeRuns.Pair("FrustrationGated", 500, 580, 3000, 3400, 40, 20);
            string[] names = { "None", "FrustrationGated" };
            PolicyVerdict[] verdicts = { ConflictMarker.Evaluate(runs, 0, 0), ConflictMarker.Evaluate(runs, 1, 0) };
            MatrixCell cell = new MatrixCell(CohortParams.MidProfile, CohortParams.MidScenario, CohortParams.Default(), runs, verdicts);
            ComparisonMatrix matrix = new ComparisonMatrix(names, new[] { cell });
            HeatMap heat = new HeatMap(new[] { 0.0, 0.2 }, new[] { 0.0, 0.5 }, new[,] { { runs, runs }, { runs, runs } });
            AxisSweep axis = new AxisSweep(CohortParam.BNear, new[] { 0.0, 0.1, 0.2 }, new[] { runs, runs, runs });
            RhythmReport rhythm = new RhythmReport(new List<string>(), new List<string>(), 0);
            return new CohortStudy(CohortParams.Default(), Small, CohortParams.MidProfile, names, new[] { axis }, heat, matrix, rhythm, 0, 0, 0, 0);
        }

        [Test]
        public void Markdown_StartsWithTitleAndDisclaimer()
        {
            string md = CohortReportWriter.Markdown(study);
            string[] lines = md.Split('\n');
            Assert.AreEqual("Simüle; gerçek oyuncu verisi değildir.", lines[0], "her çıktı bu cümleyle başlar");
            StringAssert.StartsWith("# ", lines[2]);
            Assert.AreEqual("*Simüle edilmiştir; gerçek oyuncu verisi değildir.*", lines[4]);
        }

        [Test]
        public void EveryTable_IsPrecededByTheSimulatedNote_UnderItsHeading()
        {
            foreach (CohortStudy s in new[] { study, Fabricated(true), Fabricated(false) })
            {
                string[] lines = CohortReportWriter.Markdown(s).Split('\n');
                bool noteSeen = false;
                int tables = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.StartsWith("#", StringComparison.Ordinal)) noteSeen = false;
                    if (line == "*" + CohortReportWriter.TableNote + "*") noteSeen = true;
                    bool tableStart = line.StartsWith("| ", StringComparison.Ordinal) && (i == 0 || !lines[i - 1].StartsWith("|", StringComparison.Ordinal));
                    if (tableStart)
                    {
                        tables++;
                        Assert.IsTrue(noteSeen, "tablo başlığında 'Simüle; gerçek oyuncu verisi değildir.' yok: satır " + (i + 1).ToString(CultureInfo.InvariantCulture));
                    }
                }

                Assert.Greater(tables, 5);
            }
        }

        [Test]
        public void Language_NoRealDataClaims_NoSingleNumberRevenueClaims()
        {
            string md = CohortReportWriter.Markdown(study) + CohortReportWriter.Markdown(Fabricated(true));
            string[] banned = { "artar", "artırır", "kanıtlar", "kanıtlandı", "garanti", "gelir %", "% gelir", "gerçek gelir", "NaN", "Infinity", "∞" };
            for (int i = 0; i < banned.Length; i++) StringAssert.DoesNotContain(banned[i], md, "yasak ifade: " + banned[i]);

            const string phrase = "gerçek oyuncu verisi";
            int index = 0;
            int found = 0;
            while ((index = md.IndexOf(phrase, index, StringComparison.Ordinal)) >= 0)
            {
                found++;
                string tail = md.Substring(index + phrase.Length, " değildir".Length);
                Assert.AreEqual(" değildir", tail, "'gerçek oyuncu verisi' yalnız 'değildir' bağlamında geçebilir");
                index += phrase.Length;
            }

            Assert.Greater(found, 5);
        }

        [Test]
        public void Markdown_ListsParametersWithRangesAndTheScenarios()
        {
            string md = CohortReportWriter.Markdown(study);
            StringAssert.Contains("| q0 | kayıp sonrası taban ayrılma | 0.01 - 0.15 | 0.08 | 0.08 |", md);
            StringAssert.Contains("| b_near | kıl payı kayıpta ücretli devam alma | 0 - 0.2 | 0.1 | 0.1 |", md);
            StringAssert.Contains("| A | günlük deneme | 3 - 15 | 9 | 9 |", md);
            StringAssert.Contains("| telafiye kötümser | 0.16 | 0.05 |", md);
            StringAssert.Contains("| telafiye iyimser | 0.04 | 0.45 |", md);
            StringAssert.Contains("ücretli devam = 1 birim", md);
        }

        [Test]
        public void Markdown_BreakpointTableHasTheSpecifiedColumns()
        {
            string md = CohortReportWriter.Markdown(study);
            StringAssert.Contains("| parametre | kırılma değeri | altında önde | üstünde önde | belirsiz bölge |", md);
            StringAssert.Contains("b_near · D7 · FrustrationGated - None", md);
            StringAssert.Contains("q0 · ARPDAU proxy · RewardedAd - FrustrationGated", md);
        }

        [Test]
        public void Markdown_MatrixShowsRevenueRetentionAndSatisfactionSeparately_NoCompositeScore()
        {
            string md = CohortReportWriter.Markdown(study);
            StringAssert.Contains("| politika | D1 | D3 | D7 | ARPDAU proxy | hayal kırıklığı sıklığı (100 denemede) | kurtarma anı oranı | kutlama anı (deneme başına) | akış seviyesi oranı | fark D7 | fark ARPDAU | gelir/tutma | tatmin | Çatışma |", md);
            StringAssert.DoesNotContain("bileşik skor:", md.ToLowerInvariant());
            StringAssert.DoesNotContain("toplam skor", md.ToLowerInvariant());
        }

        [Test]
        public void Markdown_ListsConflict_WhenEconomicAheadAndSatisfactionBehind()
        {
            string md = CohortReportWriter.Markdown(Fabricated(true));
            StringAssert.Contains("- **Çatışma**: Orta / orta / FrustrationGated: gelir/tutma önde, tatmin geride", md);
            StringAssert.Contains("| Orta / orta | FrustrationGated | önde | geride | Çatışma |", md);
            StringAssert.Contains("Ö/G!", md, "ısı haritası bölge hücresi Çatışma işaretli");
            StringAssert.Contains("Toplam: ısı haritasında 4, matriste 1 Çatışma hücresi.", md);
        }

        [Test]
        public void Markdown_SaysNoConflict_WhenAgree()
        {
            string md = CohortReportWriter.Markdown(Fabricated(false));
            StringAssert.Contains("Bu koşuda ısı haritasında Çatışma hücresi yok.", md);
            StringAssert.Contains("Bu koşuda matriste Çatışma hücresi yok.", md);
            StringAssert.Contains("Toplam: ısı haritasında 0, matriste 0 Çatışma hücresi.", md);
            StringAssert.DoesNotContain("**Çatışma**", md);
            StringAssert.Contains("| Orta / orta | FrustrationGated | önde | önde | - |", md);
        }

        [Test]
        public void Markdown_WatchlistReportsTheThreeKnownTensions_BoosterAsNotModelled()
        {
            string md = CohortReportWriter.Markdown(study);
            StringAssert.Contains("### 7.1 Ücretsiz telafi x ücretli devam dönüşümü", md);
            StringAssert.Contains("### 7.2 Reklam telafisi x hayal kırıklığı sıklığı", md);
            StringAssert.Contains("### 7.3 2 kayıp sonrası booster teklifi", md);
            StringAssert.Contains("Modellenmedi", md);
        }

        [Test]
        public void Markdown_SummaryComesBeforeDetails_ConflictsBeforeLeaders()
        {
            string md = CohortReportWriter.Markdown(Fabricated(true));
            int conflicts = md.IndexOf("### 1.1 Çatışmalar", StringComparison.Ordinal);
            int leaders = md.IndexOf("### 1.3 Politikaların None'a göre durumu", StringComparison.Ordinal);
            int matrix = md.IndexOf("## 3. Karşılaştırma matrisi", StringComparison.Ordinal);
            Assert.Greater(conflicts, 0);
            Assert.Greater(leaders, conflicts, "özet önce çatışmaları sonra önde olan politikaları yazar (§11.3)");
            Assert.Greater(matrix, leaders);
        }

        [Test]
        public void SkeletonAdaptive_IsNotedAsIdenticalToNone()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            IRescuePolicy[] policies = { new NoRescuePolicy(), new FrustrationGatedPolicy(), new StubPolicy("Adaptive", c => RescueOffer.Decline("test")) };
            string md = CohortReportWriter.Markdown(SensitivitySweep.RunMvp(table, Small, policies));
            StringAssert.Contains("Adaptive politikası bu koşuda None ile aynı sayaçları verdi", md);
            StringAssert.Contains("Adaptive (bu koşuda None ile aynı sayaçları verdi)", md);
            StringAssert.DoesNotContain("iskelet", md, "None ile aynılık veriden saptanır; gövde hakkında sabit cümle yok");
            StringAssert.DoesNotContain("Adaptive politikası bu koşuda None ile aynı sayaçları verdi", CohortReportWriter.Markdown(study), "Adaptive listede yoksa not yok");
        }

        [Test]
        public void RealAdaptive_IsNotNotedAsIdenticalToNone()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(3, 25, 1));
            IRescuePolicy[] policies = { new NoRescuePolicy(), new FrustrationGatedPolicy(), new AdaptiveRescuePolicy() };
            string md = CohortReportWriter.Markdown(SensitivitySweep.RunMvp(table, Small, policies));
            StringAssert.DoesNotContain("Adaptive politikası bu koşuda None ile aynı sayaçları verdi", md, "farklı davranan Adaptive için not yok");
            StringAssert.Contains("Adaptive (asıl öneri; ölçüt kontrolü §1.6)", md);
            StringAssert.DoesNotContain("iskelet", md);
        }

        [Test]
        public void Csv_ShapesAndRowCounts()
        {
            string sweep = CohortReportWriter.SweepCsv(study);
            string heat = CohortReportWriter.HeatMapCsv(study);
            string matrix = CohortReportWriter.MatrixCsv(study);
            string bp = CohortReportWriter.BreakpointsCsv(study);
            string survival = CohortReportWriter.SurvivalCsv(study);
            // Her CSV: 1 yorum satırı + 1 başlık + veri.
            Assert.AreEqual(2 + 3 * 3 * 3 * 3, Lines(sweep).Length, "3 eksen x 3 nokta x 3 politika x 3 tekrar");
            Assert.AreEqual(2 + 2 * 4 * 9, Lines(heat).Length, "2 politika x 4 ölçüt (D7, ARPDAU, hayal kırıklığı, devam dönüşümü) x 9 hücre");
            Assert.AreEqual(2 + 3 * 3 * 8, Lines(matrix).Length, "3 hücre x 3 politika x 8 ölçüt");
            Assert.GreaterOrEqual(Lines(bp).Length, 2 + 3 * 3 * 2, "3 eksen x 3 çift x 2 ölçüt (en az; çoklu kırılma ek satır)");
            Assert.AreEqual(2 + 3 * 3 * 11, Lines(survival).Length, "3 hücre x 3 politika x gün 0..10");
            foreach (string csv in new[] { sweep, heat, matrix, bp, survival }) AssertConsistentColumns(csv);
        }

        [Test]
        public void Csv_HeadersMatchSpec()
        {
            string c = CohortReportWriter.CsvComment + "\n";
            StringAssert.StartsWith(c + "axis,value,policy,repeat,players,days,attempts,d1,d3,d7,arpdau,", CohortReportWriter.SweepCsv(study));
            StringAssert.StartsWith(c + "parameter,metric,policyA,policyB,breakpoint,belowLeader,aboveLeader,uncertain\n", CohortReportWriter.BreakpointsCsv(study));
            StringAssert.StartsWith(c + "bNear,g,policy,baseline,metric,diffMean,", CohortReportWriter.HeatMapCsv(study));
            StringAssert.StartsWith(c + "profile,scenario,policy,metric,mean,halfWidth,", CohortReportWriter.MatrixCsv(study));
            StringAssert.StartsWith(c + "profile,scenario,policy,day,retentionMean,halfWidth\n", CohortReportWriter.SurvivalCsv(study));
        }

        [Test]
        public void Outputs_AreByteIdenticalUnderTurkishCulture()
        {
            string[] invariant = AllOutputs(study);
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("0,5", 0.5.ToString(), "ön koşul: tr-TR ondalık ayırıcısı virgül olmalı");
                string[] turkish = AllOutputs(study);
                for (int i = 0; i < invariant.Length; i++)
                {
                    Assert.AreEqual(invariant[i], turkish[i], "çıktı " + i.ToString(CultureInfo.InvariantCulture));
                    CollectionAssert.AreEqual(CohortReportWriter.Utf8(invariant[i]), CohortReportWriter.Utf8(turkish[i]));
                }
            }
        }

        [Test]
        public void Outputs_AreAPureFunctionOfTheStudy()
        {
            string[] a = AllOutputs(study);
            string[] b = AllOutputs(study);
            for (int i = 0; i < a.Length; i++) Assert.AreEqual(a[i], b[i]);
        }

        [Test]
        public void Utf8_HasNoBom_AndEncodesTurkishLetters()
        {
            byte[] bytes = CohortReportWriter.Utf8("Çatışma");
            Assert.AreNotEqual(0xEF, bytes[0], "BOM yok");
            Assert.AreEqual(new byte[] { 0xC3, 0x87, 0x61, 0x74, 0xC4, 0xB1, 0xC5, 0x9F, 0x6D, 0x61 }, bytes);
        }

        [Test]
        public void Outputs_UseOnlyLineFeedNewlines()
        {
            foreach (string text in AllOutputs(study)) StringAssert.DoesNotContain("\r", text);
        }

        private static string[] AllOutputs(CohortStudy s)
        {
            return new[]
            {
                CohortReportWriter.Markdown(s), CohortReportWriter.SweepCsv(s), CohortReportWriter.BreakpointsCsv(s),
                CohortReportWriter.HeatMapCsv(s), CohortReportWriter.MatrixCsv(s), CohortReportWriter.SurvivalCsv(s)
            };
        }

        private static string[] Lines(string csv)
        {
            return csv.TrimEnd('\n').Split('\n');
        }

        private static void AssertConsistentColumns(string csv)
        {
            string[] lines = Lines(csv);
            Assert.AreEqual(CohortReportWriter.CsvComment, lines[0], "ilk satır yorum");
            int expected = CountCommas(lines[1]);
            for (int i = 2; i < lines.Length; i++)
                Assert.AreEqual(expected, CountCommas(lines[i]), "sütun sayısı tutarsız (ondalık virgül?): " + lines[i]);
        }

        private static int CountCommas(string line)
        {
            int count = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == ',') count++;
            }

            return count;
        }
    }
}
