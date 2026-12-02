using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using SweetSpot.Core.Rescue;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Telafi sayfasındaki üç düğmenin görsel eşitliği (tasarım belgesi §8 "ret seçeneği eşit görünür", "EQUAL visual weight",
    /// WCAG 1.4.3 / 1.4.11). Düğmeler artık plaka görselidir: dolgu ve çerçeve renkleri plaka PNG'lerinden PİKSEL ÖRNEKLENEREK ölçülür
    /// (USS'in başvurduğu görüntüden), yazı rengi USS token'ından çözülür. Eşikler gevşemez: yazı >= 4,5:1 (plaka dolgusuna karşı),
    /// kenar >= 3:1 (alt sayfa yüzeyine karşı; dört kenar ayrı ölçülür, her kenarda halka bandının medyanı, en zayıf kenar sınanır:
    /// <see cref="MeasureEdges"/>). Sprite ile USS uyuşmazlığı (yanlış plaka, kayık dilim) kırmızı verir.
    /// </summary>
    public class ButtonEqualityTests
    {
        public const double MinTextContrast = 4.5;
        public const double MinBorderContrast = 3.0;

        private static readonly Regex Resource = new Regex(@"^resource\(""(?<path>[^""]+)""\)$");

        private struct Look
        {
            public string Name;
            public string Plate;
            public float Height;
            public float BorderLogicalPx;
            public Color Border;
            public Color Fill;
            public Color Text;
            public float FontSize;
            public string FontStyle;
            public double TextContrast;
            public double BorderContrast;
            public EdgeContrast Edges;
        }

        private static string PlateOf(UssSheet uss, string cls, bool pressed)
        {
            string selector = "." + cls + (pressed ? ".btn--pressed" : string.Empty);
            string value = pressed ? uss.Get(selector, "background-image") : uss.First("background-image", selector, ".btn");
            Assert.That(value, Is.Not.Null, selector + " için background-image yok");
            Match m = Resource.Match(value.Trim());
            Assert.That(m.Success, Is.True, selector + " background-image resource(\"...\") olmalı: " + value);
            string path = m.Groups["path"].Value;
            Assert.That(path, Does.StartWith("Art/Ui/"));
            return path.Substring("Art/Ui/".Length);
        }

        /// <summary>Alt sayfa yüzeyi: sheet-panel görselinin gövde rengi (düğmelerin durduğu zemin).</summary>
        private static Color SheetSurface()
        {
            Raster panel = ArtFiles.Load("Ui/sheet-panel.png");
            Color32 c = ArtFiles.Pixel(panel, panel.Width / 2, panel.Height * 3 / 5);
            Assert.That(c.a, Is.EqualTo(255), "panel gövdesi opak olmalı");
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, 1f);
        }

        /// <summary>Bir plakanın dört kenarındaki halka bandının MEDYAN kontrastı (alt sayfa yüzeyine karşı) ve medyan pikselin rengi.</summary>
        public struct EdgeContrast
        {
            public double Top;
            public double Bottom;
            public double Left;
            public double Right;
            public Color WeakestColor;
            public int Samples;

            public double Weakest => System.Math.Min(System.Math.Min(Top, Bottom), System.Math.Min(Left, Right));

            public string WeakestSide => Weakest == Top ? "üst" : Weakest == Bottom ? "alt" : Weakest == Left ? "sol" : "sağ";

            public override string ToString()
            {
                return "üst " + Top.ToString("0.00") + " / alt " + Bottom.ToString("0.00") + " / sol " + Left.ToString("0.00") + " / sağ " + Right.ToString("0.00")
                    + " (en zayıf " + WeakestSide + ")";
            }
        }

        /// <summary>Halka bandının bittiği yer: dolguyla kontrastı bundan küçük piksel "dolgu gibi" sayılır.</summary>
        public const double FillLikeContrast = 1.3;

        /// <summary>Bu kadar ardışık "dolgu gibi" piksel gelince bant biter (halkanın içindeki 1-3 piksellik parlama çizgisi bandı bitirmez).</summary>
        public const int FillRun = 6;

        /// <summary>
        /// Halka kenarı ölçümü (WCAG 1.4.11, kenar ≥ 3:1). YÖNTEM: dört yön ayrı ayrı ölçülür. Üst/alt: genişliğin orta %40'ındaki her
        /// sütunda dışarıdan içeri; sol/sağ: yüksekliğin orta %20'sindeki her satırda (yuvarlak ucun en dış noktası) dışarıdan içeri taranır.
        /// Her tarama çizgisinde bant = ilk tam opak (alfa ≥ 250) pikselden başlayıp <see cref="FillRun"/> ardışık "dolgu gibi" (dolguyla
        /// kontrastı &lt; <see cref="FillLikeContrast"/>) piksele kadar olan pikseller (o son dolgu-gibi dizi hariç). Bir yönün bütün bant
        /// piksellerinin yüzeye karşı kontrastlarının MEDYANI o yönün değeridir; dört yönün en küçüğü plakanın kenar kontrastıdır.
        /// GEREKÇE: tek "en koyu piksel" halkanın tek bir koyu vuruşunu ölçer, halkanın çoğu soluk olsa da geçer (eski testin açığı); ortalama
        /// ise birkaç çok koyu kenar yumuşatma pikseliyle şişebilir. Medyan, bandın en az yarısının eşiği geçtiğini söyler: göz halkayı
        /// çoğunluğuyla görür; içteki ince beyaz parlama çizgisi azınlıktadır ve sonucu belirleyemez. En zayıf yön sınanır, çünkü en soluk kenar
        /// düğmenin sınırının kaybolduğu yerdir.
        /// </summary>
        public static EdgeContrast MeasureEdges(Raster r, Color surface)
        {
            Color32 f = ArtFiles.Pixel(r, r.Width / 2, r.Height / 2);
            Color fill = new Color(f.r / 255f, f.g / 255f, f.b / 255f, 1f);
            List<Color>[] bands = { new List<Color>(), new List<Color>(), new List<Color>(), new List<Color>() };
            for (int x = r.Width * 3 / 10; x < r.Width * 7 / 10; x++)
            {
                Scan(r, fill, x, 0, 0, 1, r.Height / 2, bands[0]);
                Scan(r, fill, x, r.Height - 1, 0, -1, r.Height / 2, bands[1]);
            }

            for (int y = r.Height * 4 / 10; y < r.Height * 6 / 10; y++)
            {
                Scan(r, fill, 0, y, 1, 0, r.Width / 2, bands[2]);
                Scan(r, fill, r.Width - 1, y, -1, 0, r.Width / 2, bands[3]);
            }

            EdgeContrast e = new EdgeContrast();
            Color[] medianColor = new Color[4];
            double[] value = new double[4];
            for (int k = 0; k < 4; k++)
            {
                Assert.That(bands[k].Count, Is.GreaterThan(0), "halka bandı bulunamadı (yön " + k + ")");
                bands[k].Sort((a, b) => Contrast.Ratio(a, surface).CompareTo(Contrast.Ratio(b, surface)));
                medianColor[k] = bands[k][bands[k].Count / 2];
                value[k] = Contrast.Ratio(medianColor[k], surface);
                e.Samples += bands[k].Count;
            }

            e.Top = value[0];
            e.Bottom = value[1];
            e.Left = value[2];
            e.Right = value[3];
            int weakest = 0;
            for (int k = 1; k < 4; k++)
            {
                if (value[k] < value[weakest]) weakest = k;
            }

            e.WeakestColor = medianColor[weakest];
            return e;
        }

        private static void Scan(Raster r, Color fill, int x, int y, int dx, int dy, int steps, List<Color> band)
        {
            List<Color> line = new List<Color>();
            bool started = false;
            int run = 0;
            for (int s = 0; s < steps; s++, x += dx, y += dy)
            {
                Color32 p = ArtFiles.Pixel(r, x, y);
                if (!started)
                {
                    if (p.a < 250) continue;
                    started = true;
                }

                Color c = new Color(p.r / 255f, p.g / 255f, p.b / 255f, 1f);
                run = Contrast.Ratio(c, fill) < FillLikeContrast ? run + 1 : 0;
                line.Add(c);
                if (run == FillRun)
                {
                    line.RemoveRange(line.Count - FillRun, FillRun);
                    band.AddRange(line);
                    return;
                }
            }

            // Dolguya varılamadıysa (plaka değil) bant sayılmaz.
        }

        /// <summary>
        /// Plakanın dolgusu (merkez piksel), kenar kontrastı (<see cref="MeasureEdges"/>: dört yön, bant medyanı, en zayıf yön) ve çerçeve
        /// kalınlığı (kaynak piksel).
        /// </summary>
        private static void SamplePlate(string plate, out Color fill, out EdgeContrast edges, out int thickness, out int sourceHeight)
        {
            Raster r = ArtFiles.Load("Ui/" + plate + ".png");
            Color32 f = ArtFiles.Pixel(r, r.Width / 2, r.Height / 2);
            Assert.That(f.a, Is.GreaterThanOrEqualTo(250), plate + " dolgusu opak olmalı");
            fill = new Color(f.r / 255f, f.g / 255f, f.b / 255f, 1f);
            int x = r.Width / 2;
            edges = MeasureEdges(r, SheetSurface());
            // Kalınlık: orta sütunda dolgudan belirgin ayrışan (kontrast >= 1,8:1) opak piksellerin sayısı, iki çizgiye (üst ve alt) bölünür.
            int stroke = 0;
            for (int y = 0; y < r.Height; y++)
            {
                Color32 p = ArtFiles.Pixel(r, x, y);
                if (p.a < 250) continue;
                Color c = new Color(p.r / 255f, p.g / 255f, p.b / 255f, 1f);
                if (Contrast.Ratio(c, fill) >= 1.8) stroke++;
            }

            thickness = Mathf.RoundToInt(stroke / 2f);
            sourceHeight = r.Height;
        }

        private static Look Resolve(UssSheet uss, string cls, bool dark, bool pressed = false)
        {
            Dictionary<string, string> tokens = uss.Tokens(dark);
            Look look = new Look { Name = cls + (pressed ? ":basılı" : string.Empty) };
            look.Plate = PlateOf(uss, cls, pressed);
            look.Height = UssSheet.ParsePx(uss.First("height", "." + cls, ".btn"));
            int thickness;
            int sourceHeight;
            Color fill;
            EdgeContrast edges;
            SamplePlate(look.Plate, out fill, out edges, out thickness, out sourceHeight);
            look.Fill = fill;
            look.Border = edges.WeakestColor;
            look.Edges = edges;
            // Ölçek, normal plakanın yüksekliğinden gelir (PressButton: basılı plaka da aynı ölçekle çizilir).
            int normalHeight;
            Color unusedFill;
            EdgeContrast unusedEdges;
            int unusedThickness;
            SamplePlate(PlateOf(uss, cls, false), out unusedFill, out unusedEdges, out unusedThickness, out normalHeight);
            look.BorderLogicalPx = thickness * (look.Height / normalHeight);
            string textValue = uss.First("color", "." + cls + " .btn__label", ".btn__label", "Label");
            look.Text = Contrast.Over(UssSheet.ParseColor(UssSheet.Resolve(textValue, tokens)), look.Fill);
            look.FontSize = UssSheet.ParsePx(uss.First("font-size", "." + cls + " .btn__label", ".btn__label"));
            look.FontStyle = uss.First("-unity-font-style", "." + cls + " .btn__label", ".btn__label") ?? "normal";
            look.TextContrast = Contrast.Ratio(look.Text, look.Fill);
            look.BorderContrast = edges.Weakest;
            return look;
        }

        private static IEnumerable<bool> Themes()
        {
            yield return false;
            yield return true;
        }

        private static string Describe(Look l, bool dark)
        {
            return (dark ? "koyu " : "açık ") + l.Name + " (" + l.Plate + "): yazı " + l.TextContrast.ToString("0.00") + ":1, kenar (en zayıf yön medyanı) "
                + l.BorderContrast.ToString("0.00") + ":1 [" + l.Edges + "], dolgu " + (Color32)l.Fill + ", kenar rengi " + (Color32)l.Border + ", çerçeve " + l.BorderLogicalPx.ToString("0.0") + " px";
        }

        [Test]
        public void AllThreeButtons_HaveTheSameSizeAndTypeWeight_InBothThemes()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (bool dark in Themes())
            {
                Look primary = Resolve(uss, "btn--primary", dark);
                Look outlined = Resolve(uss, "btn--outlined", dark);
                Look plain = Resolve(uss, "btn--plain", dark);
                foreach (Look other in new[] { outlined, plain })
                {
                    Assert.That(other.Height, Is.EqualTo(primary.Height), Describe(other, dark) + " boyu farklı");
                    Assert.That(other.BorderLogicalPx, Is.EqualTo(primary.BorderLogicalPx).Within(1.0f), Describe(other, dark) + " çerçeve kalınlığı farklı");
                    Assert.That(other.FontSize, Is.EqualTo(primary.FontSize), Describe(other, dark) + " yazı boyu farklı");
                    Assert.That(other.FontStyle, Is.EqualTo(primary.FontStyle), Describe(other, dark) + " yazı ağırlığı farklı");
                }

                Assert.That(primary.FontStyle, Is.EqualTo("bold"));
                Assert.That(primary.FontSize, Is.GreaterThanOrEqualTo(16f), "düğme yazısı büyük ve okunur olmalı");
                Assert.That(primary.BorderLogicalPx, Is.GreaterThan(1.5f), "çerçeve ölçülemedi ya da görünmez");
            }
        }

        [Test]
        public void EveryButton_TextAtLeast4_5_And_BorderAtLeast3_ToOne_InBothThemes_AlsoWhenPressed()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (bool dark in Themes())
            {
                foreach (string cls in new[] { "btn--primary", "btn--outlined", "btn--plain" })
                {
                    foreach (bool pressed in new[] { false, true })
                    {
                        Look l = Resolve(uss, cls, dark, pressed);
                        Assert.That(l.TextContrast, Is.GreaterThanOrEqualTo(MinTextContrast), Describe(l, dark));
                        Assert.That(l.BorderContrast, Is.GreaterThanOrEqualTo(MinBorderContrast), Describe(l, dark));
                    }
                }
            }
        }

        [Test]
        public void LeaveLevel_IsTheVeryPlateOfThePaidContinue_SoItLooksExactlyAsStrong()
        {
            // Dürüstlük: ücretli devam, reddetmekten daha belirgin olamaz. Aynı plaka, aynı dilimler, aynı dolgu/kenar/yazı.
            UssSheet uss = UssSheet.LoadTheme();
            foreach (bool dark in Themes())
            {
                foreach (bool pressed in new[] { false, true })
                {
                    Look paid = Resolve(uss, "btn--outlined", dark, pressed);
                    Look leave = Resolve(uss, "btn--plain", dark, pressed);
                    Assert.That(leave.Plate, Is.EqualTo(paid.Plate), "çıkış düğmesi ücretli devamla AYNI plaka olmalı");
                    Assert.That(leave.Border, Is.EqualTo(paid.Border), Describe(leave, dark) + " / " + Describe(paid, dark));
                    Assert.That(leave.Fill, Is.EqualTo(paid.Fill), Describe(leave, dark));
                    Assert.That(leave.Text, Is.EqualTo(paid.Text), Describe(leave, dark));
                    Assert.That(leave.BorderContrast, Is.GreaterThanOrEqualTo(MinBorderContrast), Describe(leave, dark));
                    foreach (string prop in new[] { "-unity-slice-left", "-unity-slice-top", "-unity-slice-right", "-unity-slice-bottom" })
                    {
                        string suffix = pressed ? ".btn--pressed" : string.Empty;
                        Assert.That(uss.First(prop, ".btn--plain" + suffix, ".btn"), Is.EqualTo(uss.First(prop, ".btn--outlined" + suffix, ".btn")), prop);
                    }
                }
            }
        }

        [Test]
        public void ThePrimary_DiffersOnlyByItsFill_MintAgainstCream()
        {
            UssSheet uss = UssSheet.LoadTheme();
            Look primary = Resolve(uss, "btn--primary", false);
            Look plain = Resolve(uss, "btn--plain", false);
            float distance = Mathf.Abs(primary.Fill.r - plain.Fill.r) + Mathf.Abs(primary.Fill.g - plain.Fill.g) + Mathf.Abs(primary.Fill.b - plain.Fill.b);
            Assert.That(distance, Is.GreaterThan(0.12f), "birincil dolgu ikincilden ayrışmalı");
            Assert.That(primary.Fill.g, Is.GreaterThan(primary.Fill.r), "birincil nane yeşili (yeşil kanal baskın)");
            // Kenar ağırlığı aynı: ikisi de çerçevenin sayfa yüzeyine karşı kontrastı yakın (hiçbiri soluk bırakılmadı).
            Assert.That(Mathf.Abs((float)(primary.BorderContrast - plain.BorderContrast)), Is.LessThan(2.5f));
        }

        [Test]
        public void PressedPlates_AreDarkerThanTheirNormalPlates_AndStillReadable()
        {
            UssSheet uss = UssSheet.LoadTheme();
            foreach (string cls in new[] { "btn--primary", "btn--plain" })
            {
                Look normal = Resolve(uss, cls, false);
                Look pressed = Resolve(uss, cls, false, true);
                Assert.That(Contrast.Luminance(pressed.Fill), Is.LessThan(Contrast.Luminance(normal.Fill)), cls + " basılı plaka daha koyu olmalı");
                Assert.That(pressed.TextContrast, Is.GreaterThanOrEqualTo(MinTextContrast), cls + " basılıyken de okunmalı");
            }
        }

        [Test]
        public void EveryPlateRuleInTheTheme_UsesTheMeasuredSlices_OfItsImage()
        {
            // Sprite ile USS uyuşmazlığı: USS'in başvurduğu her plakanın -unity-slice-* değerleri, kesicinin ölçüp yazdığı değerlerle aynı olmalı.
            UssSheet uss = UssSheet.LoadTheme();
            UiMetricsData metrics = JsonUtility.FromJson<UiMetricsData>(ArtFiles.ReadText("Ui/ui-metrics.json"));
            int checkedPlates = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in uss.Rules)
            {
                string image;
                if (!rule.Value.TryGetValue("background-image", out image)) continue;
                Match m = Resource.Match(image.Trim());
                if (!m.Success || !m.Groups["path"].Value.StartsWith("Art/Ui/")) continue;
                string name = m.Groups["path"].Value.Substring("Art/Ui/".Length);
                UiItemData item = metrics.Find(name);
                Assert.That(item, Is.Not.Null, rule.Key + " bilinmeyen plakaya başvuruyor: " + name);
                Assert.That(ArtFiles.Exists("Ui/" + name + ".png"), Is.True, rule.Key + ": " + name + " dosyası yok");
                if (name == "coin") continue;
                Assert.That(UssSheet.ParsePx(rule.Value["-unity-slice-left"]), Is.EqualTo(item.left), rule.Key + " sol dilim (" + name + ")");
                Assert.That(UssSheet.ParsePx(rule.Value["-unity-slice-top"]), Is.EqualTo(item.top), rule.Key + " üst dilim (" + name + ")");
                Assert.That(UssSheet.ParsePx(rule.Value["-unity-slice-right"]), Is.EqualTo(item.right), rule.Key + " sağ dilim (" + name + ")");
                Assert.That(UssSheet.ParsePx(rule.Value["-unity-slice-bottom"]), Is.EqualTo(item.bottom), rule.Key + " alt dilim (" + name + ")");
                checkedPlates++;
            }

            Assert.That(checkedPlates, Is.GreaterThanOrEqualTo(9), "test önkoşulu: çip, 3 düğme + 2 basılı + 2 basılı varyant, alt sayfa plakaları USS'te tanımlı");
        }

        [Test]
        public void ThePlateText_IsDarkPlum_InBothThemes_OnEveryPlate()
        {
            // Plaka üstündeki yazı iki temada da koyu erik: plaka rengi temaya bağlı olmadığından yazı da bağlı değil.
            UssSheet uss = UssSheet.LoadTheme();
            foreach (bool dark in Themes())
            {
                Dictionary<string, string> tokens = uss.Tokens(dark);
                Color ink = UssSheet.ParseColor(UssSheet.Resolve("var(--plate-ink)", tokens));
                Assert.That(ink.r, Is.EqualTo(0x5A / 255f).Within(0.01f), "erik rengi (#5A1038)");
                Assert.That(ink.g, Is.EqualTo(0x10 / 255f).Within(0.01f));
                foreach (string selector in new[] { ".chip__value", ".chip__label", ".setting__label", ".tutorial__text", ".sheet__title", ".sheet__body", ".btn__label" })
                {
                    string color = uss.Get(selector, "color");
                    Assert.That(color, Is.Not.Null, selector + " rengi tanımlı olmalı");
                    Assert.That(UssSheet.Resolve(color, tokens), Does.StartWith("#"), selector);
                    Color resolved = UssSheet.ParseColor(UssSheet.Resolve(color, tokens));
                    Assert.That(Contrast.Ratio(resolved, SheetSurface()), Is.GreaterThanOrEqualTo(MinTextContrast), selector + " alt sayfa yüzeyine karşı");
                }
            }
        }

        [Test]
        public void RescueSheet_UsesTheseThreeLooks_AndThePaidContinueIsNeverPrimary()
        {
            SheetContent content = RescueSheetModel.Build(RescueOffer.Free(3, "gerekçe"), 5, Strings.PricePlaceholder);
            Assert.That(content.Buttons.Count, Is.EqualTo(3));
            Assert.That(content.Buttons[0].Look, Is.EqualTo(ButtonLook.Primary));
            Assert.That(content.Buttons[1].Id, Is.EqualTo(RescueSheetModel.ContinueId));
            Assert.That(content.Buttons[1].Look, Is.Not.EqualTo(ButtonLook.Primary));
            Assert.That(content.Buttons[1].Label, Does.Contain(Strings.PricePlaceholder), "fiyat düğmede açık");
            Assert.That(content.Buttons[1].Price, Is.EqualTo(Strings.PricePlaceholder), "fiyat jeton simgesinin yanında ayrı gösterilir");
            Assert.That(content.Buttons[2].Id, Is.EqualTo(RescueSheetModel.LeaveId));
            Assert.That(content.Buttons[2].Label, Is.EqualTo(Strings.Leave));
        }

        [Test]
        public void ContrastHelper_MatchesKnownWcagValues()
        {
            // Ölçüm aracının kendisi: siyah/beyaz 21:1, aynı renk 1:1, #777777 beyaz üstünde ≈ 4,48:1 (bilinen WCAG örneği).
            Assert.That(Contrast.Ratio(Color.black, Color.white), Is.EqualTo(21.0).Within(0.01));
            Assert.That(Contrast.Ratio(Color.white, Color.white), Is.EqualTo(1.0).Within(0.001));
            Assert.That(Contrast.Ratio(UssSheet.ParseColor("#777777"), Color.white), Is.EqualTo(4.48).Within(0.01));
            // Eski soluk çıkış kenarı (#B9B3A6, açık yüzey #FBF9F4) 3:1'in altında kalır: test bunu yakalamalı.
            Assert.That(Contrast.Ratio(UssSheet.ParseColor("#B9B3A6"), UssSheet.ParseColor("#FBF9F4")), Is.LessThan(MinBorderContrast));
        }

        /// <summary>Sentetik hap plaka: şeffaf pay, dört kenarda verilen halka renkleri, halkanın ortasında 2 piksel beyaz parlama, düz dolgu.</summary>
        private static Raster SyntheticPlate(Color32 top, Color32 bottom, Color32 side, Color32 fill)
        {
            const int w = 200;
            const int h = 60;
            const int margin = 4;
            const int ring = 8;
            Raster r = new Raster(w, h);
            for (int y = margin; y < h - margin; y++)
            {
                for (int x = margin; x < w - margin; x++)
                {
                    Color32 c = fill;
                    int fromTop = y - margin;
                    int fromBottom = h - margin - 1 - y;
                    int fromSide = Mathf.Min(x - margin, w - margin - 1 - x);
                    if (fromSide < ring) c = side;
                    if (fromTop < ring) c = top;
                    if (fromBottom < ring) c = bottom;
                    bool streak = (fromTop == 3 || fromTop == 4) && fromSide >= ring;
                    if (streak) c = new Color32(255, 255, 255, 255);
                    r.Set(x, y, c.r, c.g, c.b, 255);
                }
            }

            return r;
        }

        [Test]
        public void EdgeMeter_OnASyntheticPlate_ReadsEachSideSeparately_AndReportsTheWeakest()
        {
            // Ölçüm aracının kendisi: bilinen renklerle kurulmuş plakada her yönün medyanı o yönün halka rengidir (2 piksellik beyaz parlama
            // 8 piksellik bandın azınlığıdır); soluk üst kenar en zayıf yön olarak raporlanır ve eşiğin altında kalır.
            Color surface = UssSheet.ParseColor("#FDE8CD");
            Color32 strong = new Color32(150, 40, 140, 255);
            Color32 pale = new Color32(243, 117, 245, 255);
            Color32 fill = new Color32(250, 235, 236, 255);
            double strongRatio = Contrast.Ratio(new Color(150 / 255f, 40 / 255f, 140 / 255f), surface);
            double paleRatio = Contrast.Ratio(new Color(243 / 255f, 117 / 255f, 245 / 255f), surface);

            EdgeContrast good = MeasureEdges(SyntheticPlate(strong, strong, strong, fill), surface);
            Assert.That(good.Top, Is.EqualTo(strongRatio).Within(0.01), good.ToString());
            Assert.That(good.Bottom, Is.EqualTo(strongRatio).Within(0.01), good.ToString());
            Assert.That(good.Left, Is.EqualTo(strongRatio).Within(0.01), good.ToString());
            Assert.That(good.Right, Is.EqualTo(strongRatio).Within(0.01), good.ToString());
            Assert.That(good.Weakest, Is.GreaterThanOrEqualTo(MinBorderContrast));

            EdgeContrast weakTop = MeasureEdges(SyntheticPlate(pale, strong, strong, fill), surface);
            Assert.That(weakTop.Top, Is.EqualTo(paleRatio).Within(0.01), weakTop.ToString());
            Assert.That(weakTop.WeakestSide, Is.EqualTo("üst"));
            Assert.That(weakTop.Weakest, Is.LessThan(MinBorderContrast), "soluk halka (ölçülen btn-plain üst rengi) eşiği geçmemeli");
            Assert.That(weakTop.Bottom, Is.EqualTo(strongRatio).Within(0.01), "alt kenar üstün solukluğundan etkilenmemeli");
        }

        [Test]
        public void EveryButtonPlate_AllFourRingEdges_MedianAtLeast3_ToOne_AgainstTheSheetSurface()
        {
            // Üç düğmenin bütün plakaları (normal + basılı) aynı ölçümden geçer; ölçülen değerler hata mesajında ve test çıktısında.
            Color surface = SheetSurface();
            foreach (string plate in new[] { "btn-free", "btn-free-pressed", "btn-plain", "btn-plain-pressed" })
            {
                EdgeContrast e = MeasureEdges(ArtFiles.Load("Ui/" + plate + ".png"), surface);
                TestContext.Out.WriteLine(plate + ": " + e + ", örnek " + e.Samples + " piksel");
                Assert.That(e.Samples, Is.GreaterThan(200), plate + " halka bandı çok az örnek verdi");
                Assert.That(e.Weakest, Is.GreaterThanOrEqualTo(MinBorderContrast), plate + ": " + e);
            }
        }

        [Test]
        public void PressingAButton_PutsOnThePressedPlate_AndReleasingTakesItOff()
        {
            // Basılı plaka gerçekten kullanılır: işaretçi basınca sınıf eklenir, bırakınca kalkar; USS'te her görünümün basılı kuralı farklı bir
            // plaka seçer. (Panelsiz EditMode'da UI Toolkit olayı gönderilemez; PointerDown/Up olayları aynı yöntemleri çağırır.)
            UssSheet uss = UssSheet.LoadTheme();
            foreach (ButtonLook look in new[] { ButtonLook.Primary, ButtonLook.Outlined, ButtonLook.Plain })
            {
                PressButton button = new PressButton(new SweetSpot.View.Springs.MotionSettings(), new InputModality(), "x", look);
                int clicks = 0;
                button.Clicked += () => clicks++;
                Assert.That(button.ClassListContains(PressButton.PressedClass), Is.False);

                button.PointerPressed(7);
                Assert.That(button.ClassListContains(PressButton.PressedClass), Is.True, look + ": basınca basılı plaka sınıfı eklenmeli");
                Assert.That(button.IsPressed, Is.True);
                button.PointerReleased(7, false);
                Assert.That(button.ClassListContains(PressButton.PressedClass), Is.False, look + ": bırakınca basılı sınıf kalkmalı");
                Assert.That(clicks, Is.EqualTo(0), "dışarıda bırakılınca etkinleşmez");

                button.PointerPressed(7);
                button.PointerReleased(7, true);
                Assert.That(clicks, Is.EqualTo(1), "içeride bırakılınca bir kez etkinleşir");
                Assert.That(button.ClassListContains(PressButton.PressedClass), Is.False);

                string cls = look == ButtonLook.Primary ? "btn--primary" : look == ButtonLook.Outlined ? "btn--outlined" : "btn--plain";
                Assert.That(button.ClassListContains(cls), Is.True);
                string pressedPlate = uss.Get("." + cls + "." + PressButton.PressedClass, "background-image");
                Assert.That(pressedPlate, Is.Not.Null, cls + " için basılı kuralı yok");
                Assert.That(pressedPlate, Is.Not.EqualTo(uss.Get("." + cls, "background-image")), cls + ": basılı kural farklı plaka seçmeli");
            }
        }

        [Test]
        public void PointerEvents_ReachThePressMethods_ThroughTheCallbacksThePressButtonRegistered()
        {
            // Yukarıdaki test PointerPressed/PointerReleased'ı doğrudan çağırır; RegisterCallback<PointerDownEvent/PointerUpEvent> satırları
            // silinse yine yeşil kalırdı. YÖNTEM: gerçek bir çalışma zamanı paneli (GameObject + UIDocument + PanelSettings; sahne gerekmez)
            // kurulur, düğme panele eklenir, gerçek olay nesneleri panelin dağıtıcısıyla gönderilir. Denenip elenenler: panelsiz SendEvent olay
            // dağıtmaz; panelsiz IEventHandler.HandleEvent geri çağrıları çalıştırmaz (yayılma evresi yok); kaynak taraması davranışı değil
            // metni sınar. Kayıt silinirse olay düğmeye ulaşmaz, sınıf eklenmez/kalkmaz: kırmızı. DOĞRULANAMADI: PointerCaptureOutEvent
            // kaydı (RegisterCallback<PointerCaptureOutEvent>): ReleasePointer sonrası PointerCaptureOutEvent düğmeye ulaşmadı (nedeni
            // araştırılmadı); elle kurulan PointerCaptureOutEvent geçersiz işaretçi numarasıyla panelde çöker (IndexOutOfRange).
            // Dokunma (Touch) olayı kullanılır: boş GetPooled() geçersiz işaretçi numarası taşır. NOT: bırakınca panel yakalamayı kendi bırakır
            // (yakalama kaybı Release()'i çağırır), bu yüzden PointerUpEvent kaydı silinse basılı sınıf yine kalkar; kaydı yalnız
            // "içeride bırakınca etkinleşir" davranışı ayırt eder (aşağıdaki UnityTest).
            GameObject host = new GameObject("press-button-panel");
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            try
            {
                UIDocument document = host.AddComponent<UIDocument>();
                document.panelSettings = panelSettings;
                Assert.That(document.rootVisualElement, Is.Not.Null, "test önkoşulu: panel kuruldu");
                foreach (ButtonLook look in new[] { ButtonLook.Primary, ButtonLook.Outlined, ButtonLook.Plain })
                {
                    PressButton button = new PressButton(new SweetSpot.View.Springs.MotionSettings(), new InputModality(), "x", look);
                    document.rootVisualElement.Add(button);
                    Assert.That(button.panel, Is.Not.Null, "test önkoşulu: düğme panele bağlı");

                    Send(button, PointerDownEvent.GetPooled(FingerTouch(TouchPhase.Began), EventModifiers.None));
                    Assert.That(button.IsPressed, Is.True, look + ": PointerDownEvent PointerPressed'a bağlı olmalı");
                    Assert.That(button.ClassListContains(PressButton.PressedClass), Is.True, look + ": PointerDownEvent basılı plaka sınıfını eklemeli");

                    Send(button, PointerUpEvent.GetPooled(FingerTouch(TouchPhase.Ended), EventModifiers.None));
                    Assert.That(button.IsPressed, Is.False, look + ": PointerUpEvent PointerReleased'a bağlı olmalı");
                    Assert.That(button.ClassListContains(PressButton.PressedClass), Is.False, look + ": PointerUpEvent basılı sınıfı kaldırmalı");
                    button.RemoveFromHierarchy();
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(panelSettings);
            }
        }

        // PointerUpEvent kaydını ayıran davranış: düğmenin İÇİNDE bırakınca Clicked tetiklenir (worldBound.Contains). Bunun için panel
        // yerleşimi gerekir; UnityTest birkaç kare bekler. Düğme dev boydadır: bırakma konumu nereye düşerse düşsün içeridedir.
        [UnityTest]
        public System.Collections.IEnumerator ReleasingInsideTheButton_ActivatesIt_ThroughThePointerUpCallback()
        {
            GameObject host = new GameObject("press-button-panel-2");
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            try
            {
                UIDocument document = host.AddComponent<UIDocument>();
                document.panelSettings = panelSettings;
                PressButton button = new PressButton(new SweetSpot.View.Springs.MotionSettings(), new InputModality(), "x", ButtonLook.Primary);
                button.style.position = Position.Absolute;
                button.style.left = -50000;
                button.style.top = -50000;
                button.style.width = 100000;
                button.style.height = 100000;
                document.rootVisualElement.Add(button);
                int clicks = 0;
                button.Clicked += () => clicks++;
                // Yerleşim yoksa worldBound NaN'dir (Yoga'nın hesaplanmamış değeri). Edit modunda çalışma zamanı panellerini oyun döngüsü
                // günceller; batch'te yerleşim ilk karede yapılır, ama Editor penceresi koşusunda 60 karede de yapılmadığı görüldü (neden
                // doğrulanamadı). Bu yüzden yerleşim panelin kendi güncellemesi çağrılarak zorlanır; kare beklemek yedek yoldur.
                ForceLayout(button);
                for (int frame = 0; frame < 60 && !(button.worldBound.width > 1f); frame++)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    yield return null;
                }
                Assert.That(button.worldBound.width, Is.GreaterThan(1f), "test önkoşulu: panel yerleşimi yapıldı");
                Send(button, PointerDownEvent.GetPooled(FingerTouch(TouchPhase.Began), EventModifiers.None));
                Assert.That(button.IsPressed, Is.True);
                Send(button, PointerUpEvent.GetPooled(FingerTouch(TouchPhase.Ended), EventModifiers.None));
                Assert.That(clicks, Is.EqualTo(1), "düğmenin içinde bırakılınca PointerUpEvent kaydı düğmeyi etkinleştirmeli");
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(panelSettings);
            }
        }

        // Çalışma zamanı panelinin kendi güncellemesini (RuntimePanel.Update, Unity'nin iç API'si) hemen çalıştırır: stil çözümü ve
        // yerleşim o çağrıda yapılır. Yöntem bulunamazsa (Unity sürümü değişti) sessizce geçilir; çağıran kare bekleme yoluna düşer.
        private static void ForceLayout(VisualElement element)
        {
            IPanel panel = element.panel;
            if (panel == null) return;
            System.Reflection.MethodInfo update = panel.GetType().GetMethod("Update",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null);
            if (update != null) update.Invoke(panel, null);
        }

        private static Touch FingerTouch(TouchPhase phase)
        {
            return new Touch { fingerId = 0, phase = phase, position = Vector2.zero, type = TouchType.Direct };
        }

        private static void Send(VisualElement target, EventBase evt)
        {
            using (evt)
            {
                evt.target = target;
                target.SendEvent(evt);
            }
        }
    }
}
