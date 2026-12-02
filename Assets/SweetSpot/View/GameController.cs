using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.BoardView;
using SweetSpot.View.Hud;
using SweetSpot.View.InputHandling;
using SweetSpot.View.Springs;

namespace SweetSpot.View
{
    /// <summary>Ana sayfa: ana ekran ya da oyun. Ayarlar ve öğretici bunların üstünde açılan katmanlardır.</summary>
    public enum AppPage
    {
        Home = 0,
        Game = 1
    }

    public enum PolicyChoice
    {
        FrustrationGated = 0,
        FixedExtraMoves = 1,
        RewardedAd = 2,
        None = 3
    }

    /// <summary>Oyunun başlangıç ayarları (sahne bileşeni ya da test doldurur).</summary>
    public sealed class GameConfig
    {
        public string LevelText = DemoLevel.Text;
        public long Seed = 20261129;
        public PolicyChoice Policy = PolicyChoice.FrustrationGated;

        /// <summary>Verilirse Policy yerine bu politika kullanılır (test ve ekran görüntüsü için).</summary>
        public IRescuePolicy PolicyOverride;

        public int StartingLossStreak;
        public ITileSkin Skin;
        public string PriceLabel = Strings.PricePlaceholder;
        public bool StartDark;

        /// <summary>Hedef çiplerinin veri kaynağı; null ise <see cref="SessionGoalChipSource"/> (Core'un salt okunur GoalInfo API'si).</summary>
        public IGoalChipSource GoalSource;

        /// <summary>
        /// true: oyun ana ekranla açılır ("Oyna" seviyeyi başlatır). Sahne (GameBootstrap) true verir; false (varsayılan) doğrudan oyun
        /// ekranıyla açar (oynatma ve görünüm testleri, ekran görüntüsü alıcısının oyun kareleri).
        /// </summary>
        public bool ShowHome;

        /// <summary>Kalıcı ayarlar (hareketi azalt, koyu tema, öğretici görüldü). null: bellek içi depo (PlayerPrefs'e dokunulmaz).</summary>
        public IPreferenceStore Preferences;
    }

    /// <summary>
    /// Oyunun düz C# denetleyicisi (MonoBehaviour yok): oturum, tahta, HUD, alt sayfa, girdi ve oynatıcıyı birbirine bağlar.
    /// Oturum hamleyi eşzamanlı çözer; olaylar <see cref="BeatPlanner"/> ile vuruşlara bölünüp <see cref="BeatSequencer"/> ile
    /// yaylardan gelen durum kapılarıyla oynatılır. Yeni dokunuş oynatma sürerken gelirse kalan vuruşlar hızlanır, yaylar hızlarını korur.
    /// </summary>
    public sealed class GameController : IBeatHandler
    {
        private readonly VisualElement root;
        private readonly VisualElement screen;
        private readonly GameConfig config;
        private readonly MotionSettings settings = new MotionSettings();
        private readonly InputModality modality = new InputModality();
        private readonly ITileSkin skin;
        private readonly HudPresenter hud;
        private readonly BoardPresenter board;
        private readonly SheetView sheet;
        private readonly BeatSequencer sequencer;
        private readonly AttemptLedger ledger;
        private readonly IPreferenceStore preferences;
        private readonly MenuScreens menus;
        private readonly TutorialView tutorial;
        private readonly VisualElement side;
        private readonly VisualElement veil;
        private readonly ElementMotion veilMotion;
        private AppPage page = AppPage.Game;

        private readonly PieceRegistry pieces = DefaultPieces.CreateRegistry();
        private readonly BoosterRecipeRegistry recipes = DefaultPieces.CreateRecipes();
        private GameSession session;
        private BoardCursor cursor;
        private BoardInputHandler input;
        private bool freeRescueTaken;
        private bool progressed;
        private bool disposed;
        private bool wide;
        private int hudLevel;

        // Öğretici: kendi alıştırma oturumunda oynanır; kesilen oyun (varsa) burada bekler ve öğretici bitince geri gelir.
        private GameSession suspended;
        private bool suspendedFreeRescue;
        private bool suspendedProgressed;
        private TutorialLesson lesson;
        private bool lessonPlaying;
        private bool tutorialResumes;

