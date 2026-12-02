using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Levels.Tests
{
    /// <summary>
    /// Assets/SweetSpot/Levels/*.level.txt dosyalarını gerçek <see cref="LevelTextParser"/> ve <see cref="GameSession"/> ile sınar.
    /// Bu testler seviyelerin ÖLÇÜLMÜŞ zorluğuna dair hiçbir şey söylemez; yalnız biçim, ritim kuralı ve oynanabilirlik denetler.
    /// </summary>
    public sealed class LevelSetTests
    {
        private const int ExpectedLevelCount = 10;
        private const int GridSize = 9;
        private static readonly long[] Seeds = { 0, 1, 2, 3, 4, 5, 6, 7 };

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private List<LevelDefinition> ParseAllOrFail()
        {
            List<string> errors = new List<string>();
            List<LevelDefinition> levels = LevelFiles.ParseAll(reg, errors);
            Assert.IsEmpty(errors, LevelFiles.Format(errors));
            return levels;
        }

        private GameSession NewSession(LevelDefinition level, long seed)
        {
            return new GameSession(level, seed, reg, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), null);
        }

        // ---- (i) hepsi hatasız ayrışır ----

        [Test]
        public void LevelSet_HasTenFiles_NamedByTheirId_InOrder()
        {
            string[] paths = LevelFiles.Paths();
            Assert.AreEqual(ExpectedLevelCount, paths.Length, "seviye dosyası sayısı");
            List<LevelDefinition> levels = ParseAllOrFail();
            for (int i = 0; i < levels.Count; i++)
            {
                Assert.AreEqual(levels[i].Id + ".level.txt", LevelFiles.NameOf(paths[i]), "dosya adı id ile aynı olmalı");
                Assert.AreEqual((i + 1).ToString("00", CultureInfo.InvariantCulture), levels[i].Id, "id sıralı ve iki haneli olmalı");
            }
        }

        [Test]
        public void EveryFile_ParsesWithTheRealParser()
        {
            List<string> errors = new List<string>();
            List<LevelDefinition> levels = LevelFiles.ParseAll(reg, errors);
            Assert.IsEmpty(errors, LevelFiles.Format(errors));
            Assert.AreEqual(ExpectedLevelCount, levels.Count);
        }

        [Test]
        public void EveryTierLine_CarriesTheDesignIntentNotice()
        {
            // tier ölçülmüş zorluk değil, tasarım niyetidir; bu uyarı dosyada kalmalı.
            List<string> errors = new List<string>();
            foreach (string path in LevelFiles.Paths())
            {
                string text = LevelFiles.ReadText(path);
                if (!text.Contains("ölçülmüş zorluk DEĞİL")) errors.Add(LevelFiles.NameOf(path) + ": tier uyarısı yok");
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        // ---- (ii) ritim ----

        [Test]
        public void NoTwoConsecutiveHardLevels()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            for (int i = 1; i < levels.Count; i++)
            {
                if (levels[i].Tier == LevelTier.Hard && levels[i - 1].Tier == LevelTier.Hard)
                    errors.Add("ardışık hard: " + levels[i - 1].Id + ", " + levels[i].Id);
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        [Test]
        public void TierSequence_HasAllThreeTiers_AndStartsEasy()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            Assert.AreEqual(LevelTier.Easy, levels[0].Tier, "ilk seviye kolay giriş");
            bool easy = false, normal = false, hard = false;
            foreach (LevelDefinition level in levels)
            {
                easy |= level.Tier == LevelTier.Easy;
                normal |= level.Tier == LevelTier.Normal;
                hard |= level.Tier == LevelTier.Hard;
            }

            Assert.IsTrue(easy && normal && hard, "üç tier de kullanılmalı");
        }

        // ---- (iii) hedef kazanılabilirliği ----

        [Test]
        public void ClearGoals_NeverAskForMoreBlockersThanTheGridHolds()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                GoalTracker goals = level.CreateGoalTracker();
                for (int g = 0; g < goals.Count; g++)
                {
                    ClearBlockerGoal clear = goals[g] as ClearBlockerGoal;
                    if (clear == null) continue;
                    int blockers = 0;
                    for (int r = 0; r < level.Height; r++)
                    {
                        for (int c = 0; c < level.Width; c++)
                        {
                            if (level.GetCell(r, c) == clear.PieceType) blockers++;
                        }
                    }

                    if (clear.Target > blockers)
                        errors.Add(level.Id + ": clear " + reg.Get(clear.PieceType).Id + " " + LevelFiles.Int(clear.Target) + " > ızgaradaki " + LevelFiles.Int(blockers));
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        [Test]
        public void EveryBlockerOnTheGrid_HasAClearGoal_AndEveryClearGoalHasBlockers()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            int boxType;
            Assert.IsTrue(reg.TryGetByGlyph(DefaultPieces.BoxGlyph, out boxType));
            foreach (LevelDefinition level in levels)
            {
                int boxes = CountCells(level, boxType);
                bool hasClear = false;
                GoalTracker goals = level.CreateGoalTracker();
                for (int g = 0; g < goals.Count; g++) hasClear |= goals[g] is ClearBlockerGoal;
                if (boxes > 0 && !hasClear) errors.Add(level.Id + ": kutu var ama clear hedefi yok");
                if (boxes == 0 && hasClear) errors.Add(level.Id + ": clear hedefi var ama kutu yok");
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        // ---- (iv) başlangıçta geçerli hamle ----

        [Test]
        public void EveryLevel_HasAValidOpeningMove_ForSeveralSeeds()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                foreach (long seed in Seeds)
                {
                    try
                    {
                        GameSession session = NewSession(level, seed);
                        if (session.GetValidMoves().Count < 1) errors.Add(level.Id + " tohum " + seed.ToString(CultureInfo.InvariantCulture) + ": geçerli başlangıç hamlesi yok");
                    }
                    catch (Exception ex)
                    {
                        errors.Add(level.Id + " tohum " + seed.ToString(CultureInfo.InvariantCulture) + ": oturum kurulamadı: " + ex.Message);
                    }
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        [Test]
        public void FirstValidMovePlay_RunsToAnEndState_WithoutErrors()
        {
            // Duman testi: her seviyede ilk geçerli hamleyle oyna; çözüm sırasında istisna olmamalı, hamle bütçesi aşılmamalı.
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                for (long seed = 0; seed < 3; seed++)
                {
                    try
                    {
                        GameSession session = NewSession(level, seed);
                        int guard = level.Moves + level.ContinueMoves + 5;
                        while (session.State == SessionState.Playing && guard-- > 0)
                        {
                            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
                            if (moves.Count == 0) { errors.Add(level.Id + ": oyun sırasında geçerli hamle kalmadı"); break; }
                            session.TrySwap(moves[0].A, moves[0].B);
                            if (session.State == SessionState.OutOfMoves && session.PendingContinue != null) session.RespondToContinue(false);
                        }

                        if (session.State == SessionState.Playing) errors.Add(level.Id + ": hamle bütçesine rağmen oyun bitmedi");
                        if (session.MovesUsed > level.Moves + level.ContinueMoves) errors.Add(level.Id + ": hamle bütçesi aşıldı");
                    }
                    catch (Exception ex)
                    {
                        errors.Add(level.Id + " tohum " + seed.ToString(CultureInfo.InvariantCulture) + ": " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        // ---- (v) tr-TR ----

        [Test]
        public void ParsingUnderTurkishCulture_GivesIdenticalLevels()
        {
            List<LevelDefinition> baseline = ParseAllOrFail();
            List<LevelDefinition> turkish = new List<LevelDefinition>();
            List<string> errors = new List<string>();
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual("ı", "I".ToLower(), "ön koşul: tr-TR kültürü gerçekten Türkçe i/I dönüşümü yapmalı");
                turkish = LevelFiles.ParseAll(reg, errors);
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
            Assert.AreEqual(baseline.Count, turkish.Count);
            for (int i = 0; i < baseline.Count; i++)
            {
                LevelDefinition a = baseline[i];
                LevelDefinition b = turkish[i];
                Assert.AreEqual(a.Id, b.Id);
                Assert.AreEqual(a.Tier, b.Tier, a.Id);
                Assert.AreEqual(a.Moves, b.Moves, a.Id);
                Assert.AreEqual(a.ContinueMoves, b.ContinueMoves, a.Id);
                Assert.AreEqual(a.Colors, b.Colors, a.Id);
                Assert.AreEqual(a.Preview, b.Preview, a.Id);
                Assert.AreEqual(a.Width, b.Width, a.Id);
                Assert.AreEqual(a.Height, b.Height, a.Id);
                for (int r = 0; r < a.Height; r++)
                {
                    for (int c = 0; c < a.Width; c++) Assert.AreEqual(a.GetCell(r, c), b.GetCell(r, c), a.Id + " hücre " + r + "," + c);
                }

                GoalTracker ga = a.CreateGoalTracker();
                GoalTracker gb = b.CreateGoalTracker();
                Assert.AreEqual(ga.Count, gb.Count, a.Id);
                for (int g = 0; g < ga.Count; g++)
                {
                    Assert.AreEqual(ga[g].GetType(), gb[g].GetType(), a.Id);
                    Assert.AreEqual(ga[g].Target, gb[g].Target, a.Id);
                }
            }
        }

        // ---- (vi) renkler ----

        [Test]
        public void ColorCounts_FitTheRegisteredColors_AndEveryColorReferenceIsActive()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            Assert.LessOrEqual(reg.ColorCount, 5, "ön koşul: kayıtlı renk sayısı (6. renk eklenmeyecek)");
            foreach (LevelDefinition level in levels)
            {
                if (level.Colors > 5) errors.Add(level.Id + ": colors " + LevelFiles.Int(level.Colors) + " > 5");
                if (level.Colors > reg.ColorCount) errors.Add(level.Id + ": colors kayıtlı renk sayısını aşıyor");
                for (int r = 0; r < level.Height; r++)
                {
                    for (int c = 0; c < level.Width; c++)
                    {
                        int cell = level.GetCell(r, c);
                        if (cell < 0) continue;
                        PieceDefinition def = reg.Get(cell);
                        if (def.IsColor && def.ColorId >= level.Colors)
                            errors.Add(level.Id + ": sabit renk harfi '" + def.Glyph + "' (satır " + LevelFiles.Int(r + 1) + ") colors dışında");
                    }
                }

                GoalTracker goals = level.CreateGoalTracker();
                for (int g = 0; g < goals.Count; g++)
                {
                    CollectColorGoal collect = goals[g] as CollectColorGoal;
                    if (collect != null && collect.ColorId >= level.Colors)
                        errors.Add(level.Id + ": collect hedefi colors dışında bir renkte (renk " + LevelFiles.Int(collect.ColorId) + ")");
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        // ---- (vii) birden çok hedef: hepsi gerekir ----

        [Test]
        public void MultipleGoals_AllHaveToBeCompleted()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            int multi = 0;
            foreach (LevelDefinition level in levels)
            {
                GoalTracker tracker = level.CreateGoalTracker();
                if (tracker.Count < 2) continue;
                multi++;
                for (int g = 0; g < tracker.Count - 1; g++)
                {
                    Complete(tracker, g);
                    Assert.IsFalse(tracker.IsComplete, level.Id + ": hedeflerin yalnız bir kısmı bitmişken seviye tamamlanmamalı");
                    Assert.Greater(tracker.RemainingUnits, 0, level.Id);
                }

                Complete(tracker, tracker.Count - 1);
                Assert.IsTrue(tracker.IsComplete, level.Id + ": tüm hedefler bitince tamamlanmalı");
                Assert.AreEqual(0, tracker.RemainingUnits, level.Id);
            }

            Assert.Greater(multi, 0, "iki hedefli seviye bulunmalı");
        }

        private void Complete(GoalTracker tracker, int index)
        {
            IGoal goal = tracker[index];
            int type;
            CollectColorGoal collect = goal as CollectColorGoal;
            ClearBlockerGoal clear = goal as ClearBlockerGoal;
            if (collect != null) type = reg.TypeOfColor(collect.ColorId);
            else if (clear != null) type = clear.PieceType;
            else throw new InvalidOperationException("bilinmeyen hedef türü");
            Piece piece = reg.Create(type);
            PieceDefinition def = reg.Get(type);
            for (int k = 0; k < goal.Target; k++) tracker.OnPieceDestroyed(in piece, def);
        }

        // ---- yerleşim kuralları (docs/level-format.md §8) ----

        [Test]
        public void Grids_AreNineByNine_AndUseOnlyRandomHoleAndBoxCells()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            int boxType;
            Assert.IsTrue(reg.TryGetByGlyph(DefaultPieces.BoxGlyph, out boxType));
            foreach (LevelDefinition level in levels)
            {
                if (level.Width != GridSize || level.Height != GridSize) errors.Add(level.Id + ": ızgara " + LevelFiles.Int(level.Width) + "x" + LevelFiles.Int(level.Height));
                for (int r = 0; r < level.Height; r++)
                {
                    for (int c = 0; c < level.Width; c++)
                    {
                        int cell = level.GetCell(r, c);
                        if (cell != LevelDefinition.RandomCell && cell != LevelDefinition.HoleCell && cell != boxType)
                            errors.Add(level.Id + ": beklenmeyen hücre türü (satır " + LevelFiles.Int(r + 1) + ", sütun " + LevelFiles.Int(c + 1) + ")");
                    }
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        [Test]
        public void HolesAndBoxes_FormABlockFromTheFloorInEveryColumn()
        {
            // Muhafazakâr yerleşim kuralı: çekirdek ortadaki engelin altını da doldurur (GameSession dolum döngüsü), ama bu set
            // yine de her sütunda statik hücreleri alttan başlayan blok olarak tutar. Satır 0 = üst, son satır = zemin.
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                for (int c = 0; c < level.Width; c++)
                {
                    int r = level.Height - 1;
                    while (r >= 0 && level.GetCell(r, c) != LevelDefinition.RandomCell) r--;
                    for (; r >= 0; r--)
                    {
                        if (level.GetCell(r, c) != LevelDefinition.RandomCell)
                        {
                            errors.Add(level.Id + ": sütun " + LevelFiles.Int(c + 1) + ", satır " + LevelFiles.Int(r + 1) + ": statik hücre '.' üstünde değil");
                            break;
                        }
                    }
                }
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        [Test]
        public void PlayableCells_AreOneConnectedArea_WithEnoughNeighbourPairs()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                int w = level.Width, h = level.Height;
                bool[] seen = new bool[w * h];
                int dots = 0, pairs = 0, components = 0;
                for (int r = 0; r < h; r++)
                {
                    for (int c = 0; c < w; c++)
                    {
                        if (level.GetCell(r, c) != LevelDefinition.RandomCell) continue;
                        dots++;
                        if (c + 1 < w && level.GetCell(r, c + 1) == LevelDefinition.RandomCell) pairs++;
                        if (r + 1 < h && level.GetCell(r + 1, c) == LevelDefinition.RandomCell) pairs++;
                        if (seen[r * w + c]) continue;
                        components++;
                        Stack<int> stack = new Stack<int>();
                        stack.Push(r * w + c);
                        seen[r * w + c] = true;
                        while (stack.Count > 0)
                        {
                            int idx = stack.Pop();
                            int rr = idx / w, cc = idx % w;
                            Visit(level, seen, stack, rr - 1, cc);
                            Visit(level, seen, stack, rr + 1, cc);
                            Visit(level, seen, stack, rr, cc - 1);
                            Visit(level, seen, stack, rr, cc + 1);
                        }
                    }
                }

                if (components != 1) errors.Add(level.Id + ": oynanabilir hücreler " + LevelFiles.Int(components) + " parçaya bölünmüş");
                if (dots < 60) errors.Add(level.Id + ": yalnız " + LevelFiles.Int(dots) + " oynanabilir hücre");
                if (pairs < 100) errors.Add(level.Id + ": yalnız " + LevelFiles.Int(pairs) + " komşu çift");
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
        }

        private static void Visit(LevelDefinition level, bool[] seen, Stack<int> stack, int r, int c)
        {
            if (r < 0 || r >= level.Height || c < 0 || c >= level.Width) return;
            int idx = r * level.Width + c;
            if (seen[idx] || level.GetCell(r, c) != LevelDefinition.RandomCell) return;
            seen[idx] = true;
            stack.Push(idx);
        }

        // ---- çeşitlilik ----

        [Test]
        public void Set_HasVariety_InColorsGoalsPreviewAndContinue()
        {
            List<LevelDefinition> levels = ParseAllOrFail();
            HashSet<int> colorCounts = new HashSet<int>();
            int clearLevels = 0, collectLevels = 0, preview0 = 0, preview2 = 0;
            List<string> errors = new List<string>();
            foreach (LevelDefinition level in levels)
            {
                colorCounts.Add(level.Colors);
                GoalTracker goals = level.CreateGoalTracker();
                bool clear = false, collect = false;
                for (int g = 0; g < goals.Count; g++)
                {
                    clear |= goals[g] is ClearBlockerGoal;
                    collect |= goals[g] is CollectColorGoal;
                }

                if (clear) clearLevels++;
                if (collect) collectLevels++;
                if (level.Preview == 0) preview0++;
                else if (level.Preview == 2) preview2++;
                else errors.Add(level.Id + ": preview " + LevelFiles.Int(level.Preview) + " (yalnız 0 ya da 2 kullanılır)");
                if (level.ContinueMoves != 5) errors.Add(level.Id + ": continue " + LevelFiles.Int(level.ContinueMoves) + " (set genelinde 5)");
                if (level.Moves < 15 || level.Moves > 30) errors.Add(level.Id + ": moves " + LevelFiles.Int(level.Moves) + " makul aralıkta değil");
                if (level.Colors < 4) errors.Add(level.Id + ": colors " + LevelFiles.Int(level.Colors) + " < 4");
            }

            Assert.IsEmpty(errors, LevelFiles.Format(errors));
            Assert.IsTrue(colorCounts.Contains(4) && colorCounts.Contains(5), "hem 4 hem 5 renkli seviye olmalı");
            Assert.GreaterOrEqual(clearLevels, 2, "kutu hedefi en az 2 seviyede");
            Assert.GreaterOrEqual(collectLevels, 3, "renk toplama hedefi en az 3 seviyede");
            Assert.GreaterOrEqual(preview0, 1, "önizlemesiz (kontrol) en az bir seviye");
            Assert.GreaterOrEqual(preview2, 1, "önizlemeli en az bir seviye");
        }

        private static int CountCells(LevelDefinition level, int cellType)
        {
            int count = 0;
            for (int r = 0; r < level.Height; r++)
            {
                for (int c = 0; c < level.Width; c++)
                {
                    if (level.GetCell(r, c) == cellType) count++;
                }
            }

            return count;
        }

        private sealed class CultureScope : IDisposable
        {
            private readonly CultureInfo previous;
            private readonly CultureInfo previousUi;

            public CultureScope(string name)
            {
                previous = CultureInfo.CurrentCulture;
                previousUi = CultureInfo.CurrentUICulture;
                CultureInfo culture = new CultureInfo(name);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
            }

            public void Dispose()
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
            }
        }
    }
}
