using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Alttan yükselen sayfa (telafi teklifi, seviye sonu). Sayfa "yumuşak" (smooth) yayla yükselir ve iner, örtü saydamlıkla gelir;
    /// içerik (başlık, gerekçe, düğmeler) sıralı belirir. Geri sayım, titreşim, konfeti yoktur. Düğmeler eşit boyda ve eşit ağırlıktadır.
    /// </summary>
    public sealed class SheetView
    {
        public const float FallbackHeight = 420f;

        private readonly VisualElement layer;
        private readonly VisualElement backdrop;
        private readonly VisualElement sheet;
        private readonly Label title;
        private readonly Label body;
        private readonly VisualElement buttonHost;
        private readonly MotionSettings settings;
        private readonly InputModality modality;
        private readonly ElementMotion sheetMotion;
        private readonly ElementMotion backdropMotion;
        private readonly ElementMotion titleMotion;
        private readonly ElementMotion bodyMotion;
        private readonly List<PressButton> buttons = new List<PressButton>();
        private readonly ChainReveal reveal = new ChainReveal(14f);
        private bool open;
        private bool visible;

        public SheetView(VisualElement root, MotionSettings settings, InputModality modality)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.modality = modality ?? throw new ArgumentNullException(nameof(modality));
            layer = root.Q<VisualElement>("sheet-layer");
            backdrop = root.Q<VisualElement>("sheet-backdrop");
            sheet = root.Q<VisualElement>("sheet");
            title = root.Q<Label>("sheet-title");
            body = root.Q<Label>("sheet-body");
            buttonHost = root.Q<VisualElement>("sheet-buttons");
            if (layer == null || backdrop == null || sheet == null || title == null || body == null || buttonHost == null)
                throw new InvalidOperationException("Main.uxml'de alt sayfa öğeleri (sheet-layer, sheet-backdrop, sheet, sheet-title, sheet-body, sheet-buttons) eksik");

            UiPlates.BindWidth(sheet, "sheet-panel");
            sheetMotion = new ElementMotion(sheet, settings, 1f, 0.05f);
            sheetMotion.Y.Role(FeelWords.Panel);
            backdropMotion = new ElementMotion(backdrop, settings, 1f, 0.001f);
            backdropMotion.Alpha.Role(FeelWords.Fade);
            titleMotion = new ElementMotion(title, settings, 1f, 0.05f);
            bodyMotion = new ElementMotion(body, settings, 1f, 0.05f);
            backdropMotion.Place(0f, 0f, 1f, 0f);
            sheetMotion.Place(0f, HiddenOffset(), 1f, 1f);
            Close(true);
        }

        /// <summary>Kullanıcı bir düğmeyi seçti (düğme kimliği).</summary>
        public event Action<string> Chosen;

        public bool IsOpen => open;

        /// <summary>Sayfa ekranda mı (kapanış hareketi bitene kadar görünür kalır).</summary>
        public bool IsVisible => visible;

        public IReadOnlyList<PressButton> Buttons => buttons;

        public string TitleText => title.text;

        public string BodyText => body.style.display == DisplayStyle.None ? null : body.text;

        public ElementMotion SheetMotion => sheetMotion;

        public void Show(SheetContent content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            title.text = content.Title;
            bool hasBody = !string.IsNullOrEmpty(content.Body);
            body.text = hasBody ? content.Body : string.Empty;
            body.style.display = hasBody ? DisplayStyle.Flex : DisplayStyle.None;

            buttonHost.Clear();
            buttons.Clear();
            reveal.Clear();
            reveal.Add(titleMotion);
            if (hasBody) reveal.Add(bodyMotion);
            for (int i = 0; i < content.Buttons.Count; i++)
            {
                SheetButton spec = content.Buttons[i];
                PressButton button = new PressButton(settings, modality, spec.Caption, spec.Look, spec.Price);
                string id = spec.Id;
                button.Clicked += () => OnChosen(id);
                buttonHost.Add(button);
                buttons.Add(button);
                button.Motion.Place(0f, 0f, 1f, 1f);
                reveal.Add(button.Motion);
            }

            layer.style.display = DisplayStyle.Flex;
            visible = true;
            layer.pickingMode = PickingMode.Position;
            open = true;
            backdropMotion.Alpha.Go(1f);
            sheetMotion.Y.Go(0f);
            reveal.Reset();
            // İstisna (hareket bekçisinde beyaz listede): schedule.Execute yalnız odağı bir sonraki güncellemeye bırakır; hareket sürmez.
            if (buttons.Count > 0) buttons[0].schedule.Execute(() => buttons[0].Focus());
        }

        public void Hide()
        {
            if (!open) return;
            open = false;
            layer.pickingMode = PickingMode.Ignore;
            backdropMotion.Alpha.Go(0f);
            sheetMotion.Y.Go(HiddenOffset());
        }

        /// <summary>Her kare. Hareket sürüyorsa true.</summary>
        public bool Tick(float dt)
        {
            bool moving = sheetMotion.Step(dt);
            moving |= backdropMotion.Step(dt);
            moving |= reveal.Tick(dt);
            for (int i = 0; i < buttons.Count; i++) moving |= buttons[i].Tick(dt);
            // Yalnız görünürden gizliye geçişte bir kez kapatılır (stil her kare yeniden yazılmaz).
            if (!open && visible && sheetMotion.AtRest && backdropMotion.AtRest) Close(false);
            return moving;
        }

        private void Close(bool initial)
        {
            visible = false;
            layer.style.display = DisplayStyle.None;
            layer.pickingMode = PickingMode.Ignore;
            if (initial) open = false;
        }

        private float HiddenOffset()
        {
            float h = sheet.resolvedStyle.height;
            if (float.IsNaN(h) || h < 10f) h = FallbackHeight;
            return h + 32f;
        }

        private void OnChosen(string id)
        {
            Action<string> handler = Chosen;
            if (handler != null) handler(id);
        }
    }
}
