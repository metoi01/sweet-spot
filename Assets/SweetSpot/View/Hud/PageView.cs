using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Ekranı kaplayan bir sayfa (ana ekran, ayarlar, öğretici). İki biçimi var:
    /// kayan sayfa (ayarlar): panel alt sayfa gibi "yumuşak" (smooth) yayla alttan yükselir, örtü saydamlıkla gelir;
    /// beliren sayfa (ana ekran, öğretici): katman saydamlıkla gelir. İkisinde de içerik (başlık, düğmeler) sıralı belirir.
    /// Süre ve zamanlayıcı yoktur: kapanınca katman, yaylar durunca gizlenir. Reduced-motion açıkken konum anlıktır, saydamlık kalır.
    /// Açılınca ilk düğme, katman çizilebilir olduğu ilk karede odak alır (klavye: Tab ile gezilir, Enter seçer).
    /// </summary>
    public sealed class PageView
    {
        public const float FallbackHeight = 420f;

        private readonly VisualElement layer;
        private readonly VisualElement panel;
        private readonly VisualElement backdrop;
        private readonly bool slide;
        private readonly MotionSettings settings;
        private readonly ElementMotion layerMotion;
        private readonly ElementMotion panelMotion;
        private readonly ElementMotion backdropMotion;
        private readonly ChainReveal reveal = new ChainReveal(12f);
        private readonly List<ElementMotion> fixedItems = new List<ElementMotion>();
        private readonly List<PressButton> buttons = new List<PressButton>();
        private readonly bool passThrough;
        private bool open;
        private bool visible;
        private bool pendingFocus;

        /// <param name="layer">Ekranı kaplayan katman (display none ile gizlenir).</param>
        /// <param name="panel">Kayan sayfada yükselen panel; beliren sayfada null olabilir.</param>
        /// <param name="backdrop">Kayan sayfanın örtüsü (isteğe bağlı).</param>
        /// <param name="slide">true: panel alttan yükselir; false: katman saydamlıkla belirir.</param>
        /// <param name="passThrough">true: katmanın boş yeri dokunuşu alttakine geçirir (öğretici: tahta oynanır); yalnız içindeki öğeler dokunuş alır.</param>
        public PageView(VisualElement layer, VisualElement panel, VisualElement backdrop, MotionSettings settings, bool slide, bool passThrough = false)
        {
            this.layer = layer ?? throw new ArgumentNullException(nameof(layer));
            this.passThrough = passThrough;
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.panel = panel;
            this.backdrop = backdrop;
            this.slide = slide && panel != null;
            layerMotion = new ElementMotion(layer, settings, 1f, 0.001f);
            layerMotion.Alpha.Role(FeelWords.Fade);
            if (this.slide)
            {
                panelMotion = new ElementMotion(panel, settings, 1f, 0.05f);
                panelMotion.Y.Role(FeelWords.Panel);
                panelMotion.Place(0f, HiddenOffset(), 1f, 1f);
                layerMotion.Place(0f, 0f, 1f, 1f);
            }
            else
            {
                layerMotion.Place(0f, 0f, 1f, 0f);
            }

            if (backdrop != null)
            {
                backdropMotion = new ElementMotion(backdrop, settings, 1f, 0.001f);
                backdropMotion.Alpha.Role(FeelWords.Fade);
                backdropMotion.Place(0f, 0f, 1f, 0f);
            }

            Close();
        }

        public bool IsOpen => open;

        /// <summary>Sayfa ekranda mı (kapanış hareketi bitene kadar görünür kalır).</summary>
        public bool IsVisible => visible;

        public VisualElement Layer => layer;

        public IReadOnlyList<PressButton> Buttons => buttons;

        /// <summary>Sıralı belirecek bir öğe ekler (başlık, satır); her açılışta yeniden belirir.</summary>
        public void AddRevealed(VisualElement element)
        {
            ElementMotion motion = new ElementMotion(element, settings, 1f, 0.05f);
            fixedItems.Add(motion);
            reveal.Add(motion);
        }

        /// <summary>Düğme ekler: sıralı belirir, basış ve odak hareketi bu sayfanın karesinde ilerler.</summary>
        public void AddButton(PressButton button)
        {
            buttons.Add(button);
            reveal.Add(button.Motion);
        }

        /// <summary>İçeriği değişen sayfa (öğretici adımı): sıralı belirmeyi baştan oynatır.</summary>
        public void Replay()
        {
            reveal.Reset();
        }

        public void Show()
        {
            layer.style.display = DisplayStyle.Flex;
            layer.pickingMode = passThrough ? PickingMode.Ignore : PickingMode.Position;
            visible = true;
            open = true;
            pendingFocus = true;
            if (slide) panelMotion.Y.Go(0f);
            else layerMotion.Alpha.Go(1f);
            if (backdropMotion != null) backdropMotion.Alpha.Go(1f);
            reveal.Reset();
        }

        public void Hide()
        {
            if (!open) return;
            open = false;
            pendingFocus = false;
            layer.pickingMode = PickingMode.Ignore;
            if (slide) panelMotion.Y.Go(HiddenOffset());
            else layerMotion.Alpha.Go(0f);
            if (backdropMotion != null) backdropMotion.Alpha.Go(0f);
        }

        /// <summary>Her kare. Hareket sürüyorsa true.</summary>
        public bool Tick(float dt)
        {
            bool moving = layerMotion.Step(dt);
            if (panelMotion != null) moving |= panelMotion.Step(dt);
            if (backdropMotion != null) moving |= backdropMotion.Step(dt);
            if (visible) moving |= reveal.Tick(dt);
            for (int i = 0; i < buttons.Count; i++) moving |= buttons[i].Tick(dt);
            if (pendingFocus && buttons.Count > 0 && buttons[0].canGrabFocus)
            {
                pendingFocus = false;
                buttons[0].Focus();
            }

            if (!open && visible && layerMotion.AtRest && (panelMotion == null || panelMotion.AtRest) && (backdropMotion == null || backdropMotion.AtRest))
                Close();
            return moving;
        }

        private void Close()
        {
            visible = false;
            layer.style.display = DisplayStyle.None;
            layer.pickingMode = PickingMode.Ignore;
        }

        private float HiddenOffset()
        {
            float h = panel.resolvedStyle.height;
            if (float.IsNaN(h) || h < 10f) h = FallbackHeight;
            return h + 32f;
        }
    }
}