        public GameController(VisualElement root, GameConfig config)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.config = config ?? new GameConfig();
            screen = root.Q<VisualElement>("screen") ?? root;
            skin = this.config.Skin ?? new SpriteTileSkin();
            ledger = new AttemptLedger(this.config.StartingLossStreak);

            // Renk token'ları .screen üzerinde tanımlıdır; stil çözüldükçe (ilk açılış, tema değişimi) skin renklerini oradan okur.
            screen.RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
            // Ekran oranı: yatay pencerede HUD tahtanın yanına geçer (ApplyOrientation).
            screen.RegisterCallback<GeometryChangedEvent>(OnScreenGeometry);
            hud = new HudPresenter(root, settings, modality, skin);
            board = new BoardPresenter(skin, settings);
            hud.BoardHost.Add(board);
            side = root.Q<VisualElement>("side") ?? throw new InvalidOperationException("Main.uxml'de 'side' öğesi yok");
            // Oyun perdesi: oynanırken arka planı geri çeker; saydamlığı "yumuşak" (smooth) yayla gelir, reduced-motion'da anında.
            veil = root.Q<VisualElement>("veil") ?? throw new InvalidOperationException("Main.uxml'de 'veil' öğesi yok");
            veilMotion = new ElementMotion(veil, settings, 1f, 0.002f);
            veilMotion.Alpha.Role(FeelWords.Panel);
            veilMotion.Place(0f, 0f, 1f, 0f);
            // Tahta, sahnenin (üst çubuk + açıklama + tahta + zincir) yüksekliğinden sabit satırlar düşülerek sığdırılır.
            hud.Stage.RegisterCallback<GeometryChangedEvent>(OnStageGeometry);
            sheet = new SheetView(root, settings, modality);
            sheet.Chosen += OnSheetChoice;
            sequencer = new BeatSequencer(this);
            sequencer.Idle += OnIdle;

            // Kalıcı ayarlar: hareketi azalt ve koyu tema bir önceki oturumdan gelir; anahtar değişince hemen kaydedilir.
            preferences = this.config.Preferences ?? new MemoryPreferenceStore();
            settings.ReducedMotion = preferences.GetBool(PreferenceKeys.ReducedMotion, false);
            bool dark = this.config.StartDark || preferences.GetBool(PreferenceKeys.DarkTheme, false);
            screen.EnableInClassList("theme-dark", dark);
            menus = new MenuScreens(root, settings, modality, settings.ReducedMotion, dark);
            menus.ReducedSwitch.ValueChanged += value =>
            {
                settings.ReducedMotion = value;
                preferences.SetBool(PreferenceKeys.ReducedMotion, value);
            };
            menus.DarkSwitch.ValueChanged += value =>
            {
                screen.EnableInClassList("theme-dark", value);
                preferences.SetBool(PreferenceKeys.DarkTheme, value);
            };
            menus.PlayButton.Clicked += Play;
            menus.HowToButton.Clicked += HowToPlay;
            menus.SettingsButton.Clicked += OpenSettings;
            menus.SettingsHowToButton.Clicked += HowToPlay;
            menus.HomeButton.Clicked += GoHome;
            menus.BackButton.Clicked += CloseSettings;
            hud.Menu.Clicked += OpenSettings;
            tutorial = new TutorialView(root, settings, modality, TutorialTarget, () => board.worldBound, HudContentBounds);
            tutorial.Finished += OnTutorialFinished;
            root.RegisterCallback<KeyDownEvent>(OnKeyDown);

            StartLevel();
            if (this.config.ShowHome) GoHome();
            else UpdateFocus();
        }

        public GameSession Session => session;

        /// <summary>Taşların görünümü (varsayılan: gerçek sprite skin'i, <see cref="SpriteTileSkin"/>).</summary>
        public ITileSkin Skin => skin;

        /// <summary>Denetleyicinin bağlı olduğu kök (GameBootstrap kök değişince yeni denetleyici kurar).</summary>
        public VisualElement Root => root;

        /// <summary>Denetleyicinin "screen" öğesi; kök yeniden klonlanınca ağaçtan kopar.</summary>
        public VisualElement Screen => screen;

        /// <summary><see cref="Dispose"/> çağrıldı mı.</summary>
        public bool IsDisposed => disposed;

        public BoardPresenter Board => board;

        public HudPresenter Hud => hud;

        public SheetView Sheet => sheet;

        public MotionSettings Settings => settings;

