using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Oyun ekranı yazıları net mi: her yazı tam mürekkep (soluk "-soft" ton yok, yarı saydamlık yok) ve gerçek zeminine karşı >= 4,5:1.
    /// Çip yazısı çip plakasının PNG'sinden örneklenen dolguya, açıklama satırı tema zeminine, menü düğmesi zemine karşı ölçülür.
    /// Ayrıca oyun ekranında süs ve dolgu öğe kalmadı mı (ipucu plakası, hazır noktası, ayar anahtarları) UXML ve USS'ten okunur.
    /// </summary>
    public class ScreenTextTests
    {
        public const double MinTextContrast = 4.5;
        public const double MinBorderContrast = 3.0;

        /// <summary>Oyun ekranında ve sayfalarda görünen yazıların seçicileri: hepsi tam mürekkep olmalı.</summary>
        private static readonly string[] InkSelectors =
        {
            ".chip__label", ".chip__value", ".caption", ".setting__label", ".tutorial__text", ".btn__label", ".title__text", "Label"
        };

        private static IEnumerable<bool> Themes()
        {
            yield return false;
            yield return true;
        }

        private static Color Token(UssSheet uss, string token, bool dark)
        {
            return UssSheet.ParseColor(UssSheet.Resolve("var(" + token + ")", uss.Tokens(dark)));
        }

        private static Color Resolved(UssSheet uss, string selector, string property, bool dark)
        {
            string value = uss.Get(selector, property);
            Assert.That(value, Is.Not.Null, selector + " " + property + " tanımlı olmalı");
            return UssSheet.ParseColor(UssSheet.Resolve(value, uss.Tokens(dark)));
        }

        /// <summary>Çip plakasının dolgusu: plaka PNG'sinin ortasındaki opak piksel.</summary>
        private static Color ChipFill()
        {
            Raster chip = ArtFiles.Load("Ui/hud-chip.png");
            Color32 c = ArtFiles.Pixel(chip, chip.Width / 2, chip.Height / 2);
            Assert.That(c.a, Is.EqualTo(255), "çip gövdesi opak olmalı");
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
        }

        [Test]
        public void ScreenTexts_UseTheFullInk_NeverTheSoftTone_AndAreNeverTranslucent()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (string selector in InkSelectors)
            {
                string color = uss.Get(selector, "color");
                if (color == null) continue;
                Assert.That(color, Does.Not.Contain("-soft"), selector + " soluk tonla yazılmış: " + color);
                Assert.That(uss.Get(selector, "opacity"), Is.Null, selector + " yarı saydam olmamalı");
                foreach (bool dark in Themes())
                {
                    Color c = UssSheet.ParseColor(UssSheet.Resolve(color, uss.Tokens(dark)));
                    Assert.That(c.a, Is.EqualTo(1f), selector + " rengi saydam olmamalı");
                }
            }

            // Ölçümün kapsamı: hamle etiketi, sayılar ve şerit açıklaması gerçekten tanımlı.
            Assert.That(uss.Get(".chip__label", "color"), Is.Not.Null);
            Assert.That(uss.Get(".caption", "color"), Is.Not.Null);
        }

        [Test]
        public void ChipTexts_AtLeast4_5_ToOne_AgainstTheChipPlatesOwnFill()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Color fill = ChipFill();
            foreach (bool dark in Themes())
            {
                foreach (string selector in new[] { ".chip__label", ".chip__value" })
                {
                    double ratio = Contrast.Ratio(Resolved(uss, selector, "color", dark), fill);
                    Assert.That(ratio, Is.GreaterThanOrEqualTo(MinTextContrast), selector + (dark ? " koyu" : " açık") + " temada çip dolgusuna karşı " + ratio.ToString("0.00"));
                }
            }
        }

        [Test]
        public void TheStripCaption_AtLeast4_5_ToOne_AgainstTheScreenGround_InBothThemes()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (bool dark in Themes())
            {
                double ratio = Contrast.Ratio(Resolved(uss, ".caption", "color", dark), Token(uss, "--color-bg", dark));
                Assert.That(ratio, Is.GreaterThanOrEqualTo(MinTextContrast), (dark ? "koyu" : "açık") + " temada açıklama " + ratio.ToString("0.00"));
            }
        }

        [Test]
        public void TheMenuButton_EdgeAtLeast3_ToOne_AgainstTheGround_AndItsBarsReadable()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Color fill = Resolved(uss, ".menu-button", "background-color", false);
            Color bars = Resolved(uss, ".menu-button__bar", "background-color", false);
            Assert.That(Contrast.Ratio(bars, fill), Is.GreaterThanOrEqualTo(MinTextContrast), "çizgiler dairenin dolgusuna karşı");
            foreach (bool dark in Themes())
            {
                Color edge = Resolved(uss, ".menu-button", "border-color", dark);
                Color ground = Token(uss, "--color-bg", dark);
                // Kenar ya da dolgu zeminden ayrışmalı (düğmenin sınırı görünür).
                double ratio = System.Math.Max(Contrast.Ratio(edge, ground), Contrast.Ratio(fill, ground));
                Assert.That(ratio, Is.GreaterThanOrEqualTo(MinBorderContrast), (dark ? "koyu" : "açık") + " temada menü düğmesi sınırı " + ratio.ToString("0.00"));
            }
        }

        [Test]
        public void TheTutorialCard_TextReadable_AndItsEdgeVisible()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Color card = Resolved(uss, ".tutorial__card", "background-color", false);
            Color edge = Resolved(uss, ".tutorial__card", "border-color", false);
            foreach (bool dark in Themes())
            {
                Assert.That(Contrast.Ratio(Resolved(uss, ".tutorial__text", "color", dark), card), Is.GreaterThanOrEqualTo(MinTextContrast));
                Assert.That(Contrast.Ratio(edge, card), Is.GreaterThanOrEqualTo(MinBorderContrast), "kart kenarı");
            }
        }

        [Test]
        public void TheGameScreen_HasNoFillerElements_NoHintPlaque_NoReadyDot_NoSettingSwitches()
        {
            string uxml = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Assets/SweetSpot/View/Layout/Main.uxml")));
            int columnStart = uxml.IndexOf("name=\"column\"", System.StringComparison.Ordinal);
            int columnEnd = uxml.IndexOf("name=\"home\"", System.StringComparison.Ordinal);
            Assert.That(columnStart, Is.GreaterThan(0));
            Assert.That(columnEnd, Is.GreaterThan(columnStart), "ana ekran oyun sütunundan sonra gelir");
            string column = uxml.Substring(columnStart, columnEnd - columnStart);
            Assert.That(column, Does.Not.Contain("name=\"hint\""), "ipucu/slogan plakası oyun ekranında olmamalı");
            Assert.That(column, Does.Not.Contain("ready-dot"), "anlamsız hazır noktası olmamalı");
            Assert.That(column, Does.Not.Contain("setting"), "ayar anahtarları oyun ekranında değil, ayarlar sayfasında");
            Assert.That(uxml, Does.Contain("name=\"setting-reduced\""), "anahtarlar ayarlar sayfasında duruyor");

            UssSheet uss = UssSheet.LoadTheme();
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in uss.Rules)
            {
                string image;
                if (rule.Value.TryGetValue("background-image", out image)) Assert.That(image, Does.Not.Contain("hint-plaque"), rule.Key);
            }
        }
    }
}
