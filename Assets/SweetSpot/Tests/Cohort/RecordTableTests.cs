using System;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace SweetSpot.Cohort.Tests
{
    public sealed class RecordTableTests
    {
        private static string FixturePath(string name)
        {
            return Path.Combine(Application.dataPath, "SweetSpot", "Tests", "Cohort", "Fixtures", name);
        }

        private static RecordTable LoadHand()
        {
            return RecordTable.Parse(File.ReadAllText(FixturePath("hand-fixture.csv"), Encoding.UTF8));
        }

        private const string Header = "level,bot,preview,seed,won,movesUsed,movesLeft,remainingUnits,totalUnits,minExtraMovesToWin,remainingByExtra,maxCascadeDepth,boostersActivated,maxCascadeDepthByExtra,boostersActivatedByExtra";
        private const string GoodRow = "03,Greedy,2,2,0,20,0,2,10,3,2;1;1;0;0;0;0;0;0;0;0,2,1,0;0;0;1;1;1;1;1;1;1;1,0;0;0;0;1;1;1;1;1;1;1";

        [Test]
        public void HashLines_AreComments_BeforeHeaderAndBetweenRows_LineNumbersStayPhysical()
        {
            string csv = CohortReportWriter.CsvComment + "\n  # ikinci yorum\n" + Header + "\n" + GoodRow + "\n# arada yorum,1,2\n" + GoodRow.Replace("03,Greedy,2,2,", "03,Greedy,2,5,") + "\n";
            RecordTable t = RecordTable.Parse(csv);
            Assert.AreEqual(2, t.Count, "yorum satırları kayıt sayılmaz");
            Assert.AreEqual(4, t.Records("03", "Greedy", 2)[0].Line, "satır numarası fiziksel satırdır (2 yorum + başlık sonrası)");
            Assert.AreEqual(6, t.Records("03", "Greedy", 2)[1].Line);

            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse("# yorum\n" + Header + "\n03,Greedy,x\n"));
            StringAssert.StartsWith("satır 3:", ex.Message);
            Assert.IsTrue(RecordTable.IsComment(" # a"));
            Assert.IsFalse(RecordTable.IsComment("a#"));
        }

        [Test]
        public void HandFixture_LevelsKeepLeadingZeros_InFirstSeenOrder()
        {
            RecordTable t = LoadHand();
            Assert.AreEqual(2, t.Levels.Count);
            Assert.AreEqual("03", t.Levels[0], "seviye kimliği metindir; '03' sayıya çevrilmemeli");
            Assert.AreEqual("04", t.Levels[1]);
            Assert.AreEqual(9, t.Count);
            CollectionAssert.AreEqual(new[] { "Greedy", "Random" }, t.Bots);
            CollectionAssert.AreEqual(new[] { 2, 0 }, t.Previews);
        }

        [Test]
        public void HandFixture_GroupsAreSortedBySeed_NotFileOrder()
        {
            RecordTable t = LoadHand();
            SimRecord[] group = t.Records("03", "Greedy", 2);
            Assert.AreEqual(3, group.Length);
            Assert.AreEqual(1, group[0].Seed);
            Assert.AreEqual(2, group[1].Seed);
            Assert.AreEqual(3, group[2].Seed, "dosyada 3,1,2 sırasıyla yazılı; grup tohuma göre sıralanır");
        }

        [Test]
        public void HandFixture_FieldsAreParsedExactly()
        {
            SimRecord r = LoadHand().Records("03", "Greedy", 2)[1];
            Assert.IsFalse(r.Won);
            Assert.AreEqual(20, r.MovesUsed);
            Assert.AreEqual(0, r.MovesLeft);
            Assert.AreEqual(2, r.RemainingUnits);
            Assert.AreEqual(10, r.TotalUnits);
            Assert.AreEqual(3, r.MinExtraMovesToWin);
            CollectionAssert.AreEqual(new[] { 2, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, r.RemainingByExtra);
            Assert.AreEqual(2, r.MaxCascadeDepth);
            Assert.AreEqual(1, r.BoostersActivated);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 }, r.MaxCascadeDepthByExtra);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1 }, r.BoostersActivatedByExtra);
            Assert.AreEqual(10, r.MaxExtra);
            Assert.AreEqual(5, r.ContinueMoves);
        }

        [Test]
        public void ContinueMoves_IsDerivedFromEmax_PerLevel()
        {
            RecordTable t = LoadHand();
            Assert.AreEqual(5, t.ContinueMoves("03"));
            Assert.AreEqual(0, t.ContinueMoves("04"), "04 seviyesinde 6 değer var: E_max = 5, N = 0 (continue: 0)");
            Assert.AreEqual(0, t.Records("04", "Greedy", 2)[0].ContinueMoves);
        }

        [Test]
        public void BotLookup_IsCaseInsensitive_AndMissingGroupIsEmpty()
        {
            RecordTable t = LoadHand();
            Assert.AreEqual(3, t.Records("03", "greedy", 2).Length);
            Assert.AreEqual("Greedy", t.CanonicalBot("GREEDY"));
            Assert.AreEqual(0, t.Records("03", "Greedy", 7).Length);
            Assert.AreEqual(0, t.Records("99", "Greedy", 2).Length);
            Assert.IsNull(t.CanonicalBot("Lookahead"));
        }

        [Test]
        public void BaseWinRate_CountsTelafisizWins()
        {
            RecordTable t = LoadHand();
            Assert.AreEqual(1.0 / 3.0, t.BaseWinRate("03", "Greedy", 2), 1e-12);
            Assert.AreEqual(1.0, t.BaseWinRate("04", "Random", 2), 1e-12);
            Assert.IsTrue(double.IsNaN(t.BaseWinRate("04", "Random", 0)));
        }

        [Test]
        public void Parse_AcceptsCrLf_Bom_AndBlankLines()
        {
            string text = "﻿" + Header + "\r\n" + GoodRow + "\r\n\r\n";
            RecordTable t = RecordTable.Parse(text);
            Assert.AreEqual(1, t.Count);
        }

        [Test]
        public void Parse_AcceptsTrueFalse_ForWon()
        {
            string won = "04,Random,2,1,true,12,3,0,12,0,0;0;0;0;0;0,0,0,0;0;0;0;0;0,0;0;0;0;0;0";
            RecordTable t = RecordTable.Parse(Header + "\n" + won + "\n");
            Assert.IsTrue(t.Records("04", "Random", 2)[0].Won);
        }

        [Test]
        public void Parse_ExtraColumns_AreIgnored_AndColumnOrderDoesNotMatter()
        {
            string[] cols = Header.Split(',');
            // Sütunları ters sırada yaz, sona bilinmeyen bir sütun ekle.
            string[] values = GoodRow.Split(',');
            Array.Reverse(cols);
            Array.Reverse(values);
            string text = string.Join(",", cols) + ",extra\n" + string.Join(",", values) + ",zzz\n";
            RecordTable t = RecordTable.Parse(text);
            SimRecord r = t.Records("03", "Greedy", 2)[0];
            Assert.AreEqual(2, r.RemainingUnits);
            Assert.AreEqual(3, r.MinExtraMovesToWin);
        }

        [Test]
        public void Parse_MissingColumn_ThrowsWithHeaderLine()
        {
            string text = Header.Replace("boostersActivated,", string.Empty) + "\n" + GoodRow + "\n";
            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse(text));
            StringAssert.Contains("satır 1", ex.Message);
            StringAssert.Contains("boostersActivated", ex.Message);
        }

        [Test]
        public void Parse_WrongFieldCount_ThrowsWithLineNumber()
        {
            string text = Header + "\n" + GoodRow + "\n03,Greedy,2\n";
            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse(text));
            StringAssert.Contains("satır 3", ex.Message);
        }

        [Test]
        public void Parse_NonInteger_ThrowsNamingField()
        {
            string text = Header + "\n" + GoodRow.Replace(",20,0,2,10,", ",20,0,2.5,10,") + "\n";
            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse(text));
            StringAssert.Contains("remainingUnits", ex.Message);
            StringAssert.Contains("satır 2", ex.Message);
        }

        [Test]
        public void Parse_QuotedField_IsRejected()
        {
            string text = Header + "\n" + GoodRow.Replace("03,Greedy", "\"03\",Greedy") + "\n";
            Assert.Throws<FormatException>(() => RecordTable.Parse(text));
        }

        [Test]
        public void Parse_EmptyText_Throws()
        {
            Assert.Throws<FormatException>(() => RecordTable.Parse(string.Empty));
        }

        [Test]
        public void Schema_RemainingFirstValueMustEqualRemainingUnits()
        {
            string row = GoodRow.Replace("2;1;1;0", "3;1;1;0");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
        }

        [Test]
        public void Schema_RemainingMustNotIncrease()
        {
            string row = GoodRow.Replace("2;1;1;0;0", "2;1;2;0;0");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
        }

        [Test]
        public void Schema_MinExtraMustMatchFirstZero()
        {
            string row = GoodRow.Replace(",10,3,2;1;1;0", ",10,2,2;1;1;0");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
        }

        [Test]
        public void Schema_EmaxBelowMaxExtraMoves_IsRejected()
        {
            string row = "03,Greedy,2,2,0,20,0,2,10,3,2;1;1;0;0,2,1,0;0;0;1;1,0;0;0;0;1";
            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
            StringAssert.Contains("E_max", ex.Message);
        }

        [Test]
        public void Schema_ByExtraLengthsMustMatch()
        {
            string row = GoodRow.Replace("0;0;0;0;1;1;1;1;1;1;1", "0;0;0;0;1;1;1;1;1;1");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
        }

        [Test]
        public void Schema_ByExtraMustBeCumulative_AndStartAtZero()
        {
            string decreasing = GoodRow.Replace("0;0;0;1;1;1;1;1;1;1;1", "0;0;1;0;1;1;1;1;1;1;1");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + decreasing + "\n"));
            string nonZeroStart = GoodRow.Replace("0;0;0;1;1;1;1;1;1;1;1", "1;1;1;1;1;1;1;1;1;1;1");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + nonZeroStart + "\n"));
        }

        [Test]
        public void Schema_WonRowWithRemainingUnits_IsRejected()
        {
            string row = GoodRow.Replace("03,Greedy,2,2,0,", "03,Greedy,2,2,1,");
            Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + row + "\n"));
        }

        [Test]
        public void Schema_InconsistentContinueWithinLevel_IsRejected()
        {
            string shortRow = "03,Greedy,2,9,0,20,0,2,10,1,2;0;0;0;0;0,0,0,0;0;0;0;0;0,0;0;0;0;0;0";
            FormatException ex = Assert.Throws<FormatException>(() => RecordTable.Parse(Header + "\n" + GoodRow + "\n" + shortRow + "\n"));
            StringAssert.Contains("E_max tutarsız", ex.Message);
            StringAssert.Contains("satır 3", ex.Message);
        }

        [Test]
        public void Parse_UnderTurkishCulture_GivesSameTable()
        {
            string text = File.ReadAllText(FixturePath("hand-fixture.csv"), Encoding.UTF8);
            RecordTable invariant = RecordTable.Parse(text);
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("ı", "I".ToLower(), "ön koşul: tr-TR gerçekten Türkçe i/I dönüşümü yapıyor olmalı");
                RecordTable turkish = RecordTable.Parse(text);
                Assert.AreEqual(invariant.Count, turkish.Count);
                Assert.AreEqual("Greedy", turkish.CanonicalBot("GREEDY"), "bot eşleşmesi kültürden bağımsız (Ordinal)");
                CollectionAssert.AreEqual(invariant.Records("03", "Random", 2)[1].RemainingByExtra, turkish.Records("03", "Random", 2)[1].RemainingByExtra);
            }
        }

        [Test]
        public void Parse_FileOrderDoesNotChangeGroups()
        {
            string[] lines = File.ReadAllText(FixturePath("hand-fixture.csv"), Encoding.UTF8).Split('\n');
            StringBuilder reversed = new StringBuilder();
            reversed.Append(lines[0]).Append('\n');
            for (int i = lines.Length - 1; i >= 1; i--)
            {
                if (lines[i].Length > 0) reversed.Append(lines[i]).Append('\n');
            }

            RecordTable a = LoadHand();
            RecordTable b = RecordTable.Parse(reversed.ToString());
            SimRecord[] ga = a.Records("03", "Random", 2);
            SimRecord[] gb = b.Records("03", "Random", 2);
            Assert.AreEqual(ga.Length, gb.Length);
            for (int i = 0; i < ga.Length; i++) Assert.AreEqual(ga[i].Seed, gb[i].Seed);
        }

        [Test]
        public void SyntheticCsv_ParsesAndHasExpectedShape()
        {
            RecordTable t = RecordTable.Parse(TestRecords.SyntheticCsv(5, 40, 3));
            Assert.AreEqual(5 * 2 * 2 * 40, t.Count);
            Assert.AreEqual(5, t.Levels.Count);
            Assert.AreEqual("01", t.Levels[0]);
            Assert.AreEqual(0, t.ContinueMoves("04"));
            Assert.AreEqual(5, t.ContinueMoves("01"));
            Assert.AreEqual(40, t.Records("02", "Greedy", 2).Length);
        }
    }
}