        public BeatSequencer Sequencer => sequencer;

        public InputModality Modality => modality;

        public BoardInputHandler Input => input;

        public BoardCursor Cursor => cursor;

        public AttemptLedger Ledger => ledger;

        public bool IsBusy => sequencer.IsBusy || !board.IsAtRest;

        /// <summary>
        /// Oyuncu şu an hamle yapabilir mi: oyun ekranında, üstünde sayfa (ayarlar, alt sayfa) yokken; öğreticinin ilk adımında da
        /// (halkalı hamleyi oyuncu yapar), o hamle oynarken değil.
        /// </summary>
        public bool CanInput => session != null && session.State == SessionState.Playing && !sheet.IsOpen
            && (GameInFront || (page == AppPage.Game && !menus.Settings.IsOpen && tutorial.AwaitingMove && !lessonPlaying));

        /// <summary>Oyun ekranı önde mi (ana ekran, ayarlar ve öğretici kapalı).</summary>
        public bool GameInFront => page == AppPage.Game && !menus.Settings.IsOpen && !tutorial.IsOpen;

        public AppPage Page => page;

        public MenuScreens Menus => menus;

        public TutorialView Tutorial => tutorial;

        public IPreferenceStore Preferences => preferences;

        public bool SettingsOpen => menus.Settings.IsOpen;

        /// <summary>Oyun sürüyor mu: seviye başladı, en az bir hamle yapıldı ve seviye bitmedi ("Oyna" kaldığı yerden sürdürür).</summary>
        public bool InProgress => progressed && session != null && session.State != SessionState.Won && session.State != SessionState.Lost;

        /// <summary>Öğreticinin oynattığı hamle ve dersleri (öğretici kapalıyken null).</summary>
        public TutorialLesson Lesson => lesson;

        /// <summary>Yatay yerleşim mi (HUD tahtanın solunda, tahta yüksekliği doldurur).</summary>
        public bool Wide => wide;

        /// <summary>HUD ölçek basamağı: 0 normal, 1 ".hud-l", 2 ".hud-xl" (tahtanın kare boyuna göre).</summary>
        public int HudLevel => hudLevel;

        /// <summary>Oyun perdesinin hedef saydamlığı (1 = arka plan geri çekilmiş).</summary>
        public float VeilTarget => veilMotion.Alpha.Target;

        /// <summary>Oyun perdesinin şu anki saydamlığı.</summary>
        public float VeilOpacity => veilMotion.Alpha.Value;

        /// <summary>Seviyeyi (yeniden) kurar: taze oturum, tahta, HUD; girişi oynatır.</summary>
        public void StartLevel()
        {
            LevelDefinition level = LevelTextParser.Parse(config.LevelText, pieces);
            GameSession fresh = new GameSession(level, config.Seed + ledger.AttemptIndex, pieces, recipes, MakePolicy(), new LossStreakSignals(),
                ledger.Current(), null);
            ShowSession(fresh, false, false);
        }

        /// <summary>Verilen oturumu ekrana kurar (taze seviye ya da öğreticiden sonra geri gelen oyun): tahta, HUD, giriş hareketi.</summary>
        private void ShowSession(GameSession shown, bool freeRescue, bool hasProgress)
        {
            sequencer.Clear();
            sheet.Hide();
            settings.SpeedUp = 1f;
            session = shown;
            freeRescueTaken = freeRescue;
            progressed = hasProgress;

            board.Initialize(pieces, session.Snapshot(), session.PreviewDepth, session.GetPreview);
            if (cursor == null)
            {
                cursor = new BoardCursor(board.Rows, board.Columns, p => !board.IsHole(p), IsSelectable);
                input = new BoardInputHandler(board, cursor);
                input.CanInput = () => CanInput;
                input.Touched = OnTouch;
                input.SwapRequested = OnSwapRequested;
            }

            cursor.ClearSelection();
            // Çipler oturum kurulduktan sonra, oturumun salt okunur hedef görünümünden kurulur (GoalTracker'a erişilmez).
            hud.ConfigureGoals((config.GoalSource ?? new SessionGoalChipSource()).Describe(session.Goals, pieces));
            hud.SetMoves(session.MovesLeft, false);
            hud.PlayEntrance();
            sequencer.Enqueue(new[] { new Beat(BeatKind.Entrance, -1, new BoardEvent[0]) });
        }

