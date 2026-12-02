using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.UIElements;
using SweetSpot.Core.Events;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Öğretici oynatarak öğretir: ilk adımda oyuncu halkalı iki taşı kendisi değiştirir (adım hamle yapılana dek ilerlemez, başka hamle
    /// yumuşakça reddedilir), sonraki adımlar o hamlenin gerçek sonucunu anlatır; "Geç" her adımda çalışır; bitince gerçek seviye tazedir
    /// (öğretici hamlesi seviyeden hamle harcamaz); kesilen oyun öğreticiden sonra kaldığı yerden sürer.
    /// </summary>
    public class TutorialTests
    {
        private static GameController FirstPlay(MemoryPreferenceStore prefs)
        {
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = prefs });
            c.RunUntilIdle(15f);
            c.Menus.PlayButton.Activate();
            c.RunUntilIdle(15f);
            Assert.That(c.Tutorial.IsOpen, Is.True, "ilk Oyna'da öğretici");
            Assert.That(c.Lesson, Is.Not.Null, "öğretilecek hamle seçildi");
            return c;
        }

        private static BoardSnapshot FreshBoard()
        {
            GameController fresh = ViewFixtures.NewController();
            return fresh.Session.Snapshot();
        }

        private static void PlayTheLesson(GameController c)
        {
            SwapMove m = c.Lesson.Move;
            Assert.That(c.OnSwapRequested(m.B, m.A), Is.True, "halkalı çift (iki yönde de) kabul edilir");
            c.RunUntilIdle(30f);
        }

        [Test]
        public void StepOne_WaitsForThePlayersMove_AndHasNoNextButton()
        {
            GameController c = FirstPlay(new MemoryPreferenceStore());
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Swap));
            Assert.That(c.Tutorial.Text, Is.EqualTo(Strings.TutorialSwap));
            Assert.That(c.Tutorial.NextButton.style.display.value, Is.EqualTo(DisplayStyle.None), "ilk adımda İleri yok: hamle yapılmalı");
            Assert.That(c.Tutorial.SkipButton.style.display.value, Is.Not.EqualTo(DisplayStyle.None), "Geç görünür");
            Assert.That(c.CanInput, Is.True, "tahta oynanır");
            c.Tutorial.Next();
            c.RunUntilIdle(10f);
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Swap), "hamle yapılmadan adım geçmez");
            Assert.That(c.Session.MovesLeft, Is.EqualTo(c.Session.Level.Moves));
        }

        [Test]
        public void AnotherMove_IsSoftlyRejected_WithAHint_AndCostsNothing()
        {
            GameController c = FirstPlay(new MemoryPreferenceStore());
            SwapMove other = default(SwapMove);
            bool found = false;
            foreach (SwapMove m in c.Session.GetValidMoves())
            {
                if (c.Lesson.IsTheMove(m.A, m.B)) continue;
                other = m;
                found = true;
                break;
            }

            Assert.That(found, Is.True, "test önkoşulu: başka geçerli hamle var");
            BoardSnapshot before = c.Session.Snapshot();
            Assert.That(c.OnSwapRequested(other.A, other.B), Is.False, "başka (geçerli de olsa) hamle reddedilir");
            Assert.That(c.Tutorial.Text, Is.EqualTo(Strings.TutorialSwapHint), "kısa, net ipucu");
            c.RunUntilIdle(10f);
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Swap));
            Assert.That(c.Session.MovesLeft, Is.EqualTo(c.Session.Level.Moves), "hamle harcanmaz");
            Assert.That(c.Session.Snapshot().Equals(before), Is.True, "tahta değişmez");
            Assert.That(ViewFixtures.Diff(c), Is.Null, "görünür tahta çekirdekle aynı (taşlar geri sekti)");
        }

        [Test]
        public void TheRealMove_PlaysForReal_ThenTheStepsTellItsRealResult()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            GameController c = FirstPlay(prefs);
            int moves = c.Session.MovesLeft;
            PlayTheLesson(c);
            Assert.That(c.Session.MovesLeft, Is.EqualTo(moves - 1), "gerçek eşleşme, gerçek hamle (alıştırma oturumunda)");
            Assert.That(ViewFixtures.Diff(c), Is.Null, "eşleşme ve düşme gerçekten oynadı");
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Goals), "oynatma bitince sonraki adım");
            Assert.That(c.Tutorial.NextButton.style.display.value, Is.EqualTo(DisplayStyle.Flex));

            TutorialLesson l = c.Lesson;
            Assert.That(l.Played, Is.True);
            Assert.That(l.GoalIndex, Is.GreaterThanOrEqualTo(0), "demo seviyesinde seçilen hamle bir hedefi ilerletir");
            Assert.That(c.Hud.GoalRemaining(l.GoalIndex), Is.EqualTo(l.GoalRemaining), "anlatılan kalan, çipte görünen kalan");
            Assert.That(c.Tutorial.Text, Is.EqualTo(Strings.TutorialGoalsAfter(l.GoalPieceId, l.GoalKind == SweetSpot.Core.Goals.GoalKind.ClearBlocker, l.GoalCollected, l.GoalRemaining)));

            c.Tutorial.NextButton.Activate();
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Strip));
            Assert.That(l.ShownAndFell, Is.GreaterThan(0), "düşen taşlardan en az biri şeritte önceden görünüyordu");
            Assert.That(c.Tutorial.Text, Is.EqualTo(Strings.TutorialStripAfter(c.Board.PreviewDepth, l.ShownAndFell)));

            c.Tutorial.NextButton.Activate();
            Assert.That(c.Tutorial.Current, Is.EqualTo(TutorialStep.Moves));
            Assert.That(c.Tutorial.Text, Is.EqualTo(Strings.TutorialMovesAfter(moves - 1, false)));
            Assert.That(c.Tutorial.NextButton.Text, Is.EqualTo(Strings.Begin));
            c.Tutorial.NextButton.Activate();

            Assert.That(c.Tutorial.IsOpen, Is.False);
            Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True, "bitirmek bayrağı kaydeder");
            Assert.That(c.Session.MovesLeft, Is.EqualTo(c.Session.Level.Moves), "öğretici hamlesi seviyeden hamle harcamaz");
            Assert.That(c.Session.Snapshot().Equals(FreshBoard()), Is.True, "gerçek seviye taze başlar");
            Assert.That(c.Ledger.AttemptIndex, Is.EqualTo(0), "öğretici bir deneme sayılmaz");
            c.RunUntilIdle(15f);
            Assert.That(ViewFixtures.Diff(c), Is.Null);
            Assert.That(c.CanInput, Is.True);
        }

        [Test]
        public void Skip_WorksOnEveryStep_SavesTheFlag_AndTheLevelIsFresh()
        {
            for (int step = 0; step < 4; step++)
            {
                MemoryPreferenceStore prefs = new MemoryPreferenceStore();
                GameController c = FirstPlay(prefs);
                if (step > 0) PlayTheLesson(c);
                for (int k = 1; k < step; k++) c.Tutorial.NextButton.Activate();
                Assert.That(c.Tutorial.Index, Is.EqualTo(step), "adım " + step);
                c.Tutorial.SkipButton.Activate();
                Assert.That(c.Tutorial.IsOpen, Is.False, "Geç adım " + step + "'te çalışır");
                Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True);
                Assert.That(c.Session.MovesLeft, Is.EqualTo(c.Session.Level.Moves), "adım " + step + ": seviye taze");
                Assert.That(c.Session.Snapshot().Equals(FreshBoard()), Is.True, "adım " + step + ": tahta taze");
            }
        }

        [Test]
        public void Escape_DuringTheMoveStep_SkipsAndSavesTheFlag()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            GameController c = FirstPlay(prefs);
            Assert.That(c.HandleEscape(), Is.True);
            Assert.That(c.Tutorial.IsOpen, Is.False);
            Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True);
        }

        [Test]
        public void TheLesson_ClaimsOnlyWhatTheEventsShow_SpawnByPreviewSlot()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(15f);
            GameSession probe = c.Session.Clone();
            TutorialLesson lesson = TutorialLesson.Plan(probe);
            List<List<int>> shown = new List<List<int>>();
            for (int col = 0; col < probe.Level.Width; col++) shown.Add(new List<int>(probe.GetPreview(col)));
            MoveResult result = probe.TrySwap(lesson.Move.A, lesson.Move.B);
            lesson.Learn(result, probe);

            // Bağımsız sayım: her sütunda bu hamlenin k. düşen taşı, hamleden önce şeridin k. yuvasında gösterilen mi.
            int[] k = new int[probe.Level.Width];
            int matches = 0;
            int spawns = 0;
            foreach (BoardEvent e in result.Events)
            {
                SpawnEvent s = e as SpawnEvent;
                if (s == null) continue;
                spawns++;
                int slot = k[s.Column]++;
                if (slot < probe.PreviewDepth && shown[s.Column][slot] == s.PieceType) matches++;
            }

            Assert.That(spawns, Is.GreaterThan(0));
            Assert.That(lesson.ShownAndFell, Is.EqualTo(matches));
            Assert.That(lesson.ShownAndFell, Is.LessThanOrEqualTo(spawns));
            Assert.That(lesson.MovesAfter, Is.EqualTo(probe.MovesLeft));
        }

        /// <summary>Önizlemesi yalan söyleyen dolum kaynağı (yalnız test): Peek her zaman başka bir renk gösterir, Take gerçeğini verir.</summary>
        private sealed class LyingRefill : IRefillSource
        {
            private readonly IRefillSource inner;
            private readonly int a;
            private readonly int b;

            public LyingRefill(IRefillSource inner, int a, int b)
            {
                this.inner = inner;
                this.a = a;
                this.b = b;
            }

            public int Take(int column, out int queueIndex) => inner.Take(column, out queueIndex);

            public int Taken(int column) => inner.Taken(column);

            public int Peek(int column, int offset) => inner.Peek(column, offset) == a ? b : a;

            public IRefillSource Clone() => new LyingRefill(inner.Clone(), a, b);
        }

        [Test]
        public void WithAPreviewThatDoesNotMatchTheFall_TheStripStepClaimsNothing()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            LevelDefinition level = LevelTextParser.Parse(DemoLevel.Text, pieces);
            int red, green, blue, yellow, purple;
            pieces.TryGetById(DefaultPieces.RedId, out red);
            pieces.TryGetById(DefaultPieces.GreenId, out green);
            pieces.TryGetById(DefaultPieces.BlueId, out blue);
            pieces.TryGetById(DefaultPieces.YellowId, out yellow);
            pieces.TryGetById(DefaultPieces.PurpleId, out purple);
            RefillQueue honest = new RefillQueue(20261129, new[] { red, green, blue, yellow, purple }, level.Width);
            GameSession session = new GameSession(level, 20261129, pieces, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), new LossStreakSignals(),
                AttemptHistory.First, new LyingRefill(honest, red, green));
            TutorialLesson lesson = TutorialLesson.Plan(session);
            MoveResult result = session.TrySwap(lesson.Move.A, lesson.Move.B);
            lesson.Learn(result, session);
            bool spawned = false;
            foreach (BoardEvent e in result.Events) spawned |= e is SpawnEvent;
            Assert.That(spawned, Is.True, "test önkoşulu: taş düştü");
            Assert.That(lesson.ShownAndFell, Is.EqualTo(0), "gösterilenle düşen farklıysa sayılmaz");
            Assert.That(TutorialSteps.Text(TutorialStep.Strip, 2, lesson, false), Is.EqualTo(Strings.TutorialStrip(2)), "metin 'önceden görünüyordu' demez");
        }

        [Test]
        public void HowToPlay_InTheMiddleOfAGame_ResumesThatGameAfterwards()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            prefs.SetBool(PreferenceKeys.TutorialSeen, true);
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = prefs });
            c.Menus.PlayButton.Activate();
            c.RunUntilIdle(15f);
            SwapMove move = ViewFixtures.FirstMove(c.Session);
            Assert.That(c.OnSwapRequested(move.A, move.B), Is.True);
            c.RunUntilIdle(30f);
            GameSession game = c.Session;
            int left = game.MovesLeft;
            BoardSnapshot board = game.Snapshot();

            c.Hud.Menu.Activate();
            c.Menus.SettingsHowToButton.Activate();
            Assert.That(c.Tutorial.IsOpen, Is.True);
            Assert.That(c.Session, Is.Not.SameAs(game), "öğretici kendi alıştırma oturumunda");
            PlayTheLesson(c);
            c.Tutorial.SkipButton.Activate();
            Assert.That(c.Session, Is.SameAs(game), "kesilen oyun geri gelir");
            Assert.That(c.Session.MovesLeft, Is.EqualTo(left));
            Assert.That(c.Session.Snapshot().Equals(board), Is.True);
            c.RunUntilIdle(15f);
            Assert.That(ViewFixtures.Diff(c), Is.Null, "görünür tahta geri gelen oyunla aynı");
            Assert.That(c.InProgress, Is.True);
        }
    }
}
