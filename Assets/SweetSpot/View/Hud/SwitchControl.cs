using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Anahtar (Hareketi azalt, Koyu tema). Başparmak "ağırca" (weighty: m 2,6 · 1,5 Hz · ζ 0,78) bir yaydır; yolun ucundaki duvar
    /// aşımı yakalar (başparmak rayından çıkmaz). Açık/kapalı rengi saydamlık yayıyla geçer. Klavye: Tab odak, Enter/Boşluk çevirir.
    /// </summary>
    public sealed class SwitchControl : VisualElement
    {
        /// <summary>Başparmağın yol uzunluğu (piksel): ray 46 − başparmak 20 − iki kenar payı 2·3.</summary>
        public const float Travel = 20f;

        private readonly InputModality modality;
        private readonly VisualElement onFill;
        private readonly VisualElement thumb;
        private readonly VisualElement ring;
        private readonly ElementMotion thumbMotion;
        private readonly ElementMotion fillMotion;
        private readonly ElementMotion ringMotion;
        private int lastEventFrame = -1;
        private bool value;

        public SwitchControl(MotionSettings settings, InputModality modality, bool initial)
        {
            this.modality = modality ?? throw new ArgumentNullException(nameof(modality));
            AddToClassList("switch");
            focusable = true;
            tabIndex = 0;

            onFill = new VisualElement();
            onFill.AddToClassList("switch__on");
            onFill.pickingMode = PickingMode.Ignore;
            Add(onFill);
            thumb = new VisualElement();
            thumb.AddToClassList("switch__thumb");
            thumb.pickingMode = PickingMode.Ignore;
            Add(thumb);
            ring = new VisualElement();
            ring.AddToClassList("switch__ring");
            ring.pickingMode = PickingMode.Ignore;
            ring.style.position = Position.Absolute;
            Add(ring);

            thumbMotion = new ElementMotion(thumb, settings, 1f, 0.01f);
            thumbMotion.X.Role(FeelWords.Thumb);
            fillMotion = new ElementMotion(onFill, settings, 1f, 0.001f);
            fillMotion.Alpha.Role(FeelWords.Fade);
            ringMotion = new ElementMotion(ring, settings, 1f, 0.001f);
            ringMotion.Alpha.Role(FeelWords.Focus);
            ringMotion.Place(0f, 0f, 1f, 0f);

            value = initial;
            thumbMotion.Place(initial ? Travel : 0f, 0f, 1f, 1f);
            fillMotion.Place(0f, 0f, 1f, initial ? 1f : 0f);

            RegisterCallback<ClickEvent>(e =>
            {
                modality.Keyboard = false;
                Toggle();
            });
            RegisterCallback<KeyDownEvent>(OnKeyDown);
            RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                TogglePerFrame();
            });
            RegisterCallback<FocusInEvent>(e => ringMotion.Alpha.Go(modality.Keyboard ? 1f : 0f));
            RegisterCallback<FocusOutEvent>(e => ringMotion.Alpha.Go(0f));
        }

        public bool Value => value;

        public ElementMotion ThumbMotion => thumbMotion;

        public event Action<bool> ValueChanged;

        /// <summary>Değeri verir; başparmak yayla yeni uca gider.</summary>
        public void SetValue(bool newValue, bool notify)
        {
            if (value == newValue) return;
            value = newValue;
            thumbMotion.X.Go(value ? Travel : 0f);
            fillMotion.Alpha.Go(value ? 1f : 0f);
            if (notify)
            {
                Action<bool> handler = ValueChanged;
                if (handler != null) handler(value);
            }
        }

        public void Toggle()
        {
            SetValue(!value, true);
        }

        public bool Tick(float dt)
        {
            bool moving = thumbMotion.Step(dt);
            moving |= fillMotion.Step(dt);
            moving |= ringMotion.Step(dt);
            // Duvar: yolun uçlarındaki aşım başparmağı rayından çıkarmaz.
            float x = thumbMotion.X.Value;
            if (thumbMotion.X.Target >= Travel && x > Travel) thumbMotion.X.Snap(Travel);
            else if (thumbMotion.X.Target <= 0f && x < 0f) thumbMotion.X.Snap(0f);
            return moving;
        }

        private void TogglePerFrame()
        {
            if (lastEventFrame == Time.frameCount) return;
            lastEventFrame = Time.frameCount;
            Toggle();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.keyCode == KeyCode.Space)
            {
                modality.Keyboard = true;
                evt.StopPropagation();
                TogglePerFrame();
                return;
            }

            if (evt.keyCode == KeyCode.Tab) modality.Keyboard = true;
        }
    }
}
