using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Runner;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Report
{
    [TestFixture]
    public sealed class CsvReportWriterTests
    {
        // Tasarım belgesi §5'teki ham şema (paketler arası sözleşme): sütun adları ve SIRASI birebir.
        private const string ContractHeader =
            "level,bot,preview,seed,won,movesUsed,movesLeft,remainingUnits,totalUnits,minExtraMovesToWin,remainingByExtra,maxCascadeDepth,boostersActivated,maxCascadeDepthByExtra,boostersActivatedByExtra";

        private static GameRecord Lost()
        {
            return new GameRecord("03", "greedy", 2, 17, false, 20, 0, 2, 18, 2, new[] { 2, 1, 0, 0 }, 3, 1, new[] { 0, 2, 2, 3 }, new[] { 0, 0, 1, 1 });
        }

        private static GameRecord Unwinnable()
        {
            return new GameRecord("a", "random", 0, 5, false, 10, 0, 7, 24, -1, new[] { 7, 6, 6 }, 2, 0, new[] { 0, 1, 2 }, new[] { 0, 0, 0 });
        }

        [Test]
        public void HeaderMatchesTheDesignDocumentColumnsAndOrder()
        {
            Assert.AreEqual(ContractHeader, CsvReportWriter.Header);
            Assert.AreEqual(15, CsvReportWriter.Columns.Count);
            string[] fromDocument = ContractHeader.Split(',');
            for (int i = 0; i < fromDocument.Length; i++) Assert.AreEqual(fromDocument[i], CsvReportWriter.Columns[i], "sütun " + i);
        }

        [Test]
        public void RowFollowsTheColumnOrderAndEncodings()
        {
            Assert.AreEqual("03,greedy,2,17,0,20,0,2,18,2,2;1;0;0,3,1,0;2;2;3,0;0;1;1", CsvReportWriter.FormatRow(Lost()));
        }

        [Test]
        public void WonIsOneAndNegativeMinExtraIsWrittenWithAnAsciiMinus()
        {
            GameRecord won = new GameRecord("a", "random", 0, 1, true, 4, 6, 0, 24, 0, new[] { 0, 0 }, 1, 0, new[] { 0, 0 }, new[] { 0, 0 });
            Assert.AreEqual("a,random,0,1,1,4,6,0,24,0,0;0,1,0,0;0,0;0", CsvReportWriter.FormatRow(won));
            Assert.AreEqual("a,random,0,5,0,10,0,7,24,-1,7;6;6,2,0,0;1;2,0;0;0", CsvReportWriter.FormatRow(Unwinnable()));
        }

        [Test]
        public void WriteIsHeaderThenOneLinePerRecordWithUnixLineEndings()
        {
            string csv = CsvReportWriter.Write(new[] { Lost(), Unwinnable() });
            Assert.AreEqual(ContractHeader + "\n" + CsvReportWriter.FormatRow(Lost()) + "\n" + CsvReportWriter.FormatRow(Unwinnable()) + "\n", csv);
            Assert.IsFalse(csv.Contains("\r"));
            Assert.AreEqual(ContractHeader + "\n", CsvReportWriter.Write(new List<GameRecord>()));
        }

        [Test]
        public void FieldsWithCommasOrQuotesAreQuoted()
        {
            GameRecord odd = new GameRecord("a,\"b\"", "random", 0, 1, true, 1, 1, 0, 1, 0, new[] { 0 }, 1, 0, new[] { 0 }, new[] { 0 });
            Assert.IsTrue(CsvReportWriter.FormatRow(odd).StartsWith("\"a,\"\"b\"\"\",random,", StringComparison.Ordinal));
        }

        [Test]
        public void CsvIsTheSameUnderTurkishAndHostileCultures()
        {
            string expected = CsvReportWriter.Write(new[] { Lost(), Unwinnable() });
            foreach (System.Globalization.CultureInfo culture in new[] { new System.Globalization.CultureInfo("tr-TR"), CultureScope.Hostile() })
            {
                using (new CultureScope(culture))
                {
                    Assert.AreEqual(expected, CsvReportWriter.Write(new[] { Lost(), Unwinnable() }), culture.Name);
                }
            }
        }

        [Test]
        public void HostileCultureReallyChangesNumberFormatting()
        {
            // Kontrol: bu kültürde kültüre duyarlı yazım farklı çıkar; yoksa yukarıdaki kültür testi bir şey ölçmez.
            using (new CultureScope(CultureScope.Hostile()))
            {
                Assert.AreEqual("~1", (-1).ToString());
                Assert.AreEqual("0,500", 0.5.ToString("F3"));
            }
        }
    }

    [TestFixture]
    public sealed class MarkdownReportWriterTests
    {
        private static GameRecord Rec(string level, string bot, int preview, long seed, bool won, int movesLeft, int remaining, int minExtra)
        {
            return new GameRecord(level, bot, preview, seed, won, 10 - movesLeft, movesLeft, remaining, 20, minExtra,
                new[] { remaining, 0 }, 1, 0, new[] { 0, 0 }, new[] { 0, 0 });
        }

        private static void AddCell(List<GameRecord> records, string level, string bot, int preview, int wins, int games, int lossRemaining)
        {
            for (int i = 0; i < games; i++)
            {
                bool won = i < wins;
                records.Add(Rec(level, bot, preview, i, won, won ? 2 : 0, won ? 0 : lossRemaining, -1));
            }
        }

        private static List<GameRecord> Sample()
        {
            List<GameRecord> records = new List<GameRecord>();
            AddCell(records, "L1", "random", 2, 1, 10, 9);
            AddCell(records, "L1", "greedy", 2, 3, 10, 2);
            AddCell(records, "L2", "random", 2, 10, 10, 0);
            AddCell(records, "L2", "greedy", 2, 3, 10, 8);
            return records;
        }

        [Test]
        public void StartsWithTheSimulationDisclaimer()
        {
            string md = MarkdownReportWriter.Write(Sample());
            Assert.IsTrue(md.StartsWith("Simüle edilmiştir; gerçek oyuncu verisi değildir.\n", StringComparison.Ordinal));
            Assert.AreEqual("Simüle edilmiştir; gerçek oyuncu verisi değildir.", MarkdownReportWriter.Disclaimer);
        }

        [Test]
        public void ContainsTheMetricTablesWithHandComputedNumbers()
        {
            string md = MarkdownReportWriter.Write(Sample());
            foreach (string heading in new[] { "## Kapsam", "## Seviye x bot x önizleme", "## Beceri duyarlılığı", "## Ritim raporu", "## Kayıp uzaklık histogramı", "## Tanımlar ve sınırlar" })
                Assert.IsTrue(md.Contains(heading + "\n"), heading);
            Assert.IsTrue(md.Contains("| L1 | greedy | 2 | 10 | 0.300 | [0.108, 0.603] |"), "kazanma 0,3 ve Wilson aralığı");
            Assert.IsTrue(md.Contains("| L1 | 2 | 0.300 | 0.100 | 0.200 |"), "beceri duyarlılığı = 0,3 − 0,1");
            Assert.IsTrue(md.Contains("| 2 | L1 | L2 | 0.300 | 0.300 |"), "ritim: iki seviye de < 0,4");
            Assert.IsTrue(md.Contains("tohumlar 0 .. 9"));
            Assert.IsTrue(md.Contains("çoklu karşılaştırma için düzeltilmemiştir"));
        }

        [Test]
        public void RatesWithoutADenominatorAreShownAsADash()
        {
            string md = MarkdownReportWriter.Write(Sample());
            // L2 random: hiç kayıp yok → "kıl payı / kayıp" ve "telafi sonrası kazanma" tanımsız.
            Assert.IsTrue(md.Contains("| L2 | random | 2 | 10 | 1.000 | [0.722, 1.000] | 2.000 | 1.000 | 0.000 | — | — |"));
        }

        [Test]
        public void ReportIsCultureIndependentAndHasNoTimingOrWindowsLineEndings()
        {
            string expected = MarkdownReportWriter.Write(Sample());
            Assert.IsFalse(expected.Contains("\r"));
            Assert.IsTrue(expected.EndsWith("\n", StringComparison.Ordinal));
            foreach (System.Globalization.CultureInfo culture in new[] { new System.Globalization.CultureInfo("tr-TR"), CultureScope.Hostile() })
            {
                using (new CultureScope(culture))
                {
                    Assert.AreEqual(expected, MarkdownReportWriter.Write(Sample()), culture.Name);
                }
            }
        }

        [Test]
        public void MainTableHasOneRowPerCellIncludingTheLastOne()
        {
            string md = MarkdownReportWriter.Write(Sample());
            int start = md.IndexOf("## Seviye x bot x önizleme\n", StringComparison.Ordinal);
            int end = md.IndexOf("\n## ", start + 5, StringComparison.Ordinal);
            string section = md.Substring(start, end - start);
            int rows = 0;
            foreach (string line in section.Split('\n'))
            {
                if (line.StartsWith("| L", StringComparison.Ordinal)) rows++;
            }

            Assert.AreEqual(4, rows, "hücre sayısı = L1/L2 × random/greedy = 4 satır");
            Assert.IsTrue(section.Contains("| L2 | greedy | 2 | 10 | 0.300 |"), "son hücrenin satırı");
        }

        [Test]
        public void WithoutBothBotsTheSkillTableSaysSo()
        {
            List<GameRecord> only = new List<GameRecord>();
            AddCell(only, "L1", "greedy", 2, 5, 10, 4);
            string md = MarkdownReportWriter.Write(only);
            Assert.IsTrue(md.Contains("beceri duyarlılığı hesaplanamadı"));
        }

        [Test]
        public void IsDeterministicForTheSameInput()
        {
            Assert.AreEqual(MarkdownReportWriter.Write(Sample()), MarkdownReportWriter.Write(Sample()));
        }
    }
}
