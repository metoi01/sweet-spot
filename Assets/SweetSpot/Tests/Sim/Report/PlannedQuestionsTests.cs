using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using SweetSpot.Core.Levels;
using SweetSpot.Sim.Metrics;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Runner;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Report
{
    /// <summary>"Planlı sorular" bölümü (hypothesis.md S1-S6): yalnız ölçülen değerler, yön ve yargı yok.</summary>
    [TestFixture]
    public sealed class PlannedQuestionsTests
    {
        private static GameRecord Rec(string level, string bot, int preview, long seed, bool won, int remaining)
        {
            return new GameRecord(level, bot, preview, seed, won, 10, won ? 2 : 0, won ? 0 : remaining, 20, -1,
                new[] { won ? 0 : remaining, 0 }, 1, 0, new[] { 0, 0 }, new[] { 0, 0 });
        }

        private static void AddCell(List<GameRecord> records, string level, string bot, int preview, int wins, int games, int lossRemaining)
        {
            for (int i = 0; i < games; i++) records.Add(Rec(level, bot, preview, i, i < wins, lossRemaining));
        }

        // E (easy), N (normal), H (hard); her hücre N = 100.
        // Greedy P0 kazanma: E 90, N 50, H 70; P2: E 100, N 60, H 30. Random (her iki önizlemede aynı): E 90, N 40, H 40.
        private static List<GameRecord> Data()
        {
            List<GameRecord> records = new List<GameRecord>();
            string[] levels = { "E", "N", "H" };
            int[] greedy0 = { 90, 50, 70 };
            int[] greedy2 = { 100, 60, 30 };
            int[] random = { 90, 40, 40 };
            for (int i = 0; i < 3; i++)
            {
                AddCell(records, levels[i], "random", 0, random[i], 100, 2);
                AddCell(records, levels[i], "random", 2, random[i], 100, 2);
                AddCell(records, levels[i], "greedy", 0, greedy0[i], 100, 2);
                AddCell(records, levels[i], "greedy", 2, greedy2[i], 100, 2);
            }

            return records;
        }

        private static Dictionary<string, LevelTier> Tiers()
        {
            Dictionary<string, LevelTier> tiers = new Dictionary<string, LevelTier>();
            tiers["E"] = LevelTier.Easy;
            tiers["N"] = LevelTier.Normal;
            tiers["H"] = LevelTier.Hard;
            return tiers;
        }

        private static string F(double value)
        {
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string Range(int wins, int games)
        {
            double low;
            double high;
            WilsonInterval.Compute(wins, games, out low, out high);
            return "[" + F(low) + ", " + F(high) + "]";
        }

        private static bool Overlap(int winsA, int winsB, int games)
        {
            double lowA;
            double highA;
            double lowB;
            double highB;
            WilsonInterval.Compute(winsA, games, out lowA, out highA);
            WilsonInterval.Compute(winsB, games, out lowB, out highB);
            return highA >= lowB && highB >= lowA;
        }

        private static string Section(string md)
        {
            int start = md.IndexOf("## Planlı sorular", StringComparison.Ordinal);
            int end = md.IndexOf("## Tanımlar ve sınırlar", StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "Planlı sorular bölümü var");
            Assert.Greater(end, start, "bölüm Tanımlar'dan önce biter");
            return md.Substring(start, end - start);
        }

        [Test]
        public void SectionExistsWithAllSixQuestionsInOrder()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            int last = -1;
            foreach (string title in new[] { "### S1.", "### S2.", "### S3.", "### S4.", "### S5 ve S6." })
            {
                int index = section.IndexOf(title, StringComparison.Ordinal);
                Assert.Greater(index, last, title);
                last = index;
            }
        }

        [Test]
        public void S1ListsGreedyPreviewTwoMinusZeroPerLevelWithOverlapFlag()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            string expectedE = "| E | 0.900 | " + Range(90, 100) + " | 1.000 | " + Range(100, 100) + " | 0.100 | " + (Overlap(90, 100, 100) ? "evet" : "hayır") + " |";
            string expectedN = "| N | 0.500 | " + Range(50, 100) + " | 0.600 | " + Range(60, 100) + " | 0.100 | " + (Overlap(50, 60, 100) ? "evet" : "hayır") + " |";
            string expectedH = "| H | 0.700 | " + Range(70, 100) + " | 0.300 | " + Range(30, 100) + " | -0.400 | " + (Overlap(70, 30, 100) ? "evet" : "hayır") + " |";
            StringAssert.Contains(expectedE, section);
            StringAssert.Contains(expectedN, section);
            StringAssert.Contains(expectedH, section);
            Assert.IsFalse(Overlap(70, 30, 100), "kurgu: H için aralıklar örtüşmüyor");
            Assert.IsTrue(Overlap(50, 60, 100), "kurgu: N için aralıklar örtüşüyor");
        }

        [Test]
        public void S1RandomControlCountsIdenticalAndDifferingRecords()
        {
            string same = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            StringAssert.Contains("karşılaştırılan oyun 300, kayıtları farklı olan oyun 0", same);

            List<GameRecord> records = Data();
            for (int i = 0; i < records.Count; i++)
            {
                GameRecord r = records[i];
                if (r.Level == "E" && r.Bot == "random" && r.Preview == 2 && r.Seed == 0)
                    records[i] = Rec("E", "random", 2, 0, !r.Won, 2);
            }

            StringAssert.Contains("karşılaştırılan oyun 300, kayıtları farklı olan oyun 1", Section(MarkdownReportWriter.Write(records, Tiers())));
        }

        [Test]
        public void S1SaysSoWhenPreviewsAreMissing()
        {
            List<GameRecord> only = new List<GameRecord>();
            AddCell(only, "E", "greedy", 2, 50, 100, 2);
            string section = Section(MarkdownReportWriter.Write(only, Tiers()));
            StringAssert.Contains("S1 hesaplanamadı", section);
            StringAssert.Contains("Random kontrolü: Random için önizleme 0 ve 2 kayıtları birlikte yok", section);
        }

        [Test]
        public void S2AddsTheCloseAndOverlapColumns()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            StringAssert.Contains("| E | 0 | 0.900 | 0.900 | 0.000 | evet | evet |", section);
            string e2 = "| E | 2 | 1.000 | 0.900 | 0.100 | hayır | " + (Overlap(100, 90, 100) ? "evet" : "hayır") + " |";
            StringAssert.Contains(e2, section);
            StringAssert.Contains("| H | 2 | 0.300 | 0.400 | -0.100 | hayır |", section);
        }

        [Test]
        public void S3ShowsTierPerLevelGroupMeansAndDivergingPairsAsNumbersOnly()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            StringAssert.Contains("| N | normal | 0.500 | " + Range(50, 100) + " |", section);
            StringAssert.Contains("| E | easy | 1.000 | " + Range(100, 100) + " |", section);
            StringAssert.Contains("| easy | 1 | 0.900 | 0.900 | 0.900 |", section);
            StringAssert.Contains("| hard | 1 | 0.700 | 0.700 | 0.700 |", section);
            // P0: normal (0.5) < hard (0.7) → ortalamalar niyet sırasını korumuyor; P2: koruyor.
            int p2 = section.IndexOf("**Önizleme 2**", StringComparison.Ordinal);
            Assert.Greater(p2, 0);
            string p0Part = section.Substring(0, p2);
            string p2Part = section.Substring(p2);
            StringAssert.Contains("niyet sırasını (easy ≥ normal ≥ hard) koruyor mu: hayır.", p0Part, "önizleme 0 bloğu");
            StringAssert.Contains("niyet sırasını (easy ≥ normal ≥ hard) koruyor mu: evet.", p2Part, "önizleme 2 bloğu");
            StringAssert.Contains("ayrıştığı seviye çiftleri (niyette A, B'den kolay; ölçülen kazanma oranı A < B): 1 / 3 çift.", section);
            StringAssert.Contains("| N | normal | 0.500 | H | hard | 0.700 |", section);
            StringAssert.Contains("ölçülen kazanma oranı A < B): 0 / 3 çift.", section);
        }

        [Test]
        public void S3EqualWinRatesBetweenTiersAreNotDivergingPairs()
        {
            List<GameRecord> records = new List<GameRecord>();
            AddCell(records, "E", "greedy", 2, 50, 100, 2);
            AddCell(records, "N", "greedy", 2, 50, 100, 2);
            AddCell(records, "H", "greedy", 2, 20, 100, 2);
            string section = Section(MarkdownReportWriter.Write(records, Tiers()));
            StringAssert.Contains("A < B): 0 / 3 çift.", section, "E=N eşit, H daha düşük: ayrışan yok");
        }

        [Test]
        public void S4OwnThresholdIsStrictlyBelowZeroPointFour()
        {
            // 0,350 ve 0,390 sayılır; tam 0,400 sayılmaz (hipotez: "tam 0,4 ise sayılmaz"); 0,450 eşiğin üstündedir, sayılmaz.
            List<GameRecord> records = new List<GameRecord>();
            AddCell(records, "P", "greedy", 2, 35, 100, 2);
            AddCell(records, "Q", "greedy", 2, 39, 100, 2);
            AddCell(records, "R", "greedy", 2, 40, 100, 2);
            AddCell(records, "S", "greedy", 2, 45, 100, 2);
            string section = Section(MarkdownReportWriter.Write(records, Tiers()));
            StringAssert.Contains("| 2 | P, Q | 1 |", section, "yalnız P (0,35) ve Q (0,39); ardışık çift P-Q");
        }

        [Test]
        public void S3GroupRangeColumnsGiveMeanMinAndMaxAndTheMethodIsStated()
        {
            List<GameRecord> records = new List<GameRecord>();
            AddCell(records, "E1", "greedy", 2, 90, 100, 2);
            AddCell(records, "E2", "greedy", 2, 70, 100, 2);
            AddCell(records, "H1", "greedy", 2, 30, 100, 2);
            Dictionary<string, LevelTier> tiers = new Dictionary<string, LevelTier>();
            tiers["E1"] = LevelTier.Easy;
            tiers["E2"] = LevelTier.Easy;
            tiers["H1"] = LevelTier.Hard;
            string section = Section(MarkdownReportWriter.Write(records, tiers));
            StringAssert.Contains("| easy | 2 | 0.800 | 0.700 | 0.900 |", section);
            StringAssert.Contains("| hard | 1 | 0.300 | 0.300 | 0.300 |", section);
            StringAssert.Contains("Hipotezdeki \"grup aralığı\" yerine: her grup için seviye başına Wilson aralıkları yukarıdaki tabloda verilir", section);
            StringAssert.Contains("Hipotezdeki \"listelenir\" ifadesi", section);
            StringAssert.Contains("\"ayrıştığı seviye çiftleri\" tablosuna çevrilmiştir", section);
        }

        [Test]
        public void S3WithoutTiersSaysSo()
        {
            StringAssert.Contains("Niyet (tier) bilgisi verilmedi", Section(MarkdownReportWriter.Write(Data())));
        }

        [Test]
        public void S4ListsLowLevelsAndPairCountsPerPreview()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            StringAssert.Contains("| 0 | yok | 0 |", section);
            StringAssert.Contains("| 2 | H | 0 |", section);
        }

        [Test]
        public void S5S6GivesCountsAndRates()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            StringAssert.Contains("| H | greedy | 2 | 70 | 70 | 0.700 | 1.000 | 0 | 0.000 |", section);
            StringAssert.Contains("| E | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |", section);
        }

        [Test]
        public void EveryTableIsIntroducedByTheSimulationDisclaimerAndNoValueJudgementWordsAppear()
        {
            string section = Section(MarkdownReportWriter.Write(Data(), Tiers()));
            int tables = 0;
            foreach (string line in section.Split('\n'))
            {
                if (line.StartsWith("|---", StringComparison.Ordinal)) tables++;
            }

            int disclaimers = 0;
            int at = 0;
            while ((at = section.IndexOf(MarkdownReportWriter.Disclaimer, at, StringComparison.Ordinal)) >= 0)
            {
                disclaimers++;
                at += MarkdownReportWriter.Disclaimer.Length;
            }

            Assert.GreaterOrEqual(tables, 6);
            Assert.GreaterOrEqual(disclaimers, tables, "her tablonun başında ibare var");
            foreach (string forbidden in new[] { "yanlış", "hatalı ayar", "uyumsuz", "uyumlu", "çatış", "uyuşm", "ayarlanmalı", "düzeltilmeli", "iyi ", "kötü" })
                Assert.IsFalse(section.Contains(forbidden), "değer yargısı sözcüğü: " + forbidden);
        }

        [Test]
        public void SectionIsCultureIndependent()
        {
            string expected = MarkdownReportWriter.Write(Data(), Tiers());
            foreach (CultureInfo culture in new[] { new CultureInfo("tr-TR"), CultureScope.Hostile() })
            {
                using (new CultureScope(culture))
                {
                    Assert.AreEqual(expected, MarkdownReportWriter.Write(Data(), Tiers()), culture.Name);
                }
            }
        }
    }

    [TestFixture]
    public sealed class CsvReportReaderTests
    {
        private static GameRecord Lost()
        {
            return new GameRecord("03", "greedy", 2, 17, false, 20, 0, 2, 18, 2, new[] { 2, 1, 0, 0 }, 3, 1, new[] { 0, 2, 2, 3 }, new[] { 0, 0, 1, 1 });
        }

        private static GameRecord Unwinnable()
        {
            return new GameRecord("a,\"b\"", "random", 0, 5, false, 10, 0, 7, 24, -1, new[] { 7, 6, 6 }, 2, 0, new[] { 0, 1, 2 }, new[] { 0, 0, 0 });
        }

        [Test]
        public void ReadingWhatTheWriterWroteGivesTheSameCsvBack()
        {
            string csv = CsvReportWriter.Write(new[] { Lost(), Unwinnable() });
            List<GameRecord> records = CsvReportReader.Read(csv);
            Assert.AreEqual(2, records.Count);
            Assert.AreEqual("a,\"b\"", records[1].Level, "tırnaklı alan geri çözülür");
            Assert.AreEqual(-1, records[1].MinExtraMovesToWin);
            Assert.AreEqual(csv, CsvReportWriter.Write(records));
        }

        [Test]
        public void RegeneratedSummaryEqualsTheSummaryFromTheOriginalRecords()
        {
            List<GameRecord> original = new List<GameRecord> { Lost(), Unwinnable() };
            List<GameRecord> reread = CsvReportReader.Read(CsvReportWriter.Write(original));
            Assert.AreEqual(MarkdownReportWriter.Write(original), MarkdownReportWriter.Write(reread));
        }

        [Test]
        public void ReadsRegardlessOfCulture()
        {
            string csv = CsvReportWriter.Write(new[] { Lost(), Unwinnable() });
            using (new CultureScope(CultureScope.Hostile()))
            {
                Assert.AreEqual(csv, CsvReportWriter.Write(CsvReportReader.Read(csv)));
            }
        }

        [Test]
        public void BadInputFailsWithLineNumbers()
        {
            string header = CsvReportWriter.Header;
            InvalidDataException ex = Assert.Throws<InvalidDataException>(() => CsvReportReader.Read("level,bot\n"));
            StringAssert.StartsWith("satır 1:", ex.Message);
            ex = Assert.Throws<InvalidDataException>(() => CsvReportReader.Read(header + "\na,random,0\n"));
            StringAssert.StartsWith("satır 2:", ex.Message);
            string row = CsvReportWriter.FormatRow(Lost());
            ex = Assert.Throws<InvalidDataException>(() => CsvReportReader.Read(header + "\n" + row + "\n" + row.Replace(",0,20,", ",2,20,") + "\n"));
            StringAssert.StartsWith("satır 3:", ex.Message);
            ex = Assert.Throws<InvalidDataException>(() => CsvReportReader.Read(header + "\n" + row.Replace("03,greedy,2,17,0", "03,greedy,abc,17,0") + "\n"));
            StringAssert.StartsWith("satır 2:", ex.Message);
        }

        [Test]
        public void EmptyBodyGivesNoRecordsAndToleratesTrailingBlankLines()
        {
            Assert.AreEqual(0, CsvReportReader.Read(CsvReportWriter.Header + "\n").Count);
            Assert.AreEqual(1, CsvReportReader.Read(CsvReportWriter.Write(new[] { Lost() }) + "\n").Count);
        }
    }
}
