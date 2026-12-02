using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.Core.Rescue;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Plaka üstündeki yazı: (1) plakanın DÜZ İÇ ALANININ ortasında mı (yatay ve dikey, ≤ 2 px), (2) iç alana sığıyor mu (taşma, halkaya
    /// binme yok), (3) öğretici kartı telefonda en çok 4 satır mı. İç boşluk koddan gelir (<see cref="UiPlates.ContentPadding"/>, ui-metrics.json);
    /// düz iç alan bundan BAĞIMSIZ olarak plaka PNG'sinden ölçülür (<see cref="PlateInner"/>). Metin genişliği oyunun gerçek yazı tipinden
    /// (Fredoka glyph ilerlemeleri, <see cref="TextBudget"/>) ölçülür. En dar hedef telefon (390 mantıksal px).
    /// </summary>
    public class PlateTextFitTests
    {
        public const float PhoneWidth = 390f;

        /// <summary>Yazı kutusunun merkezi ile düz iç alanın merkezi arasındaki en büyük fark (mantıksal px).</summary>
        public const float MaxCentreError = 2f;

        /// <summary>Yazı ile plaka halkasının iç kenarı arasında en az bu kadar boşluk (mantıksal px).</summary>
        public const float MinTextClearance = 12f;

        /// <summary>Öğretici kartı en çok bu kadar satır olabilir (kısa, tek bakışta okunan adım).</summary>
        public const int MaxTutorialLines = 4;

        private static float[] Box(string shorthand)
        {
            string[] parts = shorthand.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            float[] v = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++) v[i] = UssSheet.ParsePx(parts[i]);
            switch (v.Length)
            {
                case 1: return new[] { v[0], v[0], v[0], v[0] };
                case 2: return new[] { v[0], v[1], v[0], v[1] };
                case 3: return new[] { v[0], v[1], v[2], v[1] };
                default: return new[] { v[0], v[1], v[2], v[3] };
            }
        }

        private static float Px(UssSheet uss, string selector, string property, float fallback = 0f)
        {
            string value = uss.Get(selector, property);
            return value == null ? fallback : UssSheet.ParsePx(value);
        }

        private static UiItemData Item(string plate)
        {
            UiItemData item = GameArt.UiItem(plate);
            Assert.That(item, Is.Not.Null, "ölçü yok: " + plate);
            return item;
        }

        /// <summary>Plaka + yükseklik + genişlik için: içerik kutusu (koddan) ile PNG'den ölçülen düz iç alanın merkez farkı (x, y).</summary>
        private static Vector2 CentreError(string plate, float width, float height)
        {
            UiItemData item = Item(plate);
            PlateInner inner = PlateInner.Measure(ArtFiles.Load("Ui/" + plate + ".png"));
            float s = height / inner.Height;
            Vector4 pad = UiPlates.ContentPadding(item, height);
            float contentX = pad.x + (width - pad.x - pad.z) * 0.5f;
            float contentY = pad.y + (height - pad.y - pad.w) * 0.5f;
            // 9-dilimde iç alanın kenarları köşe dilimlerinin içindedir: kenar uzaklıkları ölçekle, orta esner.
            float innerLeft = inner.LeftInset * s;
            float innerRight = width - inner.RightInset * s;
            float innerTop = inner.Top * s;
            float innerBottom = (inner.Bottom + 1) * s;
            return new Vector2(contentX - (innerLeft + innerRight) * 0.5f, contentY - (innerTop + innerBottom) * 0.5f);
        }

        private static IEnumerable<(string Plate, float Height, string What)> PlateCases()
        {
            UssSheet uss = UssSheet.LoadTheme();
            yield return ("btn-free", Px(uss, ".btn--large", "height"), "Oyna (büyük)");
            yield return ("btn-free", Px(uss, ".btn", "height"), "nane düğme");
            yield return ("btn-plain", Px(uss, ".btn", "height"), "krem düğme");
            foreach (string sel in new[] { ".chip", ".hud-l .chip", ".hud-xl .chip" }) yield return ("hud-chip", Px(uss, sel, "height"), "çip " + sel);
        }

        [Test]
        public void EveryPlateText_SitsOnTheCentreOfTheFlatInnerArea_WithinTwoPixels()
        {
            int checkedCases = 0;
            foreach (var c in PlateCases())
            {
                Assert.That(c.Height, Is.GreaterThan(20f), c.What + " yüksekliği okunamadı");
                foreach (float width in new[] { 120f, 362f })
                {
                    Vector2 error = CentreError(c.Plate, width, c.Height);
                    Assert.That(Mathf.Abs(error.y), Is.LessThanOrEqualTo(MaxCentreError), c.What + " dikey kayma " + error.y.ToString("0.00") + " px");
                    Assert.That(Mathf.Abs(error.x), Is.LessThanOrEqualTo(MaxCentreError), c.What + " yatay kayma " + error.x.ToString("0.00") + " px");
                    checkedCases++;
                }
            }

            Assert.That(checkedCases, Is.EqualTo(12));
        }

        /// <summary>
        /// Ölçüm yöntemi: yukarıdaki test YAZI KUTUSUNUN (satır kutusu) merkezini ölçer. UI Toolkit satır kutusunu üst çizgi ile alt çizgi
        /// arasında kurar (Fredoka: 0,974 em ve −0,236 em); harflerin gözle görülen orta noktası kutunun ortası değildir. Bu test optik
        /// merkezi yazı tipinin kendi metriklerinden hesaplar: taban çizgisi ile büyük harf yüksekliği arasındaki şeridin ortası (alt uzantılar,
        /// örneğin "y" ve "ç"nin kuyruğu, tasarımda olduğu gibi hesaba katılmaz). Sınır: bu, UI Toolkit'in satır yerleşiminin modelidir;
        /// çizilmiş pikseller ölçülmez (testler grafiksiz koşar). Ekran görüntülerinde gözle doğrulandı.
        /// </summary>
        [Test]
        public void TheCapHeightBand_OfEveryPlateText_SitsOnTheInnerAreaCentre_WithinTwoPixels()
        {
            UssSheet uss = UssSheet.LoadTheme();
            UnityEngine.TextCore.FaceInfo face = TextBudget.SemiBold.faceInfo;
            float ascent = face.ascentLine / face.pointSize;
            float descent = face.descentLine / face.pointSize;
            float cap = face.capLine / face.pointSize;
            Assert.That(cap, Is.GreaterThan(0.5f).And.LessThan(ascent), "büyük harf yüksekliği okunamadı");
            // Satır kutusunun ortasından büyük harf şeridinin ortasına uzaklık (em; artı = aşağı).
            float capOffsetEm = (ascent - cap * 0.5f) - (ascent - descent) * 0.5f;
            var cases = new[]
            {
                (Plate: "btn-free", Height: Px(uss, ".btn--large", "height"), Font: Px(uss, ".btn--large .btn__label", "font-size")),
                (Plate: "btn-free", Height: Px(uss, ".btn", "height"), Font: Px(uss, ".btn__label", "font-size")),
                (Plate: "btn-plain", Height: Px(uss, ".btn", "height"), Font: Px(uss, ".btn__label", "font-size")),
                (Plate: "hud-chip", Height: Px(uss, ".chip", "height"), Font: Px(uss, ".chip__value", "font-size")),
                (Plate: "hud-chip", Height: Px(uss, ".hud-l .chip", "height"), Font: Px(uss, ".hud-l .chip__value", "font-size")),
                (Plate: "hud-chip", Height: Px(uss, ".hud-xl .chip", "height"), Font: Px(uss, ".hud-xl .chip__value", "font-size")),
            };
            foreach (var c in cases)
            {
                float box = CentreError(c.Plate, 300f, c.Height).y;
                float optical = box + capOffsetEm * c.Font;
                Assert.That(Mathf.Abs(optical), Is.LessThanOrEqualTo(MaxCentreError),
                    c.Plate + " " + c.Height + " px, " + c.Font + " px yazı: büyük harf şeridi iç alan ortasından " + optical.ToString("0.00") + " px");
            }
        }

        [Test]
        public void TheOldCentring_WouldBeVisiblyLow_SoTheMeterMeasuresSomething()
        {
            // Ölçerin kendisi: iç boşluk sıfır olsaydı (eski düzen, yazı öğenin ortasında) "Oyna" iç alanın ≥ 3 px altında kalırdı.
            UssSheet uss = UssSheet.LoadTheme();
            float h = Px(uss, ".btn--large", "height");
            PlateInner inner = PlateInner.Measure(ArtFiles.Load("Ui/btn-free.png"));
            float s = h / inner.Height;
            float innerCentre = (inner.Top + inner.Bottom + 1) * 0.5f * s;
            Assert.That(h * 0.5f - innerCentre, Is.GreaterThanOrEqualTo(3f), "eski ortalama hatası ölçülemiyor");
        }

        [Test]
        public void ButtonAndChipTexts_HaveNoOwnMarginOrPadding_AndArePlacedByTheCodeNotTheTheme()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (string sel in new[] { ".btn__label", ".chip__value" })
            {
                Assert.That(uss.Get(sel, "margin"), Is.EqualTo("0"), sel + " kenar boşluğu");
                Assert.That(uss.Get(sel, "padding"), Is.EqualTo("0"), sel + " iç boşluğu");
            }

            foreach (string sel in new[] { ".btn", ".chip" })
            {
                foreach (string prop in new[] { "padding", "padding-top", "padding-bottom", "padding-left", "padding-right" })
                    Assert.That(uss.Get(sel, prop), Is.Null, sel + " " + prop + " temada yazılmamalı (UiPlates.FitContent yazar)");
                Assert.That(uss.Get(sel, "align-items"), Is.EqualTo("center"), sel);
                Assert.That(uss.Get(sel, "justify-content"), Is.EqualTo("center"), sel);
            }
        }

        [Test]
        public void FitContent_WritesThePaddingFromTheInnerArea_OnTheRealElement()
        {
            UnityEngine.UIElements.VisualElement e = new UnityEngine.UIElements.VisualElement();
            UiItemData item = Item("btn-plain");
            UiPlates.FitContent(e, item, 54f);
            Vector4 pad = UiPlates.ContentPadding(item, 54f);
            Assert.That(e.style.paddingTop.value.value, Is.EqualTo(pad.y).Within(0.001f));
            Assert.That(e.style.paddingBottom.value.value, Is.EqualTo(pad.w).Within(0.001f));
            Assert.That(e.style.paddingLeft.value.value, Is.EqualTo(pad.x).Within(0.001f));
            Assert.That(e.style.unitySliceScale.value, Is.EqualTo(54f / item.height).Within(0.0001f));
        }

        private static float ContentWidth(string plate, float width, float height)
        {
            Vector4 pad = UiPlates.ContentPadding(Item(plate), height);
            return width - pad.x - pad.z;
        }

        private static void AssertFits(string text, float textWidth, float fontSize, string plate, float width, float height)
        {
            float room = ContentWidth(plate, width, height);
            Vector4 pad = UiPlates.ContentPadding(Item(plate), height);
            string where = "\"" + text + "\" (" + plate + "): yazı " + textWidth.ToString("0.0") + " px, yer " + room.ToString("0.0") + " px";
            Assert.That(textWidth, Is.LessThanOrEqualTo(room), "yazı iç alana sığmıyor: " + where);
            Assert.That(TextBudget.LineHeight(fontSize, true), Is.LessThanOrEqualTo(height - pad.y - pad.w + 0.5f), "satır iç alandan yüksek: " + where);
        }

        [Test]
        public void HomeSettingsAndTutorialButtons_TextFitsTheFlatInnerArea_OnPhone()
        {
            UssSheet uss = UssSheet.LoadTheme();
            float[] homePad = Box(uss.Get(".home", "padding"));
            float home = Mathf.Min(PhoneWidth - homePad[1] - homePad[3], Px(uss, ".home__column", "max-width", float.MaxValue));
            float sheet = Mathf.Min(PhoneWidth, Px(uss, ".sheet", "max-width", float.MaxValue));
            float[] sheetPad = Box(uss.Get(".sheet", "padding"));
            float settings = sheet - sheetPad[1] - sheetPad[3];
            float[] dock = Box(uss.Get(".tutorial__dock", "padding"));
            float[] card = Box(uss.Get(".tutorial__card", "padding"));
            float tutorialButton = (PhoneWidth - dock[1] - dock[3] - card[1] - card[3] - 4f) * 0.5f - 2f * Px(uss, ".tutorial__button", "margin-left");
            float big = Px(uss, ".btn--large .btn__label", "font-size");
            float normal = Px(uss, ".btn__label", "font-size");
            float h = Px(uss, ".btn", "height");
            AssertFits(Strings.Play, TextBudget.Width(Strings.Play, big), big, "btn-free", home, Px(uss, ".btn--large", "height"));
            AssertFits(Strings.Resume, TextBudget.Width(Strings.Resume, big), big, "btn-free", home, Px(uss, ".btn--large", "height"));
            foreach (string t in new[] { Strings.HowToPlay, Strings.SettingsTitle }) AssertFits(t, TextBudget.Width(t, normal), normal, "btn-plain", home, h);
            foreach (string t in new[] { Strings.Back, Strings.HowToPlay, Strings.Home }) AssertFits(t, TextBudget.Width(t, normal), normal, "btn-plain", settings, h);
            AssertFits(Strings.Next, TextBudget.Width(Strings.Next, normal), normal, "btn-free", tutorialButton, h);
            AssertFits(Strings.Begin, TextBudget.Width(Strings.Begin, normal), normal, "btn-free", tutorialButton, h);
            AssertFits(Strings.Skip, TextBudget.Width(Strings.Skip, normal), normal, "btn-plain", tutorialButton, h);
        }

        [Test]
        public void RescueButtons_ContentFitsTheFlatInnerArea_WithClearanceFromTheRing_OnPhone()
        {
            UssSheet uss = UssSheet.LoadTheme();
            float[] sheetPad = Box(uss.Get(".sheet", "padding"));
            float buttonWidth = Mathf.Min(PhoneWidth, Px(uss, ".sheet", "max-width", float.MaxValue)) - sheetPad[1] - sheetPad[3];
            float height = Px(uss, ".btn", "height");
            float font = Px(uss, ".btn__label", "font-size");
            List<SheetButton> buttons = new List<SheetButton>(RescueSheetModel.Build(RescueOffer.Free(3, "g"), 5, Strings.PricePlaceholder).Buttons);
            buttons.Add(RescueSheetModel.Build(RescueOffer.RewardedAd(3, "g"), 5, Strings.PricePlaceholder).Buttons[0]);
            Assert.That(buttons.Count, Is.EqualTo(4));
            foreach (SheetButton button in buttons)
            {
                string plate = button.Look == ButtonLook.Primary ? "btn-free" : "btn-plain";
                float content = TextBudget.Width(button.Caption, font);
                if (button.Price != null)
                {
                    content += Px(uss, ".btn__coin", "width") + Px(uss, ".btn__coin", "margin-left") + Px(uss, ".btn__coin", "margin-right")
                        + TextBudget.Width(button.Price, font);
                }

                AssertFits(button.Label, content, font, plate, buttonWidth, height);
            }
        }

        [Test]
        public void TheContentPadding_KeepsTheTextClearOfTheRingOnBothSides()
        {
            foreach (string plate in new[] { "btn-free", "btn-plain", "hud-chip" })
            {
                UiItemData item = Item(plate);
                PlateInner inner = PlateInner.Measure(ArtFiles.Load("Ui/" + plate + ".png"));
                foreach (float h in new[] { 40f, 54f, 66f })
                {
                    float s = h / item.height;
                    Vector4 pad = UiPlates.ContentPadding(item, h);
                    Assert.That(pad.x - inner.LeftInset * s, Is.GreaterThanOrEqualTo(MinTextClearance - 0.01f), plate + " sol");
                    Assert.That(pad.z - inner.RightInset * s, Is.GreaterThanOrEqualTo(MinTextClearance - 0.01f), plate + " sağ");
                }
            }
        }

        [Test]
        public void TheChips_NeverShrink_AndTheirTextFitsAtEveryHudSize()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Assert.That(uss.Get(".chip", "flex-shrink"), Is.EqualTo("0"), "çip sıkışmamalı");
            foreach (string level in new[] { "", ".hud-l ", ".hud-xl " })
            {
                float h = Px(uss, level + ".chip", "height");
                float label = Px(uss, level + ".chip__label", "font-size");
                float value = Px(uss, level + ".chip__value", "font-size");
                Vector4 pad = UiPlates.ContentPadding(Item("hud-chip"), h);
                Assert.That(TextBudget.LineHeight(value, true), Is.LessThanOrEqualTo(h - pad.y - pad.w + 0.5f), level + "çip sayısı iç alandan yüksek");
                Assert.That(label, Is.GreaterThanOrEqualTo(14f));
            }
        }

        [Test]
        public void TheTopBar_FitsThePhoneColumn_AtNaturalChipWidths_ForTheDemoLevel()
        {
            UssSheet uss = UssSheet.LoadTheme();
            GameController c = ViewFixtures.NewController();
            float h = Px(uss, ".chip", "height");
            Vector4 pad = UiPlates.ContentPadding(Item("hud-chip"), h);
            float label = Px(uss, ".chip__label", "font-size");
            float value = Px(uss, ".chip__value", "font-size");
            float moves = pad.x + TextBudget.Width(Strings.MovesLabel, label) + 6f + TextBudget.Width("99", value) + pad.z;
            float total = moves;
            for (int i = 0; i < c.Hud.GoalCount; i++)
            {
                total += Px(uss, ".chip--goal", "margin-left") + pad.x + Px(uss, ".chip__icon", "width") + Px(uss, ".chip__icon", "margin-right")
                    + TextBudget.Width(Strings.GoalCount(c.Hud.GoalSpec(i).Target), value) + pad.z;
            }

            float[] screenPad = Box(uss.Get(".screen", "padding"));
            Assert.That(c.Hud.GoalCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(total, Is.LessThanOrEqualTo(PhoneWidth - screenPad[1] - screenPad[3]), "üst çubuk telefona sığmıyor: " + total.ToString("0.0"));
        }

        /// <summary>Öğretici kartının telefondaki metin genişliği.</summary>
        private static float TutorialTextWidth(UssSheet uss, float screenWidth)
        {
            float[] dock = Box(uss.Get(".tutorial__dock", "padding"));
            float[] card = Box(uss.Get(".tutorial__card", "padding"));
            float cardWidth = Mathf.Min(screenWidth - dock[1] - dock[3], Px(uss, ".tutorial__card", "max-width", float.MaxValue));
            return cardWidth - card[1] - card[3] - 2f * Px(uss, ".tutorial__card", "border-width")
                - Px(uss, ".tutorial__text", "padding-left") - Px(uss, ".tutorial__text", "padding-right");
        }

        [Test]
        public void EveryTutorialText_BeforeAndAfterTheMove_WrapsToAtMostFourLines_OnPhone()
        {
            UssSheet uss = UssSheet.LoadTheme();
            float font = Px(uss, ".tutorial__text", "font-size");
            float width = TutorialTextWidth(uss, PhoneWidth);
            List<string> texts = new List<string>
            {
                Strings.TutorialSwap, Strings.TutorialSwapHint, Strings.TutorialGoals, Strings.TutorialMoves, Strings.TutorialStrip(2),
                Strings.TutorialStripAfter(5, 18), Strings.TutorialGoalsAfter("purple", false, 12, 18), Strings.TutorialGoalsAfter("box", true, 2, 18),
                Strings.TutorialMovesAfter(19, false), Strings.TutorialMovesAfter(19, true)
            };
            foreach (string text in texts)
            {
                List<string> lines = TextBudget.Wrap(text, font, width);
                Assert.That(lines.Count, Is.LessThanOrEqualTo(MaxTutorialLines), lines.Count + " satır (" + width + " px): " + string.Join(" / ", lines.ToArray()));
            }
        }
    }
}
