using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.BoardView;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>Bir hedef çipinin içeriği: taş adı, simge (taş görünümü), hedef miktarı ve kalan miktar.</summary>
    public readonly struct GoalChipSpec
    {
        public GoalChipSpec(string pieceId, TileAppearance icon, int target, int remaining)
        {
            PieceId = pieceId;
            Icon = icon;
            Target = target;
            Remaining = remaining;
        }

        /// <summary>Hedefin taş adı (çekirdeğin GoalInfo.PieceId'si; örn. "red", "box").</summary>
        public string PieceId { get; }

        public TileAppearance Icon { get; }

        public int Target { get; }

        /// <summary>Çip kurulurken kalan miktar (seviye başında = Target).</summary>
        public int Remaining { get; }
    }

    /// <summary>
    /// Üst çubuk (hamle ve hedef çipleri, menü düğmesi), şerit açıklaması ve zincir geri bildirimi. Ayar anahtarları oyun ekranında değil,
    /// ayarlar sayfasındadır (<see cref="MenuScreens"/>).
    /// Her sayı değişimi küçük bir yay darbesiyle (sayaç sıçraması), her belirme sıralı yay girişiyle gelir.
    /// Telafiyle gelen hamleler sayaçta "+N" olarak yumuşakça belirir (tasarım belgesi §11.2).
    /// </summary>
    public sealed class HudPresenter
    {
        /// <summary>Hamle sayacının eksilirken sıçrama darbesi.</summary>
        public const float CounterImpulse = 0.5f;

        /// <summary>Hedef çipinin ilerlemede sıçrama darbesi.</summary>
        public const float GoalImpulse = 0.7f;

        /// <summary>Zincir geri bildirimi darbesi: gerçek derinlikle orantılı (derinlik−1 ile çarpılır), üst sınırlı.</summary>
        public const float ChainImpulsePerStep = 0.45f;

        public const float ChainImpulseCap = 1.8f;

        private readonly MotionSettings settings;
        private readonly InputModality modality;
        private readonly ITileSkin skin;
        private readonly VisualElement root;
        private readonly Label movesValue;
        private readonly Label movesBonus;
        private readonly VisualElement goalsHost;
        private readonly VisualElement topbar;
        private readonly VisualElement title;
        private readonly Label caption;
        private readonly Label chainToast;
        private readonly VisualElement movesChip;
        private readonly ElementMotion movesChipMotion;
        private readonly ElementMotion bonusMotion;
        private readonly ElementMotion toastMotion;
        private readonly List<GoalChip> goalChips = new List<GoalChip>();
        private readonly ChainReveal entrance = new ChainReveal(14f);
        private readonly List<ElementMotion> staticMotions = new List<ElementMotion>();
        private bool bonusRising;
        private int movesShown = int.MinValue;

        public HudPresenter(VisualElement root, MotionSettings settings, InputModality modality, ITileSkin skin)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.modality = modality ?? throw new ArgumentNullException(nameof(modality));
            this.skin = skin ?? throw new ArgumentNullException(nameof(skin));

            movesChip = Require<VisualElement>("moves-chip");
            movesValue = Require<Label>("moves-value");
            movesBonus = Require<Label>("moves-bonus");
            goalsHost = Require<VisualElement>("goals");
            chainToast = Require<Label>("chain-toast");
            BoardHost = Require<VisualElement>("board-host");
            Stage = Require<VisualElement>("stage");
            Playfield = Require<VisualElement>("playfield");
            caption = Require<Label>("strip-caption");
            title = root.Q<VisualElement>("title");
            Label titleText = root.Q<Label>("title-text");
            ApplyLogo(title, titleText, GameArt.Logo());
            UiPlates.BindHeight(movesChip, "hud-chip");
            topbar = Require<VisualElement>("topbar");
            Menu = new MenuButton(Require<VisualElement>("menu-button"), settings, modality);
            caption.text = Strings.StripCaption;
            Require<Label>("moves-label").text = Strings.MovesLabel;

            movesChipMotion = new ElementMotion(movesChip, settings, 1f, 0.001f);
            movesChipMotion.Scale.Role(FeelWords.Pop);
            bonusMotion = new ElementMotion(movesBonus, settings, 1f, 0.01f);
            bonusMotion.Y.Role(FeelWords.Panel);
            bonusMotion.Alpha.Role(FeelWords.Fade);
            bonusMotion.Place(0f, 0f, 1f, 0f);
            toastMotion = new ElementMotion(chainToast, settings, 1f, 0.001f);
            toastMotion.Scale.Role(FeelWords.Pop);
            toastMotion.Alpha.Role(FeelWords.Fade);
            toastMotion.Place(0f, 0f, 1f, 0f);
            chainToast.text = string.Empty;

            ElementMotion topbarMotion = new ElementMotion(topbar, settings, 1f, 0.05f);
            ElementMotion captionMotion = new ElementMotion(caption, settings, 1f, 0.05f);
            ElementMotion boardMotion = new ElementMotion(BoardHost, settings, 1f, 0.05f);
            staticMotions.Add(topbarMotion);
            staticMotions.Add(captionMotion);
            staticMotions.Add(boardMotion);
            if (title != null)
            {
                ElementMotion titleMotion = new ElementMotion(title, settings, 1f, 0.05f);
                staticMotions.Add(titleMotion);
                entrance.Add(titleMotion);
            }

            entrance.Add(topbarMotion);
            entrance.Add(captionMotion);
            entrance.Add(boardMotion);
        }

        /// <summary>
        /// Başlık alanı: logo varsa oranı korunarak (scale-to-fit, USS'te) sığar ve düz metin gizlenir; yoksa düz metin yedeği görünür.
        /// Alanın yüksekliği her iki durumda sabittir (USS), logo gelince yerleşim değişmez.
        /// </summary>
        public static void ApplyLogo(VisualElement title, Label fallbackText, Texture2D logo)
        {
            if (title == null) return;
            if (logo != null)
            {
                title.style.backgroundImage = new StyleBackground(logo);
                if (fallbackText != null) fallbackText.style.display = DisplayStyle.None;
            }
            else
            {
                title.style.backgroundImage = StyleKeyword.Null;
                if (fallbackText != null) fallbackText.style.display = DisplayStyle.Flex;
            }
        }

        /// <summary>Tahta kartının yerleştirileceği kapsayıcı (boyunu tahta belirler).</summary>
        public VisualElement BoardHost { get; }

        /// <summary>Açıklama + tahta + zincir grubunun esnek kapsayıcısı (dikeyde ortalı); tahta buna sığdırılır.</summary>
        public VisualElement Stage { get; }

        /// <summary>
        /// Sahnede tahta dışındaki satırların (telefonda üst çubuk; açıklama, zincir) kapladığı dikey alan: yükseklik + üst/alt boşluk.
        /// Oyun alanı (playfield) grubunun içine inilir; tahta kapsayıcısı sayılmaz.
        /// </summary>
        public float StageReservedHeight()
        {
            return Reserved(Stage);
        }

        private float Reserved(VisualElement parent)
        {
            float sum = 0f;
            foreach (VisualElement child in parent.Children())
            {
                if (child == BoardHost) continue;
                IResolvedStyle s = child.resolvedStyle;
                if (s.position == Position.Absolute) continue; // yüzen satır (zincir) yer tutmaz
                sum += Finite(s.marginTop) + Finite(s.marginBottom);
                sum += child == Playfield ? Reserved(child) : Finite(s.height);
            }

            return sum;
        }

        /// <summary>Şerit açıklaması + tahta + zincir satırı grubu.</summary>
        public VisualElement Playfield { get; private set; }

        private static float Finite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        /// <summary>Oyun ekranındaki menü düğmesi (ayarlar sayfasını açar).</summary>
        public MenuButton Menu { get; }

        public VisualElement Topbar => topbar;

        /// <summary>Hedef çiplerinin panel koordinatındaki yeri (öğretici halkası için).</summary>
        public Rect GoalsBounds => goalsHost.worldBound;

        /// <summary>"Sıradaki taşlar" açıklamasının panel koordinatındaki yeri (öğretici halkası şeridi açıklamasıyla birlikte sarar).</summary>
        public Rect CaptionBounds => caption.worldBound;

        /// <summary>Hamle çipinin panel koordinatındaki yeri (öğretici halkası için).</summary>
        public Rect MovesBounds => movesChip.worldBound;

        public string MovesText => movesValue.text;

        public string ChainText => chainToast.text;

        public int GoalCount => goalChips.Count;

        /// <summary>Hedef çipinin gösterdiği kalan miktar (testler için).</summary>
        public int GoalRemaining(int index)
        {
            return goalChips[index].Remaining;
        }

        public bool GoalDone(int index)
        {
            return goalChips[index].Remaining == 0;
        }

        /// <summary>Hedef çipinin kurulduğu içerik (taş adı, simge, hedef; testler için).</summary>
        public GoalChipSpec GoalSpec(int index)
        {
            return goalChips[index].Spec;
        }

        /// <summary>Hedef çiplerini kurar (seviye başında).</summary>
        public void ConfigureGoals(IReadOnlyList<GoalChipSpec> goals)
        {
            goalsHost.Clear();
            goalChips.Clear();
            for (int i = 0; i < goals.Count; i++)
            {
                GoalChip chip = new GoalChip(goals[i], skin, settings);
                goalsHost.Add(chip.Element);
                goalChips.Add(chip);
            }
        }

        /// <summary>Kalan hamle sayacı. <paramref name="animate"/> true ve sayı eksildiyse sayaç sıçrar.</summary>
        public void SetMoves(int moves, bool animate)
        {
            bool decreased = movesShown != int.MinValue && moves < movesShown;
            movesShown = moves;
            movesValue.text = moves.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (animate && decreased) movesChipMotion.Scale.Kick(CounterImpulse);
        }

        /// <summary>Hedef ilerlemesi (GoalProgressEvent): kalan miktar ve çip sıçraması.</summary>
        public void SetGoalProgress(int index, int progress, int target)
        {
            if (index < 0 || index >= goalChips.Count) return;
            goalChips[index].Set(Math.Max(0, target - progress), true);
        }

        /// <summary>Telafi/devamla eklenen hamleler: sayaç yeni değere gelir, "+N" yumuşakça belirir, çip daha belirgin sıçrar.</summary>
        public void GrantMoves(int added, int movesLeftNow)
        {
            movesShown = movesLeftNow;
            movesValue.text = movesLeftNow.ToString(System.Globalization.CultureInfo.InvariantCulture);
            movesBonus.text = Strings.Bonus(added);
            bonusMotion.Place(0f, 0f, 1f, 0f);
            bonusMotion.Alpha.Go(1f);
            bonusMotion.Y.Go(-12f);
            bonusRising = true;
            movesChipMotion.Scale.Kick(CounterImpulse * 2.4f);
        }

        /// <summary>
        /// Üst çubuğu ve başlık satırını (menü düğmesi) tahtanın genişliğine hizalar: geniş ekranda çipler ve menü düğmesi tahtanın kenarlarıyla aynı hizada durur (sütun tahtadan geniş
        /// olabilir); telefonda tahta sütunu doldurduğundan değişiklik olmaz.
        /// </summary>
        public void AlignTopbar(float boardWidth)
        {
            if (!(boardWidth > 0f)) return;
            topbar.style.maxWidth = boardWidth;
            if (title != null) title.style.maxWidth = boardWidth;
        }

        /// <summary>Yatay ekranda çipler HUD sütununda alt alta durur: tahta genişliğine hizalama kalkar.</summary>
        public void ReleaseTopbarWidth()
        {
            topbar.style.maxWidth = StyleKeyword.Null;
            if (title != null) title.style.maxWidth = StyleKeyword.Null;
        }

        /// <summary>Bir hedef çipinin panel koordinatındaki yeri (öğretici o hedefi gösterir); yoksa bütün hedefler.</summary>
        public Rect GoalChipBounds(int index)
        {
            return index >= 0 && index < goalChips.Count ? goalChips[index].Element.worldBound : goalsHost.worldBound;
        }

        /// <summary>Zincir geri bildirimi: yalnız gerçek derinlik 2 ve üstündeyse çağrılır; darbe derinlikle orantılı ve sınırlı.</summary>
        public void ShowChain(int depth)
        {
            if (depth < 2) return;
            chainToast.text = Strings.Chain(depth);
            toastMotion.Alpha.Go(1f);
            toastMotion.Scale.Kick(Math.Min(ChainImpulsePerStep * (depth - 1), ChainImpulseCap));
        }

        public void HideChain()
        {
            toastMotion.Alpha.Go(0f);
        }

        /// <summary>Ekran girişi: öğeler sırayla, yumuşakça belirir.</summary>
        public void PlayEntrance()
        {
            entrance.Reset();
        }

        public bool Tick(float dt)
        {
            bool moving = entrance.Tick(dt);
            moving |= movesChipMotion.Step(dt);
            moving |= bonusMotion.Step(dt);
            moving |= toastMotion.Step(dt);
            moving |= Menu.Tick(dt);
            for (int i = 0; i < goalChips.Count; i++) moving |= goalChips[i].Tick(dt);

            // Bonus "+N": önce yükselip belirir; yolun çoğunu gelince solar (durum kapısı, zamanlayıcı değil).
            if (bonusRising && bonusMotion.Alpha.Progress >= 0.9f)
            {
                bonusRising = false;
                bonusMotion.Alpha.Go(0f);
            }

            return moving;
        }

        private T Require<T>(string name) where T : VisualElement
        {
            T found = root.Q<T>(name);
            if (found == null) throw new InvalidOperationException("Main.uxml'de '" + name + "' öğesi yok");
            return found;
        }

        private sealed class GoalChip
        {
            private readonly Label count;
            private readonly ElementMotion motion;

            public GoalChip(GoalChipSpec spec, ITileSkin skin, MotionSettings settings)
            {
                Spec = spec;
                Element = new VisualElement();
                Element.AddToClassList("chip");
                Element.AddToClassList("chip--goal");
                UiPlates.BindHeight(Element, "hud-chip");
                VisualElement icon = new VisualElement();
                icon.AddToClassList("chip__icon");
                icon.pickingMode = PickingMode.Ignore;
                icon.Add(skin.Build(spec.Icon));
                Element.Add(icon);
                count = new Label(Strings.GoalCount(spec.Target));
                count.AddToClassList("chip__value");
                count.pickingMode = PickingMode.Ignore;
                Element.Add(count);
                motion = new ElementMotion(Element, settings, 1f, 0.001f);
                motion.Scale.Role(FeelWords.Pop);
                Remaining = spec.Target;
                if (spec.Remaining != spec.Target) Set(spec.Remaining, false);
            }

            public GoalChipSpec Spec { get; }

            public VisualElement Element { get; }

            public int Remaining { get; private set; }

            public void Set(int remaining, bool animate)
            {
                bool changed = remaining != Remaining;
                Remaining = remaining;
                count.text = remaining <= 0 ? Strings.GoalDone : Strings.GoalCount(remaining);
                if (animate && changed) motion.Scale.Kick(GoalImpulse);
            }

            public bool Tick(float dt)
            {
                return motion.Step(dt);
            }
        }
    }
}
