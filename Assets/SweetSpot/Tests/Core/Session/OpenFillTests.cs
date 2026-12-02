using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// Açık Dolum (tasarım belgesi §2): her sütunun üstünde sıradaki P taş görünür; dolum dizisi yalnız (tohum, sütun, sıra)'ya bağlıdır.
    /// preview: 0 = mekanik kapalı, yani dizi aynı, yalnız görünmez.
    /// </summary>
    public sealed class OpenFillTests
    {
        private const string Grid = ".......\n..B..B.\n.......\n.B..#..\n.......\n...B...\n.......\n.......";

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private GameSession Session(int preview, long seed)
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("p", 60, 5, 5, "collect red 9999", Grid, preview));
            return Fixtures.NewSession(reg, level, seed);
        }

        // ---- RefillQueue.Peek ----

        [Test]
        public void Peek_ReturnsWhatTakeWillReturn_WithoutAdvancing()
        {
            RefillQueue queue = new RefillQueue(5, new[] { 0, 1, 2, 3, 4 }, 3);
            int[] peeked = { queue.Peek(1, 0), queue.Peek(1, 1), queue.Peek(1, 2) };
            Assert.AreEqual(0, queue.Taken(1), "Peek sayacı ilerletmez");
            for (int k = 0; k < 3; k++)
            {
                int index;
                Assert.AreEqual(peeked[k], queue.Take(1, out index));
                Assert.AreEqual(k, index);
            }
        }

        [Test]
        public void Peek_ShiftsWithConsumption()
        {
            RefillQueue queue = new RefillQueue(9, new[] { 0, 1, 2 }, 2);
            int second = queue.Peek(0, 1);
            int ignored;
            queue.Take(0, out ignored);
            Assert.AreEqual(second, queue.Peek(0, 0), "bir taş tüketilince önizleme bir kayar");
        }

        [Test]
        public void Peek_ValidatesArguments()
        {
            RefillQueue queue = new RefillQueue(1, new[] { 0, 1, 2 }, 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Peek(2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Peek(0, -1));
        }

        // ---- seviye metni ----

        [Test]
        public void Preview_DefaultsToTwo_AndZeroTurnsTheMechanicOff()
        {
            string noPreview = "id: a\nmoves: 5\ncolors: 3\ngoal: collect red 1\ngrid:\n. . .\n";
            Assert.AreEqual(2, LevelTextParser.Parse(noPreview, reg).Preview);
            Assert.AreEqual(LevelDefinition.DefaultPreview, LevelTextParser.Parse(noPreview, reg).Preview);
            Assert.AreEqual(0, LevelTextParser.Parse("preview: 0\n" + noPreview, reg).Preview);
            Assert.AreEqual(3, LevelTextParser.Parse("preview: 3\n" + noPreview, reg).Preview);
            Assert.AreEqual(LevelDefinition.MaxPreview, LevelTextParser.Parse("preview: " + LevelDefinition.MaxPreview + "\n" + noPreview, reg).Preview);
        }

        [TestCase("preview: 6", 1)]
        [TestCase("preview: -1", 1)]
        [TestCase("preview: x", 1)]
        [TestCase("preview: ", 1)]
        public void BadPreview_ReportsItsLine(string line, int expectedLine)
        {
            string text = line + "\nid: a\nmoves: 5\ncolors: 3\ngoal: collect red 1\ngrid:\n. . .\n";
            Assert.AreEqual(expectedLine, Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg)).Line);
        }

        [Test]
        public void DuplicatePreview_ReportsTheSecondLine()
        {
            LevelParseException ex = Assert.Throws<LevelParseException>(() =>
                LevelTextParser.Parse("preview: 1\npreview: 2\nid: a\nmoves: 5\ncolors: 3\ngoal: collect red 1\ngrid:\n. . .\n", reg));
            Assert.AreEqual(2, ex.Line);
        }

        [Test]
        public void DesignDocumentExample_WithPreviewTwo_Parses()
        {
            string text = "id: 03\ntier: normal\nmoves: 20\ncontinue: 5\ncolors: 5\npreview: 2\ngoal: collect red 18\ngoal: clear box 6\ngrid:\n. . . . . . . . .\n. B B . . . B B .\n. . . . # . . . .\n";
            LevelDefinition level = LevelTextParser.Parse(text, reg);
            Assert.AreEqual(2, level.Preview);
            Assert.AreEqual(20, level.Moves);
        }

        [Test]
        public void LevelDefinition_RejectsAnOutOfRangePreview()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelDefinition("a", LevelTier.Normal, 5, 5, 3, 6, 1, 1,
                new[] { LevelDefinition.RandomCell }, new SweetSpot.Core.Goals.IGoal[] { new SweetSpot.Core.Goals.CollectColorGoal(0, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LevelDefinition("a", LevelTier.Normal, 5, 5, 3, -1, 1, 1,
                new[] { LevelDefinition.RandomCell }, new SweetSpot.Core.Goals.IGoal[] { new SweetSpot.Core.Goals.CollectColorGoal(0, 1) }));
        }

        // ---- oturum önizlemesi ----

        [Test]
        public void GetPreview_HasPreviewDepthEntries_PerColumn()
        {
            GameSession session = Session(3, 4);
            Assert.AreEqual(3, session.PreviewDepth);
            for (int c = 0; c < session.Width; c++) Assert.AreEqual(3, session.GetPreview(c).Count);
            Assert.AreEqual(0, Session(0, 4).GetPreview(0).Count, "preview 0: mekanik kapalı");
        }

        [Test]
        public void GetPreview_AtTheStart_IsTheFirstPieces_OfTheColumnSequence()
        {
            // Bağımsız denetim: önizleme, RefillQueue formülünden (tohum, sütun, sıra) doğrudan hesaplanan değerlerdir.
            GameSession session = Session(2, 77);
            RefillQueue reference = new RefillQueue(77, new[] { 0, 1, 2, 3, 4 }, session.Width);
            for (int c = 0; c < session.Width; c++)
            {
                IReadOnlyList<int> preview = session.GetPreview(c);
                Assert.AreEqual(reference.TypeAt(c, 0), preview[0], "sütun " + c);
                Assert.AreEqual(reference.TypeAt(c, 1), preview[1], "sütun " + c);
            }
        }

        [Test]
        public void ThePreview_IsHonest_TheNextSpawnsAreExactlyWhatWasShown()
        {
            for (long seed = 0; seed < 30; seed++)
            {
                GameSession session = Session(2, seed);
                List<IReadOnlyList<int>> shown = new List<IReadOnlyList<int>>();
                for (int c = 0; c < session.Width; c++) shown.Add(session.GetPreview(c));

                IReadOnlyList<SwapMove> moves = session.GetValidMoves();
                MoveResult result = session.TrySwap(moves[0].A, moves[0].B);
                foreach (IGrouping<int, SpawnEvent> column in result.Events.OfType<SpawnEvent>().GroupBy(s => s.Column))
                {
                    List<SpawnEvent> inOrder = column.OrderBy(s => s.QueueIndex).ToList();
                    for (int k = 0; k < inOrder.Count && k < 2; k++)
                    {
                        Assert.AreEqual(shown[column.Key][k], inOrder[k].PieceType, "tohum " + seed + " sütun " + column.Key + " sıra " + k);
                    }
                }
            }
        }

        [Test]
        public void ThePreview_ShiftsByTheNumberOfConsumedPieces()
        {
            GameSession session = Session(2, 5);
            int[][] before = new int[session.Width][];
            for (int c = 0; c < session.Width; c++) before[c] = session.GetPreview(c).ToArray();
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            MoveResult result = session.TrySwap(moves[0].A, moves[0].B);
            Dictionary<int, int> consumed = result.Events.OfType<SpawnEvent>().GroupBy(s => s.Column).ToDictionary(g => g.Key, g => g.Count());
            RefillQueue reference = new RefillQueue(5, new[] { 0, 1, 2, 3, 4 }, session.Width);
            for (int c = 0; c < session.Width; c++)
            {
                int used;
                consumed.TryGetValue(c, out used);
                IReadOnlyList<int> after = session.GetPreview(c);
                Assert.AreEqual(reference.TypeAt(c, used), after[0], "sütun " + c);
                Assert.AreEqual(reference.TypeAt(c, used + 1), after[1], "sütun " + c);
            }

            Assert.Greater(consumed.Count, 0, "hamle dolum tüketmeli; yoksa test bir şey ölçmüyor");
        }

        [Test]
        public void PreviewZero_DoesNotChangeTheFillSequence_ItOnlyHidesIt()
        {
            // Kontrol grubu: preview 0 ile 2 aynı tohum ve aynı hamlelerle aynı oyunu verir.
            List<BoardEvent> hidden = Fixtures.Play(Session(0, 21), 3, 25, true, true);
            List<BoardEvent> shown = Fixtures.Play(Session(2, 21), 3, 25, true, true);
            Assert.AreEqual(hidden.Count, shown.Count);
            Dictionary<string, int> a = hidden.OfType<SpawnEvent>().ToDictionary(s => s.Column + ":" + s.QueueIndex, s => s.PieceType);
            Dictionary<string, int> b = shown.OfType<SpawnEvent>().ToDictionary(s => s.Column + ":" + s.QueueIndex, s => s.PieceType);
            CollectionAssert.AreEquivalent(a, b);
            Assert.Greater(a.Count, 20);
        }

        [Test]
        public void GetPreview_RejectsAnOutOfRangeColumn()
        {
            GameSession session = Session(2, 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.GetPreview(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.GetPreview(session.Width));
        }

        [Test]
        public void ACloneSeesTheSamePreview_AndConsumesIndependently()
        {
            GameSession session = Session(2, 8);
            GameSession clone = session.Clone();
            for (int c = 0; c < session.Width; c++) CollectionAssert.AreEqual(session.GetPreview(c).ToArray(), clone.GetPreview(c).ToArray());
            IReadOnlyList<SwapMove> moves = clone.GetValidMoves();
            clone.TrySwap(moves[0].A, moves[0].B);
            for (int c = 0; c < session.Width; c++)
            {
                RefillQueue reference = new RefillQueue(8, new[] { 0, 1, 2, 3, 4 }, session.Width);
                Assert.AreEqual(reference.TypeAt(c, 0), session.GetPreview(c)[0], "özgün oturumun önizlemesi değişmemeli");
            }
        }

        [Test]
        public void Preview_IsCultureIndependent()
        {
            int[] baseline = Session(2, 3).GetPreview(0).ToArray();
            using (new CultureScope("tr-TR"))
            {
                CollectionAssert.AreEqual(baseline, Session(2, 3).GetPreview(0).ToArray());
            }
        }
    }
}
