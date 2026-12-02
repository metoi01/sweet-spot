using System;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Ana ekran (logo, "Oyna", "Nasıl oynanır", "Ayarlar") ve ayarlar sayfası (iki anahtar, "Nasıl oynanır", "Ana ekran", "Geri").
    /// Yalnız görünüm ve düğme bağlantısı: hangi sayfanın açık olduğuna <see cref="GameController"/> karar verir.
    /// Düğmeler telafi sayfasıyla aynı plaka ailesidir (<see cref="PressButton"/>); "Oyna" tek nane dolgulu ve daha büyük düğmedir.
    /// </summary>
    public sealed class MenuScreens
    {
        public MenuScreens(VisualElement root, MotionSettings settings, InputModality modality, bool reducedMotion, bool dark)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (modality == null) throw new ArgumentNullException(nameof(modality));

            VisualElement home = Require<VisualElement>(root, "home");
            VisualElement logo = Require<VisualElement>(root, "home-logo");
            HudPresenter.ApplyLogo(logo, root.Q<Label>("home-logo-text"), GameArt.Logo());
            VisualElement homeButtons = Require<VisualElement>(root, "home-buttons");
            Home = new PageView(home, null, null, settings, false);
            Home.AddRevealed(logo);
            PlayButton = new PressButton(settings, modality, Strings.Play, ButtonLook.Primary);
            PlayButton.AddToClassList("btn--large");
            HowToButton = new PressButton(settings, modality, Strings.HowToPlay, ButtonLook.Plain);
            SettingsButton = new PressButton(settings, modality, Strings.SettingsTitle, ButtonLook.Plain);
            foreach (PressButton b in new[] { PlayButton, HowToButton, SettingsButton })
            {
                homeButtons.Add(b);
                Home.AddButton(b);
            }

            VisualElement layer = Require<VisualElement>(root, "settings-layer");
            VisualElement sheet = Require<VisualElement>(root, "settings-sheet");
            UiPlates.BindWidth(sheet, "sheet-panel");
            Settings = new PageView(layer, sheet, Require<VisualElement>(root, "settings-backdrop"), settings, true);
            Label title = Require<Label>(root, "settings-title");
            title.text = Strings.SettingsTitle;
            Settings.AddRevealed(title);
            Require<Label>(root, "setting-reduced-label").text = Strings.ReducedMotion;
            Require<Label>(root, "setting-dark-label").text = Strings.DarkTheme;
            VisualElement reducedRow = Require<VisualElement>(root, "setting-reduced");
            VisualElement darkRow = Require<VisualElement>(root, "setting-dark");
            ReducedSwitch = new SwitchControl(settings, modality, reducedMotion);
            DarkSwitch = new SwitchControl(settings, modality, dark);
            reducedRow.Add(ReducedSwitch);
            darkRow.Add(DarkSwitch);
            Settings.AddRevealed(reducedRow);
            Settings.AddRevealed(darkRow);

            VisualElement settingsButtons = Require<VisualElement>(root, "settings-buttons");
            SettingsHowToButton = new PressButton(settings, modality, Strings.HowToPlay, ButtonLook.Plain);
            HomeButton = new PressButton(settings, modality, Strings.Home, ButtonLook.Plain);
            BackButton = new PressButton(settings, modality, Strings.Back, ButtonLook.Plain);
            foreach (PressButton b in new[] { BackButton, SettingsHowToButton, HomeButton })
            {
                settingsButtons.Add(b);
                Settings.AddButton(b);
            }
        }

        public PageView Home { get; }

        public PageView Settings { get; }

        public PressButton PlayButton { get; }

        public PressButton HowToButton { get; }

        public PressButton SettingsButton { get; }

        public PressButton SettingsHowToButton { get; }

        /// <summary>Ayarlardan ana ekrana dönüş: yalnız ayarlar oyundan açıldığında görünür.</summary>
        public PressButton HomeButton { get; }

        public PressButton BackButton { get; }

        public SwitchControl ReducedSwitch { get; }

        public SwitchControl DarkSwitch { get; }

        /// <summary>"Ana ekran" düğmesini gösterir ya da gizler (ana ekrandan açılan ayarlarda gereksiz).</summary>
        public void ShowHomeButton(bool show)
        {
            HomeButton.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public bool Tick(float dt)
        {
            bool moving = Home.Tick(dt);
            moving |= Settings.Tick(dt);
            moving |= ReducedSwitch.Tick(dt);
            moving |= DarkSwitch.Tick(dt);
            return moving;
        }

        private static T Require<T>(VisualElement root, string name) where T : VisualElement
        {
            T found = root.Q<T>(name);
            if (found == null) throw new InvalidOperationException("Main.uxml'de '" + name + "' öğesi yok");
            return found;
        }
    }
}
