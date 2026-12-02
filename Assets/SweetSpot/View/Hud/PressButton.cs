using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Basış hareketli buton: basılınca ölçek yayı "kısa ve sert" (stiff, snappy) ile küçülür, bırakınca döner; odak halkası yayla belirir.
    /// Reduced-motion açıkken ölçek yerine yalnız saydamlık değişir. Klavye: Tab ile odak, Enter/Boşluk ile etkinleşir.
    /// </summary>
    public sealed class PressButton : VisualElement
    {
        public const float PressedScale = 0.96f;
        public const float PressedAlpha = 0.72f;

        private readonly MotionSettings settings;
        private readonly InputModality modality;
        private readonly Label label;
        private readonly Label sub;
        private readonly string price;
        private readonly Label priceLabel;
        private readonly VisualElement ring;
        private readonly ElementMotion ringMotion;
        private bool pressed;
        private int lastEventFrame = -1;
        private EventCallback<GeometryChangedEvent> binder;

        /// <param name="price">Ücretli devamın fiyatı: verilirse yüzde yazının yanında jeton simgesiyle gösterilir.</param>
        public PressButton(MotionSettings settings, InputModality modality, string text, ButtonLook look, string price = null)
        {
            this.price = price;
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.modality = modality ?? throw new ArgumentNullException(nameof(modality));
            AddToClassList("btn");
            focusable = true;
            tabIndex = 0;

            label = new Label(text);
            label.AddToClassList("btn__label");
            label.pickingMode = PickingMode.Ignore;
            Add(label);
            if (price != null)
            {
                VisualElement coin = new VisualElement();
                coin.AddToClassList("btn__coin");
                coin.pickingMode = PickingMode.Ignore;
                Add(coin);
                priceLabel = new Label(price);
                priceLabel.AddToClassList("btn__label");
                priceLabel.AddToClassList("btn__price");
                priceLabel.pickingMode = PickingMode.Ignore;
                Add(priceLabel);
            }

            sub = new Label(string.Empty);
            sub.AddToClassList("btn__sub");
            sub.pickingMode = PickingMode.Ignore;
            sub.style.display = DisplayStyle.None;
            Add(sub);

            ring = new VisualElement();
            ring.AddToClassList("btn__ring");
            ring.pickingMode = PickingMode.Ignore;
            ring.style.position = Position.Absolute;
            Add(ring);

            Motion = new ElementMotion(this, settings, 1f, 0.001f);
            Motion.Scale.Role(FeelWords.Press);
            Motion.Alpha.Role(FeelWords.Fade);
            ringMotion = new ElementMotion(ring, settings, 1f, 0.001f);
            ringMotion.Alpha.Role(FeelWords.Focus);
            ringMotion.Place(0f, 0f, 1f, 0f);
            SetLook(look);

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(e => Release());
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                ActivateOncePerFrame();
            });
            RegisterCallback<FocusInEvent>(e => ringMotion.Alpha.Go(modality.Keyboard ? 1f : 0f));
            RegisterCallback<FocusOutEvent>(e => ringMotion.Alpha.Go(0f));
        }

        /// <summary>Basış, yerleşme ve giriş hareketlerinin gövdesi.</summary>
        public ElementMotion Motion { get; }

        /// <summary>Düğmeye basılıp bırakıldı (ya da klavyeyle etkinleştirildi).</summary>
        public event Action Clicked;

        public string Text => price == null ? label.text : label.text + " · " + price;

        public ButtonLook Look { get; private set; }

        public void SetText(string text)
        {
            label.text = text;
        }

        public void SetLook(ButtonLook look)
        {
            Look = look;
            // Plaka yüksekliği sabittir; ölçek, görünümün normal plakasının yüksekliğinden gelir (basılı plaka aynı ölçekle çizilir).
            if (binder != null) UnregisterCallback(binder);
            binder = BindPlate(look == ButtonLook.Primary ? "btn-free" : "btn-plain");
            RemoveFromClassList("btn--primary");
            RemoveFromClassList("btn--outlined");
            RemoveFromClassList("btn--plain");
            switch (look)
            {
                case ButtonLook.Primary: AddToClassList("btn--primary"); break;
                case ButtonLook.Outlined: AddToClassList("btn--outlined"); break;
                default: AddToClassList("btn--plain"); break;
            }
        }

        private EventCallback<GeometryChangedEvent> BindPlate(string item)
        {
            // Dilim ölçeği ve yazının iç alanın ortasına oturduğu iç boşluk tek yerden (UiPlates.FitContent).
            EventCallback<GeometryChangedEvent> callback = e => UiPlates.FitContent(this, GameArt.UiItem(item), e.newRect.height);
            RegisterCallback(callback);
            return callback;
        }

        /// <summary>Etkinleştirir (fare, klavye ve testler aynı yoldan geçer).</summary>
        public void Activate()
        {
            Action handler = Clicked;
            if (handler != null) handler();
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

        /// <summary>Basılı durumun USS sınıfı: Theme.uss'te ".btn--x.btn--pressed" kuralları basılı plakayı seçer.</summary>
        public const string PressedClass = "btn--pressed";

        /// <summary>Şu an basılı mı (işaretçi düğmenin üstünde tutuluyor).</summary>
        public bool IsPressed => pressed;

        private void OnPointerDown(PointerDownEvent evt)
        {
            PointerPressed(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!pressed) return;
            evt.StopPropagation();
            PointerReleased(evt.pointerId, worldBound.Contains(evt.position));
        }

        /// <summary>
        /// İşaretçi basıldı (PointerDownEvent bunu çağırır; panelsiz EditMode testleri de aynı yoldan geçer, çünkü UI Toolkit olayları
        /// panele bağlı olmayan öğeye gönderilmez): basılı plaka sınıfı eklenir, ölçek yayı küçülür.
        /// </summary>
        public void PointerPressed(int pointerId)
        {
            modality.Keyboard = false;
            pressed = true;
            AddToClassList(PressedClass);
            this.CapturePointer(pointerId);
            if (settings.ReducedMotion) Motion.Alpha.Go(PressedAlpha);
            else Motion.Scale.Go(PressedScale);
        }

        /// <summary>İşaretçi bırakıldı (PointerUpEvent bunu çağırır): basılı sınıfı kalkar; düğmenin içinde bırakıldıysa etkinleşir.</summary>
        public void PointerReleased(int pointerId, bool inside)
        {
            if (!pressed) return;
            Release();
            if (this.HasPointerCapture(pointerId)) this.ReleasePointer(pointerId);
            if (inside) Activate();
        }

        private void Release()
        {
            if (!pressed) return;
            pressed = false;
            RemoveFromClassList(PressedClass);
            Motion.Scale.Go(1f);
            Motion.Alpha.Go(1f);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.keyCode == KeyCode.Space)
            {
                modality.Keyboard = true;
                evt.StopPropagation();
                ActivateOncePerFrame();
                return;
            }

            if (evt.keyCode == KeyCode.Tab) modality.Keyboard = true;
        }
    }
}
