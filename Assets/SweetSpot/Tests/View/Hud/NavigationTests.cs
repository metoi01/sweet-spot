using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Rules;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;
using SessionState = SweetSpot.Core.Session.SessionState;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Ana ekran → oyun → menü → ayarlar → geri gezintisi, kalıcı ayarlar ve küçük öğretici. Düğmeler gerçek <see cref="PressButton"/>
    /// yolundan (Activate) basılır; depo bellek içidir (oyuncunun PlayerPrefs'ine yazılmaz).
    /// </summary>
    public class NavigationTests
    {
        private static GameController Home(MemoryPreferenceStore prefs)
        {
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = prefs });
            c.RunUntilIdle(15f);
            return c;
        }

        private static MemoryPreferenceStore Seen()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            prefs.SetBool(PreferenceKeys.TutorialSeen, true);
            return prefs;
        }

        [Test]
        public void TheGame_OpensOnTheHomeScreen_AndPlayStartsTheLevel()
        {
            GameController c = Home(Seen());
            Assert.That(c.Page, Is.EqualTo(AppPage.Home));
            Assert.That(c.Menus.Home.IsVisible, Is.True, "ana ekran görünür");
            Assert.That(c.CanInput, Is.False, "ana ekrandayken hamle yapılamaz");
            SwapMove move = ViewFixtures.FirstMove(c.Session);
            Assert.That(c.OnSwapRequested(move.A, move.B), Is.False, "ana ekranın arkasındaki tahta oynanmaz");

            c.Menus.PlayButton.Activate();
            Assert.That(c.Page, Is.EqualTo(AppPage.Game));
            Assert.That(c.Tutorial.IsOpen, Is.False, "öğretici görüldüyse yeniden açılmaz");
            c.RunUntilIdle(15f);
            Assert.That(c.Menus.Home.IsVisible, Is.False, "ana ekran kapanır");
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing));
            Assert.That(c.CanInput, Is.True);
            move = ViewFixtures.FirstMove(c.Session);
            Assert.That(c.OnSwapRequested(move.A, move.B), Is.True, "Oyna'dan sonra hamle yapılır");
        }

        [Test]
        public void OnFirstPlay_TheTutorialOpensOnce_SkipSavesTheFlag_AndItNeverOpensOnItsOwnAgain()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            GameController first = Home(prefs);
            first.Menus.PlayButton.Activate();
            Assert.That(first.Tutorial.IsOpen, Is.True, "ilk Oyna'da öğretici açılır");
            Assert.That(first.CanInput, Is.True, "öğreticinin ilk adımında tahta oynanır (halkalı hamleyi oyuncu yapar)");
            Assert.That(prefs.Has(PreferenceKeys.TutorialSeen), Is.False, "henüz kaydedilmedi");

            first.Tutorial.SkipButton.Activate();
            Assert.That(first.Tutorial.IsOpen, Is.False);
            Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True, "Geç bayrağı kaydeder");
            first.RunUntilIdle(15f);
            Assert.That(first.CanInput, Is.True);

            GameController second = Home(prefs);
            second.Menus.PlayButton.Activate();
            Assert.That(second.Tutorial.IsOpen, Is.False, "bir sonraki açılışta öğretici kendiliğinden çıkmaz");
        }

        [Test]
        public void TutorialSteps_TellOnlyWhatTheLevelHas()
        {
            Assert.That(TutorialSteps.For(0, 0), Is.EqualTo(new[] { TutorialStep.Swap, TutorialStep.Moves }));
            Assert.That(TutorialSteps.For(1, 0), Is.EqualTo(new[] { TutorialStep.Swap, TutorialStep.Goals, TutorialStep.Moves }));
            Assert.That(TutorialSteps.For(0, 3), Is.EqualTo(new[] { TutorialStep.Swap, TutorialStep.Strip, TutorialStep.Moves }));
            Assert.That(TutorialSteps.Text(TutorialStep.Strip, 3), Does.Contain("sonraki 3 taş"));
        }

        [Test]
        public void TheSwapStep_MarksTwoNeighbouringCells_OfARealValidMove()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(15f);
            SwapMove move = ViewFixtures.FirstMove(c.Session);
            Rect pair = c.Board.CellsLocalBounds(move.A, move.B);
            float cell = c.Board.Geometry.Cell;
            Assert.That(pair.width * pair.height, Is.EqualTo(2f * cell * cell).Within(0.01f), "iki komşu hücre");
            Assert.That(pair.x, Is.EqualTo(c.Board.Geometry.OriginX + Mathf.Min(move.A.Column, move.B.Column) * cell).Within(0.01f));
            Assert.That(pair.y, Is.EqualTo(c.Board.Geometry.OriginY + Mathf.Min(move.A.Row, move.B.Row) * cell).Within(0.01f));
            Rect strip = c.Board.StripLocalBounds();
            Assert.That(strip.yMax, Is.LessThanOrEqualTo(c.Board.Geometry.OriginY), "şerit ızgaranın üstünde");
            Assert.That(strip.yMin, Is.GreaterThanOrEqualTo(0f), "halka kartın üstünden taşmaz (başlığa binmez)");
            Assert.That(strip.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(strip.xMax, Is.LessThanOrEqualTo(c.Board.Geometry.Width));        }

        [Test]
        public void HowToPlay_FromSettings_ReopensTheTutorial_EvenWhenSeen()
        {
            GameController c = Home(Seen());
            c.Menus.PlayButton.Activate();
            c.Hud.Menu.Activate();
            Assert.That(c.SettingsOpen, Is.True);
            c.Menus.SettingsHowToButton.Activate();
            Assert.That(c.SettingsOpen, Is.False);
            Assert.That(c.Tutorial.IsOpen, Is.True);
            Assert.That(c.Page, Is.EqualTo(AppPage.Game));

            GameController fromHome = Home(Seen());
            fromHome.Menus.HowToButton.Activate();
            Assert.That(fromHome.Page, Is.EqualTo(AppPage.Game), "öğretici oyun ekranının öğelerini gösterir");
            Assert.That(fromHome.Tutorial.IsOpen, Is.True);
        }

        [Test]
        public void MenuButton_OpensSettings_BackReturnsToTheGame_HomeGoesToTheHomeScreen()
        {
            GameController c = Home(Seen());
            c.Menus.PlayButton.Activate();
            c.RunUntilIdle(15f);
            c.Hud.Menu.Activate();
            Assert.That(c.SettingsOpen, Is.True);
            Assert.That(c.CanInput, Is.False, "ayarlar açıkken tahta oynanmaz");
            Assert.That(c.Menus.HomeButton.style.display.value, Is.EqualTo(DisplayStyle.Flex), "oyundan açılınca Ana ekran düğmesi var");
            c.Menus.BackButton.Activate();
            Assert.That(c.SettingsOpen, Is.False);
            Assert.That(c.Page, Is.EqualTo(AppPage.Game));
            c.RunUntilIdle(15f);
            Assert.That(c.CanInput, Is.True);

            c.Hud.Menu.Activate();
            c.Menus.HomeButton.Activate();
            Assert.That(c.Page, Is.EqualTo(AppPage.Home));
            Assert.That(c.Menus.Home.IsOpen, Is.True);
            Assert.That(c.CanInput, Is.False);

            c.Menus.SettingsButton.Activate();
            Assert.That(c.SettingsOpen, Is.True, "ana ekrandan da açılır");
            Assert.That(c.Menus.HomeButton.style.display.value, Is.EqualTo(DisplayStyle.None), "ana ekrandayken Ana ekran düğmesi gereksiz");
            c.Menus.BackButton.Activate();
            Assert.That(c.Page, Is.EqualTo(AppPage.Home), "Geri açıldığı sayfaya döner");
        }

        [Test]
        public void Settings_ArePersisted_AndReadBackByTheNextLaunch()
        {
            MemoryPreferenceStore prefs = Seen();
            GameController c = Home(prefs);
            c.Menus.SettingsButton.Activate();
            c.Menus.DarkSwitch.Toggle();
            c.Menus.ReducedSwitch.Toggle();
            Assert.That(prefs.GetBool(PreferenceKeys.DarkTheme, false), Is.True);
            Assert.That(prefs.GetBool(PreferenceKeys.ReducedMotion, false), Is.True);
            Assert.That(c.Screen.ClassListContains("theme-dark"), Is.True);
            Assert.That(c.Settings.ReducedMotion, Is.True);

            GameController next = Home(prefs);
            Assert.That(next.Screen.ClassListContains("theme-dark"), Is.True, "koyu tema bir sonraki açılışta da");
            Assert.That(next.Settings.ReducedMotion, Is.True, "hareketi azalt bir sonraki açılışta da");
            Assert.That(next.Menus.DarkSwitch.Value, Is.True);
            Assert.That(next.Menus.ReducedSwitch.Value, Is.True);

            next.Menus.DarkSwitch.Toggle();
            Assert.That(prefs.GetBool(PreferenceKeys.DarkTheme, true), Is.False, "kapatmak da kaydedilir");
        }

        [Test]
        public void ThePlayerPrefsStore_FallsBackToTheDefault_ForAMissingKey()
        {
            PlayerPrefsStore store = new PlayerPrefsStore();
            string key = "SweetSpot.Test.Missing." + System.Guid.NewGuid().ToString("N");
            Assert.That(store.GetBool(key, true), Is.True);
            Assert.That(store.GetBool(key, false), Is.False);
        }

        [Test]
        public void TheSwitches_LiveOnlyInTheSettingsPage_NotOnTheGameScreen()
        {
            GameController c = ViewFixtures.NewController();
            VisualElement column = c.Root.Q<VisualElement>("column");
            Assert.That(column.Query<SwitchControl>().ToList(), Is.Empty, "oyun ekranında anahtar yok");
            Assert.That(c.Root.Q<VisualElement>("settings-layer").Query<SwitchControl>().ToList().Count, Is.EqualTo(2));
            Assert.That(c.Root.Q<VisualElement>("hint"), Is.Null, "slogan/ipucu plakası yok");
        }

        [Test]
        public void Escape_OpensAndClosesSettings_InTheGame_AndSkipsTheTutorial()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            GameController c = Home(prefs);
            c.Menus.PlayButton.Activate();
            Assert.That(c.HandleEscape(), Is.True);
            Assert.That(c.Tutorial.IsOpen, Is.False, "Esc öğreticiyi geçer");
            Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True);
            Assert.That(c.HandleEscape(), Is.True);
            Assert.That(c.SettingsOpen, Is.True, "oyunda Esc ayarları açar");
            Assert.That(c.HandleEscape(), Is.True);
            Assert.That(c.SettingsOpen, Is.False, "ayarlarda Esc kapatır");
        }

        [Test]
        public void OnlyTheFrontPage_TakesKeyboardFocus()
        {
            GameController c = Home(Seen());
            Assert.That(c.Board.focusable, Is.False, "ana ekranın arkasındaki tahta Tab ile odak almaz");
            Assert.That(c.Hud.Menu.Element.focusable, Is.False);
            c.Menus.PlayButton.Activate();
            Assert.That(c.Board.focusable, Is.True);
            Assert.That(c.Hud.Menu.Element.focusable, Is.True);
            c.Hud.Menu.Activate();
            Assert.That(c.Board.focusable, Is.False, "ayarlar açıkken tahta odak almaz");
        }

        [Test]
        public void WithReducedMotion_TheSettingsPanelArrivesWithoutTravel()
        {
            GameController c = Home(Seen());
            c.Settings.ReducedMotion = true;
            c.Menus.SettingsButton.Activate();
            c.Tick(1f / 60f);
            VisualElement panel = c.Root.Q<VisualElement>("settings-sheet");
            Assert.That(panel.style.translate.value.y.value, Is.EqualTo(0f).Within(0.5f), "konum anında yerinde");
        }

        [Test]
        public void TheMenuButton_PressesLikeEveryButton_ScaleDownThenBack()
        {
            GameController c = ViewFixtures.NewController();
            c.Hud.Menu.Press();
            Assert.That(c.Hud.Menu.Motion.Scale.Target, Is.EqualTo(PressButton.PressedScale));
            c.Hud.Menu.Release();
            Assert.That(c.Hud.Menu.Motion.Scale.Target, Is.EqualTo(1f));
        }

        [Test]
        public void FitBoard_OnALandscapeWindow_UsesTheHeight_AndTheTopBarFollowsTheBoard()
        {
            GameController c = ViewFixtures.NewController();
            c.FitBoard(900f, 560f);
            BoardGeometryCheck(c, 900f, 560f);
            Assert.That(c.Board.Geometry.Height, Is.GreaterThan(560f * 0.9f), "yatayda tahta yüksekliği doldurur");
            Assert.That(c.Hud.Topbar.style.maxWidth.value.value, Is.EqualTo(c.Board.Geometry.Width).Within(0.01f), "üst çubuk tahta genişliğinde");

            c.FitBoard(358f, 620f);
            Assert.That(c.Board.Geometry.Width, Is.GreaterThan(358f * 0.9f), "telefonda tahta genişliği doldurur");
            Assert.That(c.Hud.Topbar.style.maxWidth.value.value, Is.EqualTo(c.Board.Geometry.Width).Within(0.01f));
        }

        private static void BoardGeometryCheck(GameController c, float w, float h)
        {
            Assert.That(c.Board.Geometry.Width, Is.LessThanOrEqualTo(w));
            Assert.That(c.Board.Geometry.Height, Is.LessThanOrEqualTo(h));
        }
    }
}
