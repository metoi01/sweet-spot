using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Levels
{
    public sealed class LevelTextParserTests
    {
        private const string DocExample =
            "id: 03\n" +
            "tier: normal          # easy | normal | hard (tasarımcının niyeti; ritim kuralı için)\n" +
            "moves: 20\n" +
            "continue: 5           # ücretli devamın verdiği hamle sayısı (N)\n" +
            "colors: 5\n" +
            "goal: collect red 18\n" +
            "goal: clear box 6\n" +
            "grid:\n" +
            ". . . . . . . . .\n" +
            ". B B . . . B B .\n" +
            ". . . . # . . . .\n";

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private LevelParseException Fails(string text)
        {
            return Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg));
        }

        private static string Header(string moves = "moves: 5", string colors = "colors: 3", string goal = "goal: collect red 3")
        {
            return "id: t\n" + moves + "\n" + colors + "\n" + goal + "\ngrid:\n";
        }

        [Test]
        public void DesignDocumentExample_Parses()
        {
            LevelDefinition level = LevelTextParser.Parse(DocExample, reg);
            Assert.AreEqual("03", level.Id, "id metin olarak kalır (baştaki sıfır korunur)");
            Assert.AreEqual(LevelTier.Normal, level.Tier);
            Assert.AreEqual(20, level.Moves);
            Assert.AreEqual(5, level.ContinueMoves);
            Assert.AreEqual(5, level.Colors);
            Assert.AreEqual(9, level.Width);
            Assert.AreEqual(3, level.Height);
            Assert.AreEqual(2, level.GoalCount);
            Assert.AreEqual(LevelDefinition.RandomCell, level.GetCell(0, 0));
            Assert.AreEqual(Fixtures.TypeOf(reg, 'B'), level.GetCell(1, 1));
            Assert.AreEqual(Fixtures.TypeOf(reg, 'B'), level.GetCell(1, 7));
            Assert.AreEqual(LevelDefinition.HoleCell, level.GetCell(2, 4));
            GoalTracker goals = level.CreateGoalTracker();
            Assert.AreEqual(24, goals.TotalUnits);
            Assert.IsInstanceOf<CollectColorGoal>(goals[0]);
            Assert.AreEqual(0, ((CollectColorGoal)goals[0]).ColorId);
            Assert.AreEqual(18, goals[0].Target);
            Assert.IsInstanceOf<ClearBlockerGoal>(goals[1]);
            Assert.AreEqual(Fixtures.TypeOf(reg, 'B'), ((ClearBlockerGoal)goals[1]).PieceType);
        }

        [Test]
        public void OptionalFields_HaveDefaults()
        {
            LevelDefinition level = LevelTextParser.Parse(Header() + "R G U\nG U R\nU R G\n", reg);
            Assert.AreEqual(LevelTier.Normal, level.Tier);
            Assert.AreEqual(5, level.ContinueMoves, "continue varsayılanı 5");
            Assert.AreEqual(LevelTextParser.DefaultContinueMoves, level.ContinueMoves);
        }

        [TestCase("easy", LevelTier.Easy)]
        [TestCase("normal", LevelTier.Normal)]
        [TestCase("hard", LevelTier.Hard)]
        [TestCase("HARD", LevelTier.Hard)]
        [TestCase("Easy", LevelTier.Easy)]
        public void Tier_IsParsed(string text, LevelTier expected)
        {
            LevelDefinition level = LevelTextParser.Parse("tier: " + text + "\n" + Header() + ". . .\n", reg);
            Assert.AreEqual(expected, level.Tier);
        }

        [Test]
        public void ContinueZero_IsAllowed()
        {
            LevelDefinition level = LevelTextParser.Parse("continue: 0\n" + Header() + ". . .\n", reg);
            Assert.AreEqual(0, level.ContinueMoves);
        }

        [Test]
        public void CommentsBlankLinesBomAndCrLf_AreHandled()
        {
            string text = "﻿# başlık yorumu\r\n\r\nid: x # satır sonu yorumu\r\nmoves: 4\r\ncolors: 3\r\ngoal: collect green 2\r\ngrid:\r\n. . .\r\n\r\nB . #\r\n";
            LevelDefinition level = LevelTextParser.Parse(text, reg);
            Assert.AreEqual("x", level.Id);
            Assert.AreEqual(3, level.Width);
            Assert.AreEqual(2, level.Height, "ızgara içindeki boş satır yok sayılır");
            Assert.AreEqual(LevelDefinition.HoleCell, level.GetCell(1, 2));
        }

        [Test]
        public void HashInsideTheGrid_IsAHole_NotAComment()
        {
            LevelDefinition level = LevelTextParser.Parse(Header() + "# . #\n", reg);
            Assert.AreEqual(LevelDefinition.HoleCell, level.GetCell(0, 0));
            Assert.AreEqual(LevelDefinition.HoleCell, level.GetCell(0, 2));
        }

        [Test]
        public void Keys_AreCaseInsensitive()
        {
            LevelDefinition level = LevelTextParser.Parse("ID: k\nMoves: 7\nCOLORS: 3\nGoal: collect red 1\nGRID:\n. . .\n", reg);
            Assert.AreEqual("k", level.Id);
            Assert.AreEqual(7, level.Moves);
        }

        [Test]
        public void GoalLines_CanRepeat_AndKeepOrder()
        {
            LevelDefinition level = LevelTextParser.Parse("id: g\nmoves: 3\ncolors: 4\ngoal: collect blue 2\ngoal: clear box 1\ngoal: collect red 5\ngrid:\n. . .\n", reg);
            GoalTracker goals = level.CreateGoalTracker();
            Assert.AreEqual(3, goals.Count);
            Assert.AreEqual(2, ((CollectColorGoal)goals[0]).ColorId);
            Assert.AreEqual(5, goals[2].Target);
        }

        [Test]
        public void CreateGoalTracker_GivesFreshTrackersEveryTime()
        {
            LevelDefinition level = LevelTextParser.Parse(DocExample, reg);
            GoalTracker first = level.CreateGoalTracker();
            Piece piece = reg.Create(0);
            first.OnPieceDestroyed(in piece, reg.Get(0));
            Assert.AreEqual(23, first.RemainingUnits);
            Assert.AreEqual(24, level.CreateGoalTracker().RemainingUnits);
        }

        // ---- hata türleri, satır numaralı ----

        [Test]
        public void UnknownKey_ReportsItsLine()
        {
            LevelParseException ex = Fails("id: a\nmoves: 5\nbilinmeyen: 3\n");
            Assert.AreEqual(3, ex.Line);
            StringAssert.StartsWith("satır 3:", ex.Message);
            StringAssert.Contains("bilinmeyen", ex.Message);
        }

        [Test]
        public void MissingColon_ReportsItsLine()
        {
            LevelParseException ex = Fails("id: a\nmoves 5\n");
            Assert.AreEqual(2, ex.Line);
            StringAssert.StartsWith("satır 2:", ex.Message);
        }

        [Test]
        public void DuplicateKey_ReportsTheSecondLine()
        {
            LevelParseException ex = Fails("id: a\nmoves: 5\ncolors: 3\nmoves: 6\n");
            Assert.AreEqual(4, ex.Line);
            StringAssert.Contains("moves", ex.Message);
        }

        [TestCase("moves: abc")]
        [TestCase("moves: -3")]
        [TestCase("moves: 0")]
        [TestCase("moves: 1.5")]
        [TestCase("moves: ")]
        [TestCase("moves: ٢٠")]
        public void BadMoves_ReportsItsLine(string line)
        {
            LevelParseException ex = Fails("id: a\n" + line + "\n");
            Assert.AreEqual(2, ex.Line);
            StringAssert.StartsWith("satır 2:", ex.Message);
        }

        [TestCase("colors: 2")]
        [TestCase("colors: 6")]
        [TestCase("colors: x")]
        public void BadColors_ReportsItsLine(string line)
        {
            LevelParseException ex = Fails("id: a\nmoves: 5\n" + line + "\n");
            Assert.AreEqual(3, ex.Line);
        }

        [Test]
        public void BadContinue_And_BadTier_ReportTheirLines()
        {
            Assert.AreEqual(2, Fails("id: a\ncontinue: -1\n").Line);
            Assert.AreEqual(2, Fails("id: a\ntier: impossible\n").Line);
        }

        [Test]
        public void EmptyId_IsRejected()
        {
            Assert.AreEqual(1, Fails("id:   \n").Line);
        }

        [TestCase("goal: collect red", 5)]
        [TestCase("goal: dance red 3", 5)]
        [TestCase("goal: collect ghost 3", 5)]
        [TestCase("goal: collect box 3", 5)]
        [TestCase("goal: clear red 3", 5)]
        [TestCase("goal: collect red 0", 5)]
        [TestCase("goal: collect red x", 5)]
        [TestCase("goal: collect purple 3", 5)]
        public void BadGoals_ReportTheirLine(string goalLine, int expectedLine)
        {
            // purple = renk 4 ama colors: 3 olduğundan oyunda yok.
            string text = "id: a\nmoves: 5\ncolors: 3\ncontinue: 1\n" + goalLine + "\ngrid:\n. . .\n";
            LevelParseException ex = Fails(text);
            Assert.AreEqual(expectedLine, ex.Line, ex.Message);
        }

        [Test]
        public void UnknownGlyph_ReportsTheRowLine()
        {
            LevelParseException ex = Fails(Header() + ". . .\n. Q .\n");
            Assert.AreEqual(7, ex.Line);
            StringAssert.Contains("'Q'", ex.Message);
        }

        [Test]
        public void GlyphLookup_IsCaseSensitive()
        {
            LevelParseException ex = Fails(Header() + ". r .\n");
            Assert.AreEqual(6, ex.Line, "küçük 'r' kayıtlı değil, 'R' kayıtlı");
        }

        [Test]
        public void RowWidthMismatch_ReportsTheRowLine()
        {
            LevelParseException ex = Fails(Header() + ". . .\n. .\n");
            Assert.AreEqual(7, ex.Line);
            StringAssert.Contains("genişliği", ex.Message);
        }

        [Test]
        public void MultiCharacterCell_ReportsTheRowLine()
        {
            LevelParseException ex = Fails(Header() + ". RR .\n");
            Assert.AreEqual(6, ex.Line);
        }

        [Test]
        public void GridWithValueOnItsLine_IsRejected()
        {
            LevelParseException ex = Fails("id: a\nmoves: 5\ncolors: 3\ngoal: collect red 1\ngrid: . . .\n");
            Assert.AreEqual(5, ex.Line);
        }

        [Test]
        public void GridWithoutRows_ReportsTheGridLine()
        {
            LevelParseException ex = Fails(Header());
            Assert.AreEqual(5, ex.Line);
        }

        [TestCase("id: a\nmoves: 5\ncolors: 3\ngoal: collect red 1\n", "grid")]
        [TestCase("moves: 5\ncolors: 3\ngoal: collect red 1\ngrid:\n. . .\n", "id")]
        [TestCase("id: a\ncolors: 3\ngoal: collect red 1\ngrid:\n. . .\n", "moves")]
        [TestCase("id: a\nmoves: 5\ngoal: collect red 1\ngrid:\n. . .\n", "colors")]
        [TestCase("id: a\nmoves: 5\ncolors: 3\ngrid:\n. . .\n", "goal")]
        public void MissingRequiredField_IsNamed(string text, string field)
        {
            LevelParseException ex = Fails(text);
            StringAssert.Contains(field, ex.Message);
            Assert.Greater(ex.Line, 0);
        }

        [Test]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => LevelTextParser.Parse(null, reg));
            Assert.Throws<ArgumentNullException>(() => LevelTextParser.Parse(DocExample, null));
        }

        // ---- Glyph kaydından çözme ----

        private sealed class CrateBehaviorForTest : IPieceBehavior
        {
            public bool CanMatch(in SweetSpot.Core.Model.Piece piece) { return false; }

            public bool IsBooster => false;

            public HitResult OnAdjacentMatch(ref SweetSpot.Core.Model.Piece piece) { return HitResult.None; }

            public HitResult OnDirectHit(ref SweetSpot.Core.Model.Piece piece) { return HitResult.None; }

            public void OnActivated(IBoardOps ops, SweetSpot.Core.Model.GridPos at) { }
        }

        [Test]
        public void Letters_AreResolvedFromTheRegisteredGlyphs()
        {
            reg.RegisterBehavior("crate", new CrateBehaviorForTest());
            int crate = reg.Register(new PieceDefinition("crate", 'C', "crate", -1, 2, false, false));
            LevelDefinition level = LevelTextParser.Parse(Header("moves: 5", "colors: 3", "goal: clear crate 2") + ". C .\n", reg);
            Assert.AreEqual(crate, level.GetCell(0, 1));
            Assert.AreEqual(crate, ((ClearBlockerGoal)level.CreateGoalTracker()[0]).PieceType);
        }

        [Test]
        public void AnUnregisteredLetter_IsAnErrorUntilItsGlyphIsRegistered()
        {
            string text = Header() + ". C .\n";
            Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg));
            reg.RegisterBehavior("crate", new CrateBehaviorForTest());
            reg.Register(new PieceDefinition("crate", 'C', "crate", -1, 2, false, false));
            Assert.DoesNotThrow(() => LevelTextParser.Parse(text, reg));
        }

        // ---- kültür ----

        [Test]
        public void TurkishCulture_ParsesIdenticallyToInvariant()
        {
            LevelDefinition baseline = LevelTextParser.Parse(DocExample.Replace("id: 03", "ID: 03").Replace("tier: normal", "TIER: HARD"), reg);
            LevelDefinition turkish;
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("ı", "I".ToLower(), "ön koşul: tr-TR kültürü gerçekten Türkçe i/I dönüşümü yapıyor olmalı");
                turkish = LevelTextParser.Parse(DocExample.Replace("id: 03", "ID: 03").Replace("tier: normal", "TIER: HARD"), reg);
            }

            Assert.AreEqual(baseline.Id, turkish.Id);
            Assert.AreEqual(LevelTier.Hard, turkish.Tier);
            Assert.AreEqual(baseline.Tier, turkish.Tier);
            Assert.AreEqual(baseline.Moves, turkish.Moves);
            Assert.AreEqual(baseline.Width, turkish.Width);
            for (int r = 0; r < baseline.Height; r++)
            {
                for (int c = 0; c < baseline.Width; c++) Assert.AreEqual(baseline.GetCell(r, c), turkish.GetCell(r, c));
            }
        }

        [Test]
        public void TurkishCulture_DoesNotConflateDottedAndDotlessGlyphs()
        {
            // 'i' ve 'I' iki ayrı tanım; kültüre duyarlı bir eşleştirme bunları karıştırırdı.
            reg.RegisterBehavior("inert", new CrateBehaviorForTest());
            int lower = reg.Register(new PieceDefinition("lower-i", 'i', "inert", -1, 1, false, false));
            int upper = reg.Register(new PieceDefinition("upper-i", 'I', "inert", -1, 1, false, false));
            string text = Header() + "i I .\n";
            LevelDefinition invariant = LevelTextParser.Parse(text, reg);
            LevelDefinition turkish;
            using (new CultureScope("tr-TR")) turkish = LevelTextParser.Parse(text, reg);
            Assert.AreEqual(lower, invariant.GetCell(0, 0));
            Assert.AreEqual(upper, invariant.GetCell(0, 1));
            Assert.AreEqual(lower, turkish.GetCell(0, 0));
            Assert.AreEqual(upper, turkish.GetCell(0, 1));
        }

        [Test]
        public void ErrorMessages_AreCultureIndependent()
        {
            string text = Header() + ". . .\n. Q .\n";
            string baseline = Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg)).Message;
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual(baseline, Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg)).Message);
            }
        }

        // ---- sabit renk harfi colors içinde olmalı; grid son alandır ----

        [TestCase("colors: 4", 'P')]
        [TestCase("colors: 3", 'Y')]
        [TestCase("colors: 3", 'P')]
        public void AFixedColorLetterOutsideTheLevelColors_IsAnErrorOnItsRow(string colors, char letter)
        {
            LevelParseException ex = Fails(Header("moves: 5", colors) + ". . .\n. " + letter + " .\n");
            Assert.AreEqual(7, ex.Line, "hata, harfin bulunduğu ızgara satırını göstermeli");
            StringAssert.Contains("'" + letter + "'", ex.Message);
            StringAssert.Contains("colors", ex.Message);
        }

        [Test]
        public void AFixedColorLetterInsideTheLevelColors_Parses()
        {
            LevelDefinition level = LevelTextParser.Parse(Header("moves: 5", "colors: 4") + ". Y .\n", reg);
            Assert.AreEqual(Fixtures.TypeOf(reg, 'Y'), level.GetCell(0, 1), "Y renk 3 ve colors: 4 içinde");
        }

        [Test]
        public void TheFixedColorCheck_WaitsForTheMissingColorsFieldReport()
        {
            LevelParseException ex = Fails("id: a\nmoves: 5\ngoal: collect red 1\ngrid:\n. P .\n");
            StringAssert.Contains("zorunlu alan eksik: colors", ex.Message);
        }

        [TestCase("goal: collect red 3")]
        [TestCase("moves: 9")]
        [TestCase("goal:collect red 3")]
        [TestCase("grid:")]
        public void AKeyLineAfterTheGrid_GetsAClearError_NotACellError(string keyLine)
        {
            LevelParseException ex = Fails(Header() + ". . .\n" + keyLine + "\n");
            Assert.AreEqual(7, ex.Line);
            StringAssert.Contains("son alan", ex.Message);
            StringAssert.DoesNotContain("tek karakter", ex.Message);
        }

        [Test]
        public void ARealMultiCharacterCell_StillGetsTheCellError()
        {
            LevelParseException ex = Fails(Header() + ". RR .\n");
            StringAssert.Contains("tek karakter", ex.Message);
        }
    }

    public sealed class LevelDefinitionTests
    {
        [Test]
        public void Constructor_ValidatesArguments()
        {
            IReadOnlyList<int> cells = new[] { LevelDefinition.RandomCell, LevelDefinition.RandomCell };
            IReadOnlyList<IGoal> goals = new IGoal[] { new CollectColorGoal(0, 1) };
            Assert.Throws<ArgumentException>(() => new LevelDefinition("", LevelTier.Normal, 5, 5, 3, 2, 1, cells, goals));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelDefinition("a", LevelTier.Normal, 0, 5, 3, 2, 1, cells, goals));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelDefinition("a", LevelTier.Normal, 5, -1, 3, 2, 1, cells, goals));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelDefinition("a", LevelTier.Normal, 5, 5, 2, 2, 1, cells, goals));
            Assert.Throws<ArgumentException>(() => new LevelDefinition("a", LevelTier.Normal, 5, 5, 3, 3, 1, cells, goals), "hücre sayısı uyuşmuyor");
            Assert.Throws<ArgumentException>(() => new LevelDefinition("a", LevelTier.Normal, 5, 5, 3, 2, 1, cells, new IGoal[0]));
        }

        [Test]
        public void Cells_AreCopied_AndAccessIsBoundsChecked()
        {
            int[] source = { 1, 2 };
            LevelDefinition level = new LevelDefinition("a", LevelTier.Easy, 5, 5, 3, 2, 1, source, new IGoal[] { new CollectColorGoal(0, 1) });
            source[0] = 99;
            Assert.AreEqual(1, level.GetCell(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => level.GetCell(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => level.GetCell(0, 2));
        }
    }
}
