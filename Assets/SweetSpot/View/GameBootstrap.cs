using UnityEngine;
using UnityEngine.UIElements;

namespace SweetSpot.View
{
    /// <summary>
    /// Sahnenin tek giriş noktası (Main.unity): UIDocument'ın ağacına stil sayfasını ekler, <see cref="GameController"/>'ı kurar
    /// ve her karede yayları ilerletir. Mantık denetleyicidedir; burası yalnız Unity'ye bağlayan ince kabuktur.
    /// Gerçek taş sprite'ları gelince <see cref="BoardView.ITileSkin"/> burada değiştirilir (GameConfig.Skin).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Kare süresi üst sınırı (saniye): uzun takılmada yaylar patlamasın.</summary>
        public const float MaxFrameSeconds = 0.05f;

        [SerializeField] private UIDocument document;
        [SerializeField] private VisualTreeAsset layout;
        [SerializeField] private StyleSheet theme;
        [SerializeField] private PolicyChoice policy = PolicyChoice.FrustrationGated;
        [Tooltip("Telafi akışını görmek için: başlangıçtaki ardışık kayıp sayısı (FrustrationGated 2 kayıptan sonra teklif verir).")]
        [SerializeField] private int startingLossStreak;
        [SerializeField] private long seed = 20261129;
        [SerializeField] private bool startDark;

        public GameController Controller { get; private set; }

        public VisualTreeAsset Layout => layout;

        public StyleSheet Theme => theme;

        public UIDocument Document => document;

        /// <summary>Testler için: verilirse PlayerPrefs yerine bu depo kullanılır (testler oyuncunun kayıtlı ayarlarına yazmaz).</summary>
        public IPreferenceStore PreferencesOverride { get; set; }

        /// <summary>Sahnenin ayarları: oyun ana ekranla açılır, ayarlar PlayerPrefs'te kalıcıdır.</summary>
        public GameConfig MakeConfig()
        {
            return new GameConfig
            {
                Policy = policy,
                StartingLossStreak = startingLossStreak,
                Seed = seed,
                StartDark = startDark,
                ShowHome = true,
                Preferences = PreferencesOverride ?? new PlayerPrefsStore()
            };
        }

        /// <summary>
        /// Ağaca stil sayfasını ekleyip denetleyiciyi kurar (oynatma modunda Start, testler doğrudan çağırır).
        /// Önceki denetleyici varsa önce çözülür: iki denetleyici aynı anda yaşamaz.
        /// </summary>
        public GameController Build(VisualElement root, GameConfig config)
        {
            Teardown();
            if (theme != null && !root.styleSheets.Contains(theme)) root.styleSheets.Add(theme);
            Controller = new GameController(root, config);
            return Controller;
        }

        /// <summary>
        /// Denetleyici bu köke ve köke şu an klonlanmış ağaca bağlı değilse (ilk kurulum; UIDocument kapanıp açılınca kökü yeniden
        /// klonlaması) eskisini çözüp yenisini kurar. Bağlıysa hiçbir şey yapmaz. Kurulum yaptıysa true.
        /// </summary>
        public bool EnsureBuilt(VisualElement root)
        {
            if (root == null) return false;
            VisualElement screen = root.Q<VisualElement>("screen");
            if (screen == null) return false;
            if (Controller != null && !Controller.IsDisposed && Controller.Root == root && Controller.Screen == screen) return false;
            Build(root, MakeConfig());
            return true;
        }

        /// <summary>Denetleyiciyi çözer ve bırakır (OnDisable/OnDestroy; tekrar çağrılabilir).</summary>
        public void Teardown()
        {
            if (Controller == null) return;
            Controller.Dispose();
            Controller = null;
        }

        private void Start()
        {
            if (document == null) document = GetComponent<UIDocument>();
            EnsureBuilt(document.rootVisualElement);
        }

        private void OnDisable()
        {
            Teardown();
        }

        private void OnDestroy()
        {
            Teardown();
        }

        private void Update()
        {
            // Yeniden etkinleşmede UIDocument kökünü kendi OnEnable'ında klonlar (bileşen sırası belirsiz): bağ burada denetlenir.
            if (document != null) EnsureBuilt(document.rootVisualElement);
            // İstisna (hareket bekçisinde beyaz listede): Time.unscaledDeltaTime yalnız yaylara kare süresini verir; süre/ease değildir.
            if (Controller != null) Controller.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds));
        }
    }
}
