using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Art
{
    /// <summary>
    /// Kesicinin çekirdeği GERÇEK kaynak görselin küçük kırpıntılarında (art-source/ diskten okunur, bellekte kopyalanır; kaynak değişmez):
    /// zemin kaldırma (sabit beklentiler, nesne eşiği değişince sonuç değişir), gölge nötrleştirme (koyu temada macenta parıltı yok) ve düğme
    /// halkası kontrast tabanı. Ayrıca diskteki bütün çıktılarda gölge doygunluğu ve opak lavanta kıymık kontrolü.
    /// </summary>
    public class SlicerOnRealArtTests
    {
        private static readonly Color32 Lavender = new Color32(233, 225, 245, 255);

        /// <summary>Kaynak sayfada vişne hücresi (2400x1600 sayfanın sol üst hücresi; vişne ≈ x 72..408, y 204..588).</summary>
        private static readonly RectInt CherryCell = new RectInt(0, 120, 480, 560);

        /// <summary>Kaynak arayüz kitinde "btn-plain" plakası ve altındaki pembe yansıma (plaka ≈ x 414..1152, y 624..780).</summary>
        private static readonly RectInt PlainButtonCell = new RectInt(380, 590, 810, 230);

        // Vişne kırpıntısının sabitlenmiş beklentileri (bu kesici sürümüyle ölçüldü; çekirdek değişirse bilerek güncellenir).
        public const int CherryOpaque = 69586;
        public const int CherrySoft = 9572;
        public const int PinnedTolerance = 60;

        private static Raster LoadSource(string relative, RectInt cell)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
            Raster sheet = ArtSlicer.Load(path);
            Raster crop = new Raster(cell.width, cell.height);
            for (int y = 0; y < cell.height; y++)
            {
                for (int x = 0; x < cell.width; x++)
                {
                    int s = sheet.Index(cell.x + x, cell.y + y);
                    crop.Set(x, y, sheet.Data[s], sheet.Data[s + 1], sheet.Data[s + 2], sheet.Data[s + 3]);
                }
            }

            return crop;
        }

        private static void Count(Raster r, out int opaque, out int soft)
        {
            opaque = 0;
            soft = 0;
            for (int i = 0; i < r.Width * r.Height; i++)
            {
                byte a = r.Data[i * 4 + 3];
                if (a == 255) opaque++;
                else if (a > 0) soft++;
            }
        }

        [Test]
        public void Matte_OnARealCherryCell_KeepsFixedShape_AndTheObjectThresholdMatters()
        {
            Raster src = LoadSource(ArtSlicer.SheetSource, CherryCell);
            Raster result = ArtSlicer.Matte(src, Lavender).Image;
            foreach (Vector2Int corner in new[] { new Vector2Int(0, 0), new Vector2Int(src.Width - 1, 0), new Vector2Int(0, src.Height - 1), new Vector2Int(src.Width - 1, src.Height - 1) })
            {
                Assert.That(ArtFiles.Pixel(result, corner.x, corner.y).a, Is.EqualTo(0), "köşe şeffaf olmalı: " + corner);
            }

            Color32 mid = ArtFiles.Pixel(result, 260, 340);
            Assert.That(mid.a, Is.EqualTo(255), "vişnenin gövdesi opak olmalı");
            Assert.That(mid.r, Is.GreaterThan(mid.g + 80), "gövde kırmızı olmalı: " + mid);

            int opaque;
            int soft;
            Count(result, out opaque, out soft);
            TestContext.Out.WriteLine("vişne: opak " + opaque + ", yumuşak (0<a<255) " + soft);
            // Çekirdek deterministik; dar pay yalnız kayan nokta farkları için. Eşik 6→60 olunca toplam fark ~650 piksel: ikisinden biri en az
            // ~320 kayar, bu paylardan büyüktür (aşağıdaki karşılaştırma bunu ayrıca güvenceye alır).
            Assert.That(opaque, Is.EqualTo(CherryOpaque).Within(PinnedTolerance), "opak alan sabit beklentiden saptı (opak " + opaque + ", yumuşak " + soft + ")");
            Assert.That(soft, Is.EqualTo(CherrySoft).Within(PinnedTolerance), "yumuşak kenar/gölge piksel sayısı sabit beklentiden saptı (opak " + opaque + ", yumuşak " + soft + ")");

            // Nesne eşiği gerçekten iş görür: 6 yerine 60 olursa vişnenin soluk kenarı nesne sayılmaz, sonuç belirgin biçimde değişir.
            int opaque60;
            int soft60;
            Count(ArtSlicer.Matte(src, Lavender, false, 60f).Image, out opaque60, out soft60);
            TestContext.Out.WriteLine("eşik 60: opak " + opaque60 + ", yumuşak " + soft60);
            Assert.That(Mathf.Abs(opaque60 - opaque) + Mathf.Abs(soft60 - soft), Is.GreaterThan(4 * PinnedTolerance), "nesne eşiği sonucu değiştirmiyor");
        }

        /// <summary>Gölge bölgesi (8 komşusunda tam opak piksel olmayan yarı saydam pikseller) için alfa ağırlıklı ortalama renklilik (max−min, 0..1).</summary>
        public static float ShadowChroma(Raster r, out int count)
        {
            double sr = 0;
            double sg = 0;
            double sb = 0;
            double sw = 0;
            count = 0;
            for (int y = 0; y < r.Height; y++)
            {
                for (int x = 0; x < r.Width; x++)
                {
                    int i = r.Index(x, y);
                    byte a = r.Data[i + 3];
                    if (a == 0 || a == 255 || NearOpaque(r, x, y)) continue;
                    double w = a / 255.0;
                    sr += r.Data[i] * w;
                    sg += r.Data[i + 1] * w;
                    sb += r.Data[i + 2] * w;
                    sw += w;
                    count++;
                }
            }

            if (sw <= 0) return 0f;
            double mr = sr / sw;
            double mg = sg / sw;
            double mb = sb / sw;
            return (float)((System.Math.Max(mr, System.Math.Max(mg, mb)) - System.Math.Min(mr, System.Math.Min(mg, mb))) / 255.0);
        }

        private static bool NearOpaque(Raster r, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= r.Width || ny >= r.Height) continue;
                    if (r.Data[r.Index(nx, ny) + 3] == 255) return true;
                }
            }

            return false;
        }

        public const float MaxShadowChroma = 0.08f;

        [Test]
        public void TheShadowUnderARealButtonPlate_IsNeutralDark_NotMagenta()
        {
            Raster src = LoadSource(ArtSlicer.UiSheetSource, PlainButtonCell);
            Raster matte = ArtSlicer.Matte(src, Lavender, true).Image;
            int rawCount;
            float raw = ShadowChroma(matte, out rawCount);
            // Önkoşul: sorun girdide gerçekten var (color-to-alpha lavanta zeminden doygun macenta gölge çözer).
            Assert.That(raw, Is.GreaterThan(0.25f), "önkoşul: kesilmemiş gölge renkli olmalı (" + raw.ToString("0.00") + ")");

            Raster cut = ArtSlicer.CutUiItem(matte, new RectInt(8, 8, src.Width - 16, src.Height - 16));
            int count;
            float chroma = ShadowChroma(cut, out count);
            TestContext.Out.WriteLine("btn-plain gölgesi: ham renklilik " + raw.ToString("0.000") + ", son " + chroma.ToString("0.000") + ", " + count + " piksel");
            Assert.That(count, Is.GreaterThan(500), "gölge kaybolmamalı (yalnız rengi değişir)");
            Assert.That(chroma, Is.LessThanOrEqualTo(MaxShadowChroma), "gölge nötr koyu olmalı (renklilik " + chroma.ToString("0.000") + ")");
        }

        [Test]
        public void EverySlicedImageOnDisk_HasANeutralShadow()
        {
            List<string> files = new List<string>();
            foreach (string n in ArtSlicer.UiNames) files.Add("Ui/" + n + ".png");
            files.Add("Ui/logo.png");
            foreach (string n in ArtSlicer.TileNames) files.Add("Tiles/" + n + ".png");
            files.Add("Frame/board-frame.png");
            foreach (string file in files)
            {
                int count;
                float chroma = ShadowChroma(ArtFiles.Load(file), out count);
                Assert.That(chroma, Is.LessThanOrEqualTo(MaxShadowChroma), file + " gölgesi renkli (" + chroma.ToString("0.000") + ", " + count + " piksel)");
            }
        }

        [Test]
        public void UiPlatesOnDisk_HaveNoOpaqueLavenderFringe()
        {
            // İpucu plakasının sağ altındaki açık leke ve alt sayfanın sol kenarındaki lavanta şerit: zemine çok yakın (≤ 30) ve zeminden
            // her kanalda koyu (gölge tonu) OPAK pikseller, plakanın DIŞ sınırında (2 piksel içinde yarı saydam/şeffaf komşu). Halkanın içindeki
            // dolgu-parlama geçişi (dış sınırdan uzak) sayılmaz. Önizleme şeridi (zeminle aynı renk cam) hariç.
            foreach (string name in ArtSlicer.UiNames)
            {
                if (name == "preview-bar") continue;
                Raster r = ArtFiles.Load("Ui/" + name + ".png");
                int fringe = 0;
                for (int y = 0; y < r.Height; y++)
                {
                    for (int x = 0; x < r.Width; x++)
                    {
                        int o = r.Index(x, y);
                        if (r.Data[o + 3] != 255) continue;
                        int dr = r.Data[o] - Lavender.r;
                        int dg = r.Data[o + 1] - Lavender.g;
                        int db = r.Data[o + 2] - Lavender.b;
                        if (dr > 1 || dg > 1 || db > 1) continue;
                        if (dr * dr + dg * dg + db * db > 30 * 30) continue;
                        if (NearTranslucent(r, x, y, 2)) fringe++;
                    }
                }

                Assert.That(fringe, Is.LessThan(20), name + ": dış sınırda " + fringe + " opak lavanta kıymık pikseli");
            }
        }

        private static bool NearTranslucent(Raster r, int x, int y, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= r.Width || ny >= r.Height) return true;
                    if (r.Data[r.Index(nx, ny) + 3] < 128) return true;
                }
            }

            return false;
        }

        [Test]
        public void NormalizeRing_DarkensOnlyColouredRingPixels_InTheSameHue_ToTheContrastFloor()
        {
            Color32 surface = new Color32(0xFD, 0xE8, 0xCD, 255);
            Raster r = new Raster(4, 1);
            r.Set(0, 0, 243, 117, 245, 255); // soluk macenta halka
            r.Set(1, 0, 254, 237, 255, 255); // beyaz parlama (renksiz)
            r.Set(2, 0, 250, 235, 236, 255); // krem dolgu
            r.Set(3, 0, 120, 20, 110, 255);  // zaten koyu halka
            int changed = ArtSlicer.NormalizeRing(r, surface);
            Assert.That(changed, Is.EqualTo(1));
            Color32 ring = ArtFiles.Pixel(r, 0, 0);
            double ratio = (ArtSlicer.Luminance(surface.r, surface.g, surface.b) + 0.05) / (ArtSlicer.Luminance(ring.r, ring.g, ring.b) + 0.05);
            Assert.That(ratio, Is.GreaterThanOrEqualTo(ArtSlicer.RingTargetContrast).And.LessThan(ArtSlicer.RingTargetContrast + 0.15), "halka tam tabana inmeli: " + ring);
            Assert.That(ring.b, Is.GreaterThan(ring.g), "ton korunur (macenta)");
            Assert.That(ring.r, Is.GreaterThan(ring.g));
            Assert.That(ArtFiles.Pixel(r, 1, 0), Is.EqualTo(new Color32(254, 237, 255, 255)), "parlama dokunulmaz");
            Assert.That(ArtFiles.Pixel(r, 2, 0), Is.EqualTo(new Color32(250, 235, 236, 255)), "dolgu dokunulmaz");
            Assert.That(ArtFiles.Pixel(r, 3, 0), Is.EqualTo(new Color32(120, 20, 110, 255)), "zaten koyu halka dokunulmaz");
        }

        [Test]
        public void NeutralizeShadows_KeepsAlpha_AndTheOneTexelEdge_ButRecoloursTheSoftShadow()
        {
            Raster r = new Raster(5, 1);
            r.Set(0, 0, 200, 0, 190, 255); // opak nesne
            r.Set(1, 0, 150, 0, 140, 180); // kenar yumuşatma (opak komşulu)
            r.Set(2, 0, 140, 0, 130, 90);  // gölge
            r.Set(3, 0, 140, 0, 130, 30);  // gölge
            r.Set(4, 0, 0, 0, 0, 0);
            ArtSlicer.NeutralizeShadows(r);
            Assert.That(ArtFiles.Pixel(r, 1, 0), Is.EqualTo(new Color32(150, 0, 140, 180)), "kenar pikseli dokunulmaz");
            Color32 ink = ArtSlicer.ShadowInk;
            Assert.That(ArtFiles.Pixel(r, 2, 0), Is.EqualTo(new Color32(ink.r, ink.g, ink.b, 90)), "gölge nötr, alfa aynı");
            Assert.That(ArtFiles.Pixel(r, 3, 0), Is.EqualTo(new Color32(ink.r, ink.g, ink.b, 30)));
            Assert.That(ArtFiles.Pixel(r, 0, 0), Is.EqualTo(new Color32(200, 0, 190, 255)));
        }
    }
}
