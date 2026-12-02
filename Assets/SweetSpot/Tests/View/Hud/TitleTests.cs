using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Başlık alanı: ekranın üstünde sabit yükseklikli bir bant. Logo varsa oranı korunarak sığar (contain: hiçbir yönde germe yok);
    /// logo yoksa düz metin yedeği görünür ve yerleşim değişmez.
    /// </summary>
    public class TitleTests
    {
        [Test]
        public void TheTitleArea_HasAFixedHeight_AboutNineToTenPercent_AndNeverShrinks()
        {
            UssSheet uss = UssSheet.LoadTheme();
            string height = uss.Get(".title", "height");
            Assert.That(height, Is.Not.Null, ".title yüksekliği tanımlı olmalı (sabit alan)");
            Assert.That(height.Trim().EndsWith("%"), Is.True, "yükseklik ekran oranıdır: " + height);
            float percent = float.Parse(height.Trim().TrimEnd('%'), CultureInfo.InvariantCulture);
            Assert.That(percent, Is.InRange(8f, 10f), "telefonda ekran yüksekliğinin %8-10'u");
            Assert.That(uss.Get(".title", "flex-shrink"), Is.EqualTo("0"), "başlık alanı tahtaya yer açmak için küçülmez");
            Assert.That(uss.Get(".title", "max-height"), Is.Not.Null, "masaüstünde makul üst sınır");
            Assert.That(uss.Get(".title", "min-height"), Is.Not.Null);
        }

        /// <summary>Başlık alanı mantıksal px olarak en çok bu kadar (masaüstünde de): daha yükseği tahtadan yer çalar.</summary>
        public const float MaxTitlePx = 120f;

        /// <summary>Telefonda (844 mantıksal px yükseklik) başlığın tavanı ekranın bu oranından büyük olamaz.</summary>
        public const float MaxTitlePhoneShare = 0.12f;

        public const float PhoneHeight = 844f;

        [Test]
        public void TheTitleArea_HasAReasonableCeiling_OnPhoneAndDesktop()
        {
            // Yükseklik %9, ama tavan (max-height) yoksa ya da büyükse yüksek ekranda logo tahtayı sıkıştırır. Tavan hem mutlak (120 px)
            // hem telefonda ekranın ≤ %12'si olmalı (844 px için 101 px); gerçek tavan 96 px.
            UssSheet uss = UssSheet.LoadTheme();
            string maxValue = uss.Get(".title", "max-height");
            Assert.That(maxValue, Is.Not.Null, ".title max-height tanımlı olmalı");
            Assert.That(maxValue.Trim().EndsWith("px"), Is.True, "tavan mantıksal px olmalı: " + maxValue);
            float max = UssSheet.ParsePx(maxValue);
            float min = UssSheet.ParsePx(uss.Get(".title", "min-height"));
            float percent = float.Parse(uss.Get(".title", "height").Trim().TrimEnd('%'), CultureInfo.InvariantCulture);
            Assert.That(max, Is.LessThanOrEqualTo(MaxTitlePx), "başlık tavanı " + max + " px (en çok " + MaxTitlePx + ")");
            Assert.That(max, Is.LessThanOrEqualTo(MaxTitlePhoneShare * PhoneHeight), "başlık tavanı telefon yüksekliğinin %12'sinden büyük: " + max + " px");
            Assert.That(max, Is.GreaterThanOrEqualTo(min), "tavan tabandan küçük olamaz");
            foreach (float screen in new[] { PhoneHeight, 720f, 1080f })
            {
                float effective = Mathf.Clamp(percent / 100f * screen, min, max);
                Assert.That(effective, Is.LessThanOrEqualTo(MaxTitlePx), screen + " px yüksek ekranda başlık " + effective + " px");
            }

            float phone = Mathf.Clamp(percent / 100f * PhoneHeight, min, max);
            Assert.That(phone, Is.LessThanOrEqualTo(MaxTitlePhoneShare * PhoneHeight), "telefonda başlık " + phone + " px");
        }

        [Test]
        public void TheLogo_IsFittedKeepingItsAspect_NeverStretched()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".title", "background-size"), Is.EqualTo("contain"), "logo oranı korunarak sığmalı (contain); germe/kırpma yok");
            Assert.That(uss.Get(".title", "background-repeat"), Is.EqualTo("no-repeat"));
            Assert.That(uss.Get(".title", "background-position"), Is.EqualTo("center"));
        }

        [Test]
        public void WithTheLogo_TheTitleShowsIt_AndHidesThePlainText()
        {
            VisualElement title = new VisualElement();
            Label text = new Label("Sweet Spot");
            Texture2D logo = GameArt.Logo();
            Assert.That(logo, Is.Not.Null, "logo.png yüklenemedi");
            HudPresenter.ApplyLogo(title, text, logo);
            Assert.That(title.style.backgroundImage.value.texture, Is.SameAs(logo));
            Assert.That(text.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void WithoutTheLogo_ThePlainTextFallbackShows_AndNoImage()
        {
            VisualElement title = new VisualElement();
            Label text = new Label("Sweet Spot");
            text.style.display = DisplayStyle.None;
            HudPresenter.ApplyLogo(title, text, null);
            Assert.That(title.style.backgroundImage.value.texture, Is.Null);
            Assert.That(title.style.backgroundImage.keyword, Is.EqualTo(StyleKeyword.Null), "satır içi görüntü kalkar");
            Assert.That(text.style.display.value, Is.EqualTo(DisplayStyle.Flex), "logo yoksa düz metin yedeği görünür");
            Assert.That(text.text, Is.EqualTo("Sweet Spot"));
        }

        [Test]
        public void TheGame_ShowsTheLogoInTheTitleArea_AndKeepsTheFallbackTextInTheTree()
        {
            GameController c = ViewFixtures.NewController();
            VisualElement title = c.Root.Q<VisualElement>("title");
            Label text = c.Root.Q<Label>("title-text");
            Assert.That(title, Is.Not.Null);
            Assert.That(text, Is.Not.Null, "yedek metin ağaçta durur (logo kaybolursa görünür)");
            Assert.That(text.text, Is.EqualTo("Sweet Spot"));
            Assert.That(title.style.backgroundImage.value.texture, Is.Not.Null, "logo başlık alanında görünmeli");
            Assert.That(title.style.backgroundImage.value.texture.name, Is.EqualTo("logo"));
        }

        [Test]
        public void TheFallbackText_IsPlumAndDefaultBold()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".title__text", "color").ToUpperInvariant(), Is.EqualTo("#5A1038"));
            Assert.That(uss.Get(".title__text", "-unity-font-style"), Is.EqualTo("bold"));
        }
    }
}
