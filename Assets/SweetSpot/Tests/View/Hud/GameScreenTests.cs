using NUnit.Framework;
using UnityEngine;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.Hud;
using SweetSpot.View.InputHandling;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Tahta odağı ve oyun ekranı davranışları: tahta telefonda genişliği, yatay pencerede yüksekliği doldurur; HUD ölçeği tahtayla büyür;
    /// oyun perdesi oynanırken gelir (ana ekranda ve ayarlarda gider; reduced-motion'da anında); Esc seçim yoksa ayarları açar; "Oyna"
    /// sürmekte olan oyunu kaldığı yerden sürdürür; öğretici kartı yatay ekranda tahtayı örtmez.
    /// </summary>
    public class GameScreenTests
    {
        private static MemoryPreferenceStore Seen()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            prefs.SetBool(PreferenceKeys.TutorialSeen, true);
            return prefs;
        }

        [Test]
        public void OnAPhone_TheBoardTakesTheColumnWidth_AndTheChipsSitAboveIt()
        {
            GameController c = ViewFixtures.NewController();
            c.ApplyOrientation(390f, 844f);
            Assert.That(c.Wide, Is.False);
            Assert.That(c.Hud.Topbar.parent, Is.SameAs(c.Hud.Stage), "telefonda çipler tahtayla aynı grupta");
            Assert.That(c.Hud.Stage.IndexOf(c.Hud.Topbar), Is.EqualTo(0));
            UssSheet uss = UssSheet.LoadTheme();
            string[] pad = uss.Get(".screen", "padding").Split(' ');
            float column = 390f - UssSheet.ParsePx(pad[1]) - UssSheet.ParsePx(pad[3]);
            c.FitBoard(column, 640f);
            Assert.That(c.Board.Geometry.Width, Is.GreaterThanOrEqualTo(375f), "tahta 390 px telefonda sütunu doldurur (önceki tur 370, ilk hali 350 px)");
            Assert.That(c.HudLevel, Is.EqualTo(0));
            Assert.That(uss.Get(".stage", "justify-content"), Is.EqualTo("center"), "grup kalan yüksekliğin ortasında");
            Assert.That(uss.Get(".toast", "position"), Is.EqualTo("absolute"),
                "zincir satırı yer tutmaz: grubun üstündeki ve altındaki boşluk eşit (tek boşluk birimi)");
            Assert.That(c.Hud.Playfield.IndexOf(c.Hud.BoardHost), Is.EqualTo(1), "açıklama ve tahta tek blok");
        }

        [Test]
        public void OnALandscapeWindow_TheChipsMoveBesideTheBoard_AndTheBoardFillsTheHeight()
        {
            GameController c = ViewFixtures.NewController();
            c.ApplyOrientation(949f, 730f);
            Assert.That(c.Wide, Is.True);
            Assert.That(c.Screen.ClassListContains("screen--wide"), Is.True);
            Assert.That(c.Hud.Topbar.parent.name, Is.EqualTo("side"), "çipler HUD sütununda");
            c.FitBoard(600f, 680f);
            Assert.That(c.Board.Geometry.Height, Is.GreaterThan(680f * 0.97f), "tahta yüksekliği doldurur");
            Assert.That(c.Hud.Stage.style.maxWidth.value.value, Is.EqualTo(c.Board.Geometry.Width).Within(1f), "sahne tahta genişliğinde: grup ortalanır");
            Assert.That(c.HudLevel, Is.EqualTo(1), "kare ~59 px: HUD bir basamak büyük");

            c.FitBoard(1200f, 1000f);
            Assert.That(c.HudLevel, Is.EqualTo(2), "1920x1080'de HUD en büyük basamakta");
            Assert.That(c.Screen.ClassListContains("hud-xl"), Is.True);

            c.ApplyOrientation(390f, 844f);
            Assert.That(c.Hud.Topbar.parent, Is.SameAs(c.Hud.Stage), "dikeye dönünce çipler geri gelir");
        }

        [Test]
        public void HudLevel_HasHysteresis_SoTheLayoutDoesNotFlicker()
        {
            GameController c = ViewFixtures.NewController();
            c.FitBoard(560f, 1000f);
            int up = c.HudLevel;
            Assert.That(up, Is.EqualTo(1));
            float cell = c.Board.Geometry.Cell;
            c.FitBoard((GameController.HudLargeCell - 2f) * 10f, 1000f);
            Assert.That(c.HudLevel, Is.EqualTo(1), "eşiğin hemen altında basamak korunur (" + cell + ")");
            c.FitBoard((GameController.HudLargeCell - 10f) * 10f, 1000f);
            Assert.That(c.HudLevel, Is.EqualTo(0));
        }

        [Test]
        public void InTheTutorial_OnAPhone_TheGroupGathersAtTheTop_SoTheCardFitsBelowTheBoard()
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = prefs });
            c.ApplyOrientation(390f, 844f);
            c.Menus.PlayButton.Activate();
            Assert.That(c.Tutorial.IsOpen, Is.True);
            Assert.That(c.Compact, Is.True, "öğretici açıkken grup üste toplanır");
            c.Tutorial.SkipButton.Activate();
            Assert.That(c.Compact, Is.False, "öğretici kapanınca boşluk yeniden eşit dağılır");
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".tutorial-compact .stage", "justify-content"), Is.EqualTo("flex-start"));

            GameController wide = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = new MemoryPreferenceStore() });
            wide.ApplyOrientation(1280f, 800f);
            wide.Menus.PlayButton.Activate();
            Assert.That(wide.Compact, Is.False, "yatay ekranda kart tahtanın yanında: yerleşim değişmez");
        }

        [Test]
        public void OnAWideScreen_ChipsAreContentWide_TheLogoFillsTheColumn_AndThePlayfieldHasEqualMargins()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".screen--wide .topbar", "align-items"), Is.EqualTo("flex-start"), "çipler içerik genişliğinde (tam genişlik plaka değil)");
            Assert.That(uss.Get(".screen--wide .goals", "align-items"), Is.EqualTo("flex-start"));
            Assert.That(uss.Get(".screen--wide .stage", "padding-top"), Is.EqualTo(uss.Get(".screen--wide .stage", "padding-bottom")), "üst ve alt pay eşit");
            Assert.That(UssSheet.ParsePx(uss.Get(".screen--wide .stage", "padding-top")), Is.GreaterThanOrEqualTo(16f), "şerit üst kenara yapışmaz");
            UiItemData logo = GameArt.UiItem("logo");
            float aspect = logo.width / (float)logo.height;
            foreach (string level in new[] { "", ".hud-l", ".hud-xl" })
            {
                float side = UssSheet.ParsePx(uss.Get(".screen--wide" + level + " .side", "width"));
                float margin = UssSheet.ParsePx(uss.Get(".screen--wide" + level + " .title", "margin-right") ?? uss.Get(".screen--wide .title", "margin-right"));
                float height = UssSheet.ParsePx(uss.Get(".screen--wide" + level + " .title", "height") ?? uss.Get(".screen--wide .title", "height"));
                string menuSel = level == "" ? ".menu-button" : level + " .menu-button";
                float menu = UssSheet.ParsePx(uss.Get(menuSel, "width"));
                Assert.That(margin, Is.GreaterThanOrEqualTo(menu + 8f), level + ": menü düğmesi logonun sağına sığar");
                Assert.That(height * aspect, Is.EqualTo(side - margin).Within(4f), level + ": logo sütun genişliğini doldurur (" + (height * aspect) + " / " + (side - margin) + ")");
            }
        }

        [Test]
        public void TheHud_GrowsInTwoSteps_InTheTheme()
        {
            UssSheet uss = UssSheet.LoadTheme();
            float a = UssSheet.ParsePx(uss.Get(".chip", "height"));
            float b = UssSheet.ParsePx(uss.Get(".hud-l .chip", "height"));
            float x = UssSheet.ParsePx(uss.Get(".hud-xl .chip", "height"));
            Assert.That(a, Is.LessThan(b));
            Assert.That(b, Is.LessThan(x));
            Assert.That(UssSheet.ParsePx(uss.Get(".hud-xl .chip__value", "font-size")), Is.GreaterThan(UssSheet.ParsePx(uss.Get(".chip__value", "font-size"))));
        }

        [Test]
        public void TheVeil_ComesWithPlay_LeavesOnHomeAndSettings_ByASpring()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = Seen() });
            c.RunUntilIdle(15f);
            Assert.That(c.VeilTarget, Is.EqualTo(0f), "ana ekranda arka plan canlı");
            Assert.That(c.VeilOpacity, Is.EqualTo(0f).Within(0.01f));
            c.Menus.PlayButton.Activate();
            Assert.That(c.VeilTarget, Is.EqualTo(1f), "oynarken arka plan geri çekilir");
            c.Tick(1f / 60f);
            float early = c.VeilOpacity;
            Assert.That(early, Is.GreaterThan(0f).And.LessThan(0.5f), "yay: ilk karede yolun başında (anlık değil)");
            c.RunUntilIdle(15f);
            Assert.That(c.VeilOpacity, Is.EqualTo(1f).Within(0.01f));
            c.Hud.Menu.Activate();
            Assert.That(c.VeilTarget, Is.EqualTo(0f), "ayarlarda arka plan canlı");
            c.Menus.BackButton.Activate();
            Assert.That(c.VeilTarget, Is.EqualTo(1f));
        }

        [Test]
        public void WithReducedMotion_TheVeilArrivesAtOnce()
        {
            MemoryPreferenceStore prefs = Seen();
            prefs.SetBool(PreferenceKeys.ReducedMotion, true);
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = prefs });
            c.Menus.PlayButton.Activate();
            Assert.That(c.VeilOpacity, Is.EqualTo(1f), "reduced-motion: perde anında");
        }

        [Test]
        public void TheVeil_IsAQuietFlatTint_InBothThemes()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".veil", "background-color"), Is.EqualTo("var(--color-veil)"));
            Assert.That(uss.Get(".veil", "background-image"), Is.Null, "süs yok: düz renk");
            foreach (bool dark in new[] { false, true })
            {
                Color veil = UssSheet.ParseColor(UssSheet.Resolve("var(--color-veil)", uss.Tokens(dark)));
                Assert.That(veil.a, Is.InRange(0.3f, 0.65f), "ince bir örtü: arka plan görünür kalır");
            }
        }

        [Test]
        public void Escape_WithoutASelection_IsLeftToTheScreen_WhichOpensTheSettings()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(10f);
            BoardInputHandler input = c.Input;
            Assert.That(input.HandleKey(KeyCode.Escape), Is.False, "seçim yokken tahta Esc'yi tüketmez");
            input.HandleKey(KeyCode.RightArrow);
            input.HandleKey(KeyCode.Space);
            Assert.That(c.Cursor.Selected.HasValue, Is.True);
            Assert.That(input.HandleKey(KeyCode.Escape), Is.True, "seçim varken Esc önce seçimi iptal eder");
            Assert.That(c.Cursor.Selected.HasValue, Is.False);
            Assert.That(input.HandleKey(KeyCode.Escape), Is.False);
            Assert.That(c.HandleEscape(), Is.True);
            Assert.That(c.SettingsOpen, Is.True, "ardından kök ayarları açar");
        }

        [Test]
        public void Play_AfterGoingHome_ResumesTheGameInProgress()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = Seen() });
            c.Menus.PlayButton.Activate();
            c.RunUntilIdle(15f);
            Assert.That(c.InProgress, Is.False, "hamle yapılmadan oyun 'sürüyor' sayılmaz");
            SwapMove move = ViewFixtures.FirstMove(c.Session);
            c.OnSwapRequested(move.A, move.B);
            c.RunUntilIdle(30f);
            GameSession game = c.Session;
            int left = game.MovesLeft;
            c.GoHome();
            Assert.That(c.Menus.PlayButton.Text, Is.EqualTo(Strings.Resume), "ana ekran devam edileceğini söyler");
            c.Menus.PlayButton.Activate();
            Assert.That(c.Session, Is.SameAs(game), "ilerleme sessizce gitmez");
            Assert.That(c.Session.MovesLeft, Is.EqualTo(left));
            c.RunUntilIdle(10f);
            Assert.That(c.CanInput, Is.True);
        }

        private const string OneMoveLevel = "id: one\nmoves: 1\ncontinue: 0\ncolors: 5\npreview: 2\ngoal: collect red 40\ngrid:\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n";

        [Test]
        public void Play_AfterAFinishedGame_StartsANewLevel()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { ShowHome = true, Preferences = Seen(), LevelText = OneMoveLevel, Policy = PolicyChoice.None });
            c.Menus.PlayButton.Activate();
            c.RunUntilIdle(15f);
            SwapMove move = ViewFixtures.FirstMove(c.Session);
            c.OnSwapRequested(move.A, move.B);
            c.RunUntilIdle(30f);
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Lost), "test önkoşulu: seviye bitti");
            GameSession ended = c.Session;
            c.GoHome();
            Assert.That(c.Menus.PlayButton.Text, Is.EqualTo(Strings.Play));
            c.Menus.PlayButton.Activate();
            Assert.That(c.Session, Is.Not.SameAs(ended), "biten oyunun yerine yeni seviye");
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing));
        }

        [Test]
        public void OnALandscapeScreen_TheTutorialCardSitsBesideTheBoard_NeverOverIt()
        {
            Vector2 layer = new Vector2(949f, 730f);
            Rect board = new Rect(330f, 20f, 560f, 690f);
            Rect bottomRows = new Rect(400f, 600f, 120f, 60f);
            TutorialView.CardPlacement p = TutorialView.PlaceCard(layer, board, bottomRows, 200f);
            Assert.That(p.Beside, Is.True);
            Rect card = new Rect(p.X, p.Y, p.Width, 200f);
            Assert.That(card.Overlaps(board), Is.False, "kart tahtayı örtmez");
            Assert.That(card.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(card.yMax, Is.LessThanOrEqualTo(layer.y));
            Assert.That(p.Width, Is.GreaterThanOrEqualTo(TutorialView.MinSideCardWidth));

            // Yandaki HUD sütununu da örtmez (logo ve çipler), altında yer varsa alta iner.
            Rect hud = new Rect(40f, 230f, 290f, 260f);
            TutorialView.CardPlacement q = TutorialView.PlaceCard(layer, board, new Rect(400f, 300f, 120f, 60f), 180f, hud);
            Rect qCard = new Rect(q.X, q.Y, q.Width, 180f);
            Assert.That(qCard.Overlaps(hud), Is.False, "kart HUD'u örtmez");
            Assert.That(qCard.Overlaps(board), Is.False);
            Assert.That(qCard.yMax, Is.LessThanOrEqualTo(layer.y));

            // Dikey telefonda yan yer yok: kart tahtanın dışına, sığdığı yarıya (önce alta) gider; hedef nerede olursa olsun tahtayı örtmez.
            Vector2 phoneLayer = new Vector2(390f, 844f);
            Rect phoneBoard = new Rect(6f, 170f, 378f, 431f);
            foreach (Rect target in new[] { new Rect(50f, 260f, 76f, 38f), new Rect(50f, 560f, 76f, 38f), new Rect(20f, 100f, 120f, 44f) })
            {
                TutorialView.CardPlacement phone = TutorialView.PlaceCard(phoneLayer, phoneBoard, target, 170f);
                Assert.That(phone.Beside, Is.False);
                Assert.That(phone.OnTop, Is.False, "altta yer var: kart altta");
                Rect phoneCard = new Rect(0f, phoneLayer.y - 12f - 170f, 390f, 170f);
                Assert.That(phoneCard.Overlaps(phoneBoard), Is.False, "kart tahta çerçevesini örtmez");
            }

            // Altta yer yoksa ve üstte varsa kart üste.
            TutorialView.CardPlacement high = TutorialView.PlaceCard(phoneLayer, new Rect(6f, 300f, 378f, 431f), new Rect(50f, 400f, 76f, 38f), 170f);
            Assert.That(high.OnTop, Is.True);
        }
    }
}