        /// <summary>
        /// Denetleyiciyi ağaçtan çözer (GameBootstrap kapanınca ya da UIDocument kökü yeniden kurunca): kök geri çağrıları kaldırılır,
        /// oynatma kuyruğu boşalır, girdi devre dışı kalır, sonraki Tick hiçbir şey yapmaz. Tekrar çağrılabilir.
        /// </summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            screen.UnregisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
            screen.UnregisterCallback<GeometryChangedEvent>(OnScreenGeometry);
            hud.Stage.UnregisterCallback<GeometryChangedEvent>(OnStageGeometry);
            root.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            sheet.Chosen -= OnSheetChoice;
            sequencer.Idle -= OnIdle;
            sequencer.Clear();
            if (input != null)
            {
                input.CanInput = () => false;
                input.Touched = null;
                input.SwapRequested = null;
            }

            board.RemoveFromHierarchy();
        }

        private void OnStyleResolved(CustomStyleResolvedEvent e)
        {
            skin.ApplyTheme(e.customStyle);
        }

        private void OnStageGeometry(GeometryChangedEvent e)
        {
            // İçerik alanı (yatay ekranda sahnenin üst/alt payı düşülür), sonra sabit satırlar.
            Rect content = hud.Stage.contentRect;
            float height = content.height > 0f ? content.height : e.newRect.height;
            FitBoard(e.newRect.width, height - hud.StageReservedHeight());
        }

        private void OnScreenGeometry(GeometryChangedEvent e)
        {
            ApplyOrientation(e.newRect.width, e.newRect.height);
        }

        /// <summary>Yatay yerleşime geçiş oranı: genişlik ≥ bu kat yükseklik (ve en az <see cref="MinWideWidth"/>).</summary>
        public const float WideAspect = 1.2f;

        public const float MinWideWidth = 640f;

        /// <summary>HUD ölçek basamakları: kare boyu (px) bu değerlere ulaşınca çipler, menü ve açıklama büyür (".hud-l", ".hud-xl").</summary>
        public const float HudLargeCell = 48f;

        public const float HudXLargeCell = 68f;

        /// <summary>Basamaktan inmek için eşiğin bu kadar altına düşmek gerekir (yerleşim döngüsü titremesin).</summary>
        public const float HudHysteresis = 4f;

        /// <summary>
        /// Ekran oranına göre yerleşim: yatay pencerede (genişlik ≥ 1,2 x yükseklik) çipler tahtanın solundaki HUD sütununa geçer ve tahta
        /// yüksekliği doldurur; dikeyde çipler tahtanın üstünde, grup kalan alanın ortasındadır.
        /// </summary>
        public void ApplyOrientation(float width, float height)
        {
            if (!(width > 0f) || !(height > 0f)) return;
            bool next = width >= WideAspect * height && width >= MinWideWidth;
            if (next == wide) return;
            wide = next;
            screen.EnableInClassList("screen--wide", wide);
            UpdateCompact();
            if (wide)
            {
                side.Add(hud.Topbar);
                hud.ReleaseTopbarWidth();
            }
            else
            {
                hud.Stage.Insert(0, hud.Topbar);
                hud.Stage.style.maxWidth = StyleKeyword.Null;
            }
        }

        /// <summary>
        /// Tahtayı verilen alana sığdırır (kısa kenar belirler). Dikeyde üst çubuk tahtanın genişliğine hizalanır. Yatayda sahnenin genişliği
        /// tahtanın yükseklikten çıkan genişliğiyle sınırlanır: HUD sütunu ile tahta bir grup olarak ortalanır. HUD ölçeği kare boyunu izler.
        /// </summary>
        public void FitBoard(float width, float height)
        {
            if (wide && board.Columns > 0 && height > 0f)
            {
                float byHeight = BoardGeometry.Fit(board.Columns, board.Rows, board.PreviewDepth, 1e6f, height).Width;
                // Yarım piksel pay: genişlik / birim bölmesi kayan noktada x,99 çıkıp kare bir piksel küçülmesin.
                hud.Stage.style.maxWidth = byHeight + 0.5f;
                width = Mathf.Min(width, byHeight + 0.5f);
            }

            board.SetAvailableSize(width, height);
            if (!(board.Geometry.Cell > 0f)) return;
            if (!wide) hud.AlignTopbar(board.Geometry.Width);
            SetHudLevel(board.Geometry.Cell);
        }

        private void SetHudLevel(float cell)
        {
            int target = cell >= HudXLargeCell ? 2 : cell >= HudLargeCell ? 1 : 0;
            if (target < hudLevel && cell >= (hudLevel == 2 ? HudXLargeCell : HudLargeCell) - HudHysteresis) target = hudLevel;
            if (target == hudLevel) return;
            hudLevel = target;
            screen.EnableInClassList("hud-l", hudLevel == 1);
            screen.EnableInClassList("hud-xl", hudLevel == 2);
        }

        // ---- sayfalar: ana ekran, ayarlar, öğretici ----

        /// <summary>
        /// "Oyna": ana ekran kapanır. Oyun sürüyorsa (en az bir hamle yapılmış, seviye bitmemiş) kaldığı yerden devam eder; değilse seviye
        /// taze kurulur. Öğretici daha önce görülmediyse bir kez açılır.
        /// </summary>
        public void Play()
        {
            if (disposed) return;
            menus.Settings.Hide();
            menus.Home.Hide();
            page = AppPage.Game;
            if (!InProgress) StartLevel();
            if (!preferences.GetBool(PreferenceKeys.TutorialSeen, false)) StartTutorial();
            UpdateFocus();
        }

        /// <summary>"Nasıl oynanır": öğretici her zaman oyun ekranının üstünde açılır (anlattığı öğeleri gösterir).</summary>
        public void HowToPlay()
        {
            if (disposed) return;
            menus.Settings.Hide();
            if (page == AppPage.Home)
            {
                menus.Home.Hide();
                page = AppPage.Game;
            }

            StartTutorial();
            UpdateFocus();
        }

        /// <summary>Ayarlar sayfası (ana ekrandan ya da oyundaki menü düğmesinden). Alt sayfa ya da öğretici açıkken açılmaz.</summary>
        public void OpenSettings()
        {
            if (disposed || sheet.IsOpen || tutorial.IsOpen || menus.Settings.IsOpen) return;
            menus.ShowHomeButton(page == AppPage.Game);
            menus.Settings.Show();
            UpdateFocus();
        }

        /// <summary>"Geri": ayarlar kapanır, açıldığı sayfa (ana ekran ya da oyun) önde kalır.</summary>
        public void CloseSettings()
        {
            menus.Settings.Hide();
            UpdateFocus();
        }

        /// <summary>Ana ekran: seviye arkada bekler; oyun sürüyorsa ana ekrandaki düğme "Devam et" olur ve kaldığı yerden sürdürür.</summary>
        public void GoHome()
        {
            if (disposed) return;
            menus.Settings.Hide();
            if (tutorial.IsOpen) tutorial.Skip();
            page = AppPage.Home;
            menus.PlayButton.SetText(InProgress ? Strings.Resume : Strings.Play);
            menus.Home.Show();
            UpdateFocus();
        }

        /// <summary>
        /// Öğretici kendi alıştırma oturumunda (seviyenin taze bir kopyası) oynanır: sürmekte olan oyun bekletilir, öğretici bitince (ya da
        /// geçilince) geri gelir; oyun yoksa seviye taze başlar. Böylece öğretici hamlesi gerçek oyundan hamle harcamaz.
        /// </summary>
        private void StartTutorial()
        {
            if (tutorial.IsOpen) return;
            bool resumable = session != null && session.State == SessionState.Playing && !sheet.IsOpen;
            suspended = resumable ? session : null;
            suspendedFreeRescue = freeRescueTaken;
            suspendedProgressed = progressed;
            tutorialResumes = resumable && progressed;
            StartLevel();
            lesson = TutorialLesson.Plan(session);
            lessonPlaying = false;
            List<TutorialStep> steps = TutorialSteps.For(hud.GoalCount, board.PreviewDepth);
            if (lesson == null) steps.Remove(TutorialStep.Swap);
            tutorial.Start(steps, step => TutorialSteps.Text(step, board.PreviewDepth, lesson, tutorialResumes));
            UpdateCompact();
            if (modality.Keyboard && board.focusable) board.Focus();
        }

        private void OnTutorialFinished(bool skipped)
        {
            preferences.SetBool(PreferenceKeys.TutorialSeen, true);
            lesson = null;
            UpdateCompact();
            lessonPlaying = false;
            GameSession back = suspended;
            suspended = null;
            if (back != null) ShowSession(back, suspendedFreeRescue, suspendedProgressed);
            else StartLevel();
            UpdateFocus();
        }

        /// <summary>
        /// Dikey ekranda öğretici açıkken grup üste toplanır (".tutorial-compact"): boşluklar tahtanın altına geçer ve öğretici kartı
        /// tahtanın çerçevesinin dışına sığar. Yatay ekranda kart tahtanın yanındadır, yerleşim değişmez.
        /// </summary>
        private void UpdateCompact()
        {
            screen.EnableInClassList("tutorial-compact", tutorial.IsOpen && !wide);
        }

        /// <summary>Dikey ekranda öğretici için grup üste toplandı mı.</summary>
        public bool Compact => screen.ClassListContains("tutorial-compact");

        /// <summary>Yatay ekranda HUD sütununun dolu kısmı (logo + çipler; sütunun kendisi ekran boyudur): öğretici kartı bunu örtmez.</summary>
        private Rect HudContentBounds()
        {
            if (!wide) return default(Rect);
            // Logo, menü düğmesi (logonun sağında, başlığın dışına taşar) ve çiplerin ölçülen dikdörtgenlerinin birleşimi.
            Rect area = hud.Topbar.worldBound;
            foreach (VisualElement e in new[] { root.Q<VisualElement>("title"), hud.Menu.Element })
            {
                if (e == null || !(e.worldBound.width > 0f)) continue;
                Rect r = e.worldBound;
                area = Rect.MinMaxRect(Mathf.Min(area.xMin, r.xMin), Mathf.Min(area.yMin, r.yMin), Mathf.Max(area.xMax, r.xMax), Mathf.Max(area.yMax, r.yMax));
            }

            return area;
        }

        /// <summary>Öğreticinin gösterdiği öğenin panel koordinatındaki yeri (bilinmiyorsa boş dikdörtgen).</summary>
        private Rect TutorialTarget(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Goals:
                    // Hamlenin ilerlettiği hedef çipi (yoksa bütün hedefler).
                    return hud.GoalChipBounds(lesson != null && lesson.Played ? lesson.GoalIndex : -1);
                case TutorialStep.Moves:
                    return hud.MovesBounds;
                case TutorialStep.Strip:
                {
                    // Az önce düşen taşların şeritte önceden göründüğü sütunlar; ders yoksa şerit ve açıklaması birlikte.
                    if (lesson != null && lesson.Played && lesson.StripFrom >= 0) return board.StripColumnsWorldBounds(lesson.StripFrom, lesson.StripTo);
                    Rect strip = board.StripWorldBounds();
                    Rect caption = hud.CaptionBounds;
                    bool hasCaption = caption.width > 0f && !float.IsNaN(caption.x);
                    if (!(strip.width > 0f) || !hasCaption) return strip;
                    return Rect.MinMaxRect(Mathf.Min(strip.xMin, caption.xMin), Mathf.Min(strip.yMin, caption.yMin),
                        Mathf.Max(strip.xMax, caption.xMax), Mathf.Max(strip.yMax, caption.yMax));
                }
                default:
                    return lesson != null ? board.CellsWorldBounds(lesson.Move.A, lesson.Move.B) : default(Rect);
            }
        }

        /// <summary>
        /// Klavye ile Tab'da yalnız öndeki sayfanın öğeleri gezilir: tahta ve menü düğmesi yalnız oyun öndeyken odak alır (tahta öğreticinin
        /// hamle adımında da). Oyun perdesi oyun ekranında (ayarlar kapalıyken) gelir, ana ekranda ve ayarlarda gider.
        /// </summary>
        private void UpdateFocus()
        {
            bool game = GameInFront;
            board.focusable = game || (page == AppPage.Game && tutorial.AwaitingMove && !menus.Settings.IsOpen);
            hud.Menu.Element.focusable = game;
            veilMotion.Alpha.Go(page == AppPage.Game && !menus.Settings.IsOpen ? 1f : 0f);
            if (settings.ReducedMotion) veilMotion.Alpha.Snap(veilMotion.Alpha.Target);
        }

        /// <summary>Esc: öğreticiyi geçer, ayarları kapatır; oyun öndeyse ayarları açar.</summary>
        private void OnKeyDown(KeyDownEvent e)
        {
            if (e.keyCode != KeyCode.Escape) return;
            modality.Keyboard = true;
            if (HandleEscape()) e.StopPropagation();
        }

        /// <summary>Esc tuşunun davranışı (testler doğrudan çağırır). Bir şey yaptıysa true.</summary>
        public bool HandleEscape()
        {
            if (tutorial.IsOpen)
            {
                tutorial.Skip();
                return true;
            }

            if (menus.Settings.IsOpen)
            {
                CloseSettings();
                return true;
            }

            if (page == AppPage.Game && !sheet.IsOpen)
            {
                OpenSettings();
                return true;
            }

            return false;
        }

        private IRescuePolicy MakePolicy()
        {
            if (config.PolicyOverride != null) return config.PolicyOverride;
            switch (config.Policy)
            {
                case PolicyChoice.FixedExtraMoves: return new FixedExtraMovesPolicy();
                case PolicyChoice.RewardedAd: return new RewardedAdRescuePolicy();
                case PolicyChoice.None: return new NoRescuePolicy();
                default: return new FrustrationGatedPolicy();
            }
        }

        private bool IsSelectable(GridPos p)
        {
            TileView tile = board.TileAt(p);
            return tile != null && pieces.Get(tile.Piece.Type).Swappable;
        }

        // ---- girdi ----

        /// <summary>Her dokunuş: oynatma sürüyorsa kalan vuruşlar hızlanır, yaylar hızlarını koruyarak son konumlarına yönelir.</summary>
        public void OnTouch()
        {
            if (!sequencer.IsBusy) return;
            settings.SpeedUp = FeelWords.CatchUpFrequencyScale;
            sequencer.CatchUp();
            board.FastForward();
        }

        /// <summary>
        /// Oyuncu iki komşu hücreyi takas etmek istedi. Hamle kabul edildiyse true. Öğreticinin ilk adımında yalnız halkalı çift oynanır:
        /// başka bir takas çekirdeğe gitmez, taşlar geri seker ve kart kısa bir ipucu gösterir (ceza yok, hamle harcanmaz).
        /// </summary>
        public bool OnSwapRequested(GridPos a, GridPos b)
        {
            if (!CanInput) return false;
            OnTouch();
            if (tutorial.AwaitingMove)
            {
                if (lesson == null || !lesson.IsTheMove(a, b))
                {
                    tutorial.ShowHint();
                    EnqueueEvents(new List<BoardEvent> { new SwapRejectedEvent(a, b) }, false);
                    return false;
                }

                MoveResult taught = session.TrySwap(a, b);
                lesson.Learn(taught, session);
                lessonPlaying = taught.Accepted;
                tutorial.ShowRing(false);
                EnqueueEvents(new List<BoardEvent>(taught.Events), false);
                return taught.Accepted;
            }

            MoveResult result = session.TrySwap(a, b);
            if (result.Accepted) progressed = true;
            EnqueueEvents(new List<BoardEvent>(result.Events), true);
            return result.Accepted;
        }

        private void EnqueueEvents(List<BoardEvent> events, bool keepOffers)
        {
            PreviewTimeline timeline = PreviewTimeline.Build(board.Columns, board.PreviewDepth, events, session.GetPreview);
            board.BeginMove(timeline);
            List<Beat> beats = BeatPlanner.Plan(events);
            for (int i = 0; i < beats.Count; i++)
            {
                if (beats[i].Kind == BeatKind.Swap || beats[i].Kind == BeatKind.Granted) beats[i].MovesLeft = session.MovesLeft;
            }

            if (!keepOffers) beats.RemoveAll(b => b.Kind == BeatKind.Offer);
            sequencer.Enqueue(beats);
        }

        // ---- alt sayfa ----

        private void OnSheetChoice(string id)
        {
            switch (id)
            {
                case RescueSheetModel.FreeId:
                {
                    freeRescueTaken = session.PendingRescue.HasValue && session.PendingRescue.Value.Kind == RescueKind.Free;
                    MoveResult accepted = session.RespondToRescue(true);
                    sheet.Hide();
                    EnqueueEvents(new List<BoardEvent>(accepted.Events), true);
                    break;
                }

                case RescueSheetModel.ContinueId:
                {
                    // Çekirdek akışı: telafi reddedilir, ardından devam teklifi gelir, o kabul edilir (ücretli devam simüle: ödeme yok).
                    List<BoardEvent> events = new List<BoardEvent>();
                    if (session.PendingRescue.HasValue) events.AddRange(session.RespondToRescue(false).Events);
                    events.AddRange(session.RespondToContinue(true).Events);
                    sheet.Hide();
                    EnqueueEvents(events, false);
                    break;
                }

                case RescueSheetModel.LeaveId:
                {
                    List<BoardEvent> events = new List<BoardEvent>();
                    if (session.PendingRescue.HasValue) events.AddRange(session.RespondToRescue(false).Events);
                    events.AddRange(session.RespondToContinue(false).Events);
                    sheet.Hide();
                    EnqueueEvents(events, false);
                    break;
                }

                case EndSheetModel.AgainId:
                    sheet.Hide();
                    StartLevel();
                    UpdateFocus();
                    break;
            }
        }

        // ---- vuruşları uygulama (IBeatHandler) ----

        public IBeatRun Begin(Beat beat, bool catchUp)
        {
            switch (beat.Kind)
            {
                case BeatKind.Swap:
                    if (beat.MovesLeft >= 0) hud.SetMoves(beat.MovesLeft, true);
                    return board.BeginBeat(beat, catchUp);

                case BeatKind.Clear:
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        GoalProgressEvent progress = beat.Events[i] as GoalProgressEvent;
                        if (progress != null) hud.SetGoalProgress(progress.GoalIndex, progress.Progress, progress.Target);
                    }

                    if (beat.CascadeStep >= 1) hud.ShowChain(beat.CascadeStep + 1);
                    return board.BeginBeat(beat, catchUp);

                case BeatKind.Granted:
                {
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        ExtraMovesGrantedEvent granted = beat.Events[i] as ExtraMovesGrantedEvent;
                        if (granted != null) hud.GrantMoves(granted.Moves, beat.MovesLeft >= 0 ? beat.MovesLeft : session.MovesLeft);
                    }

                    return null;
                }

                case BeatKind.Offer:
                    // Öğreticinin alıştırma oturumu sayfa açmaz ve deneme defterine yazılmaz.
                    if (!tutorial.IsOpen) sheet.Show(RescueSheetModel.FromSession(session, config.PriceLabel));
                    return null;

                case BeatKind.Ended:
                {
                    if (tutorial.IsOpen) return null;
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        SessionEndedEvent ended = beat.Events[i] as SessionEndedEvent;
                        if (ended == null) continue;
                        ledger.Record(ended.Won, session.Goals.RemainingUnits, freeRescueTaken, session.ContinueTaken);
                        sheet.Show(ended.Won ? EndSheetModel.Won(session.MovesLeft) : EndSheetModel.Lost());
                    }

                    return null;
                }

                default:
                    return board.BeginBeat(beat, catchUp);
            }
        }

        private void OnIdle()
        {
            settings.SpeedUp = 1f;
            hud.HideChain();
        }

        // ---- her kare ----

        /// <summary>Bir kare: yaylar ilerler, ardından vuruş kapıları değerlendirilir.</summary>
        public void Tick(float dt)
        {
            if (disposed) return;
            board.Tick(dt);
            hud.Tick(dt);
            sheet.Tick(dt);
            menus.Tick(dt);
            tutorial.Tick(dt);
            veilMotion.Step(dt);
            sequencer.Tick();

            // Öğreticinin hamlesi oynatıldı ve her şey yerine oturdu: sonraki adım (durum kapısı; zamanlayıcı değil).
            if (lessonPlaying && !IsBusy)
            {
                lessonPlaying = false;
                tutorial.MoveDone();
                UpdateFocus();
            }
        }

        /// <summary>Test ve ekran görüntüsü yardımcısı: bütün hareket bitene kadar sabit adımla ilerler; geçen saniyeyi döner.</summary>
        public float RunUntilIdle(float maxSeconds, float step = 1f / 60f)
        {
            float elapsed = 0f;
            while (elapsed < maxSeconds)
            {
                Tick(step);
                elapsed += step;
                if (!IsBusy && !lessonPlaying && !hud.Tick(0f) && !sheet.Tick(0f) && !menus.Tick(0f) && !tutorial.Tick(0f) && veilMotion.AtRest) break;
            }

            return elapsed;
        }
    }
}
