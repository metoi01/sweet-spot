using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Oyun ekranındaki küçük menü düğmesi (üç çizgi): ayarlar sayfasını açar. Basış <see cref="PressButton"/> ile aynı fizikle
    /// ("kısa ve sert" ölçek yayı; reduced-motion açıkken yalnız saydamlık), odak halkası yayla belirir. Klavye: Tab odak, Enter/Boşluk açar.
    /// Çizgiler UXML'de düz öğelerdir (raster görsel yok).
    /// </summary>
    public sealed class MenuButton
    {
        private readonly VisualElement element;
        private readonly MotionSettings settings;
        private readonly InputModality modality;
        private readonly ElementMotion ringMotion;
        private bool pressed;
        private int lastEventFrame = -1;

        public MenuButton(VisualElement element, MotionSettings settings, InputModality modality)
        {
            this.element = element ?? throw new ArgumentNullException(nameof(element));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.modality = modality ?? throw new ArgumentNullException(nameof(modality));
            element.focusable = true;
            element.tabIndex = 0;
            Motion = new ElementMotion(element, settings, 1f, 0.001f);
            Motion.Scale.Role(FeelWords.Press);
            Motion.Alpha.Role(FeelWords.Fade);
            VisualElement ring = new VisualElement();
            ring.AddToClassList("menu-button__ring");
            ring.pickingMode = PickingMode.Ignore;
            ring.style.position = Position.Absolute;
            element.Add(ring);
            ringMotion = new ElementMotion(ring, settings, 1f, 0.001f);
            ringMotion.Alpha.Role(FeelWords.Focus);
            ringMotion.Place(0f, 0f, 1f, 0f);

            element.RegisterCallback<PointerDownEvent>(e =>
            {
                Press();
                element.CapturePointer(e.pointerId);
                e.StopPropagation();
            });
            element.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!pressed) return;
                e.StopPropagation();
                if (element.HasPointerCapture(e.pointerId)) element.ReleasePointer(e.pointerId);
                bool inside = element.worldBound.Contains(e.position);
                Release();
                if (inside) Activate();
            });
            element.RegisterCallback<PointerCaptureOutEvent>(e => Release());
            element.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Space)
                {
                    modality.Keyboard = true;
                    e.StopPropagation();
                    ActivateOncePerFrame();
                }
                else if (e.keyCode == KeyCode.Tab)
                {
                    modality.Keyboard = true;
                }
            });
            element.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                ActivateOncePerFrame();
            });
            element.RegisterCallback<FocusInEvent>(e => ringMotion.Alpha.Go(modality.Keyboard ? 1f : 0f));
            element.RegisterCallback<FocusOutEvent>(e => ringMotion.Alpha.Go(0f));
        }

        public event Action Clicked;

        public VisualElement Element => element;

        public ElementMotion Motion { get; }

        public bool IsPressed => pressed;

        public void Activate()
        {
            Action handler = Clicked;
            if (handler != null) handler();
        }

        /// <summary>İşaretçi basıldı (testler de buradan geçer): düğme küçülür ya da (reduced-motion) solar.</summary>
        public void Press()
        {
            modality.Keyboard = false;
            pressed = true;
            if (settings.ReducedMotion) Motion.Alpha.Go(PressButton.PressedAlpha);
            else Motion.Scale.Go(PressButton.PressedScale);
        }

        public void Release()
        {
            if (!pressed) return;
            pressed = false;
            Motion.Scale.Go(1f);
            Motion.Alpha.Go(1f);
        }

        public bool Tick(float dt)
        {
            bool moving = Motion.Step(dt);
            moving |= ringMotion.Step(dt);
            return moving;
        }

        private void ActivateOncePerFrame()
        {
            if (lastEventFrame == Time.frameCount) return;
            lastEventFrame = Time.frameCount;
            Activate();
        }
    }
}
