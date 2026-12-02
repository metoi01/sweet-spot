using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Art
{
    /// <summary>
    /// Kesicinin ürettiği sanatın sağlamlığı: zemin kaldırma çekirdeği (sentetik görüntüyle) ve diskteki PNG'ler (aynı boyut, şeffaf köşe,
    /// opak merkez, ölçülen çerçeve boşluğu ve plaka dilimleri gerçek görüntüden yeniden ölçülünce JSON ile aynı).
    /// </summary>
    public class ArtTests
    {
        private static readonly Color32 Lavender = new Color32(233, 225, 245, 255);

        /// <summary>Kesilmiş logonun (sıkı kırpma sonrası) genişlik/yükseklik oranı. Kaynak 1600x640 (2,5); kırpma sonrası ölçülen oran burada sabitlenir.</summary>
        public const float LogoAspect = 1158f / 388f;

        // ---- zemin kaldırma çekirdeği ----

        private static Raster SyntheticDisc(out Vector2 center, out float radius)
        {
            Raster r = new Raster(96, 96);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 96; x++) r.Set(x, y, Lavender.r, Lavender.g, Lavender.b, 255);
            }

            center = new Vector2(48f, 40f);
            radius = 24f;
            Color32 red = new Color32(200, 10, 20, 255);
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float coverage = Mathf.Clamp01(radius - d + 0.5f);
                    if (coverage <= 0f) continue;
                    r.Set(x, y, (byte)Mathf.RoundToInt(red.r * coverage + Lavender.r * (1f - coverage)),
                        (byte)Mathf.RoundToInt(red.g * coverage + Lavender.g * (1f - coverage)),
                        (byte)Mathf.RoundToInt(red.b * coverage + Lavender.b * (1f - coverage)), 255);
                }
            }

            return r;
        }

        [Test]
        public void Matte_RemovesTheBackground_KeepsTheCenterOpaque()
        {
            Vector2 center;
            float radius;
            Raster src = SyntheticDisc(out center, out radius);
            Raster result = ArtSlicer.Matte(src, Lavender).Image;
            foreach (Vector2Int corner in new[] { new Vector2Int(0, 0), new Vector2Int(95, 0), new Vector2Int(0, 95), new Vector2Int(95, 95) })
            {
                Assert.That(ArtFiles.Pixel(result, corner.x, corner.y).a, Is.EqualTo(0), "köşe şeffaf olmalı: " + corner);
            }

            Color32 mid = ArtFiles.Pixel(result, 48, 40);
            Assert.That(mid.a, Is.EqualTo(255), "merkez opak olmalı");
            Assert.That(mid.r, Is.EqualTo(200).Within(2));
        }

        [Test]
        public void Matte_EdgePixels_AreSoft_AndCarryTheObjectColorNotTheBackground()
        {
            // Kenar halesi: kenardaki yarı saydam piksel nesnenin rengini taşır (zeminle karışık lavantaya çalmaz).
            Vector2 center;
            float radius;
            Raster result = ArtSlicer.Matte(SyntheticDisc(out center, out radius), Lavender).Image;
            int edgeCount = 0;
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    Color32 p = ArtFiles.Pixel(result, x, y);
                    if (p.a < 40 || p.a > 215) continue;
                    edgeCount++;
                    float toRed = Mathf.Abs(p.r - 200) + Mathf.Abs(p.g - 10) + Mathf.Abs(p.b - 20);
                    Assert.That(toRed, Is.LessThan(60f), "kenar pikseli (" + x + "," + y + ") rengi " + p + " nesne rengine yakın olmalı (lavanta hale yok)");
                }
            }

            Assert.That(edgeCount, Is.GreaterThan(20), "yumuşak kenar geçişi olmalı (sert maske değil)");
        }

        [Test]
        public void Matte_SoftShadowBelowTheObject_StaysAsADarkTranslucentShadow()
        {
            Vector2 center;
            float radius;
            Raster src = SyntheticDisc(out center, out radius);
            // Nesnenin altına gölge doğrultusunda (zeminden koyulaşan) yumuşak bir bant çiz.
            Vector3 u = new Vector3(-0.424f, -0.72f, -0.55f).normalized;
            for (int y = 70; y < 80; y++)
            {
                float strength = 40f - 4f * (y - 70);
                for (int x = 30; x < 66; x++)
                {
                    src.Set(x, y, (byte)Mathf.RoundToInt(Lavender.r + u.x * strength), (byte)Mathf.RoundToInt(Lavender.g + u.y * strength),
                        (byte)Mathf.RoundToInt(Lavender.b + u.z * strength), 255);
                }
            }

            Raster result = ArtSlicer.Matte(src, Lavender).Image;
            Color32 shadow = ArtFiles.Pixel(result, 48, 72);
            Assert.That(shadow.a, Is.InRange(20, 200), "gölge yarı saydam kalmalı");
            Assert.That(shadow.r, Is.LessThan(Lavender.r - 40), "gölge koyu olmalı (soluk lavanta değil)");
            Assert.That(shadow.g, Is.LessThan(Lavender.g - 40));
        }

        // ---- diskteki PNG'ler ----

        [Test]
        public void SlicedTiles_AreTenFiles_SameSize_TransparentCorners_OpaqueCenter_Centered()
        {
            int size = -1;
            foreach (string name in ArtSlicer.TileNames)
            {
                string file = "Tiles/" + name + ".png";
                Assert.That(ArtFiles.Exists(file), Is.True, "eksik sprite: " + file);
                Raster r = ArtFiles.Load(file);
                if (size < 0) size = r.Width;
                Assert.That(r.Width, Is.EqualTo(size), name + " genişliği");
                Assert.That(r.Height, Is.EqualTo(size), name + " kare tuvalde olmalı");
                foreach (Vector2Int corner in new[] { new Vector2Int(0, 0), new Vector2Int(size - 1, 0), new Vector2Int(0, size - 1), new Vector2Int(size - 1, size - 1) })
                {
                    Assert.That(ArtFiles.Pixel(r, corner.x, corner.y).a, Is.EqualTo(0), name + " köşesi şeffaf olmalı: " + corner);
                }

                Assert.That(ArtFiles.Pixel(r, size / 2, size / 2).a, Is.EqualTo(255), name + " merkezi opak olmalı");

                RectInt box = ArtFiles.OpaqueBox(r);
                Assert.That(box.width, Is.GreaterThan(size / 3), name + " çok küçük (kırpılmış parça?)");
                Assert.That(box.xMin, Is.GreaterThan(0), name + " sol kenara değiyor (kırpılmış)");
                Assert.That(box.yMin, Is.GreaterThan(0), name + " üst kenara değiyor (kırpılmış)");
                Assert.That(box.xMax, Is.LessThan(size), name + " sağ kenara değiyor (kırpılmış)");
                Assert.That(Mathf.Abs(box.center.x - size / 2f), Is.LessThan(size * 0.06f), name + " yatayda ortalı değil");
                Assert.That(Mathf.Abs(box.center.y - size / 2f), Is.LessThan(size * 0.1f), name + " dikeyde ortalı değil");
            }
        }

        [Test]
        public void BoardFrame_HasATransparentInterior_AndTheMeasuredInsetMatchesThePixels()
        {
            Assert.That(ArtFiles.Exists("Frame/board-frame.png"), Is.True);
            Raster r = ArtFiles.Load("Frame/board-frame.png");
            FrameInsetData inset = JsonUtility.FromJson<FrameInsetData>(ArtFiles.ReadText("Frame/frame-inset.json"));
            Assert.That(inset.width, Is.EqualTo(r.Width));
            Assert.That(inset.height, Is.EqualTo(r.Height));

            // Sınırlar görüntü içinde ve mantıklı.
            Assert.That(inset.left, Is.GreaterThan(0));
            Assert.That(inset.top, Is.GreaterThan(0));
            Assert.That(inset.right, Is.GreaterThan(0));
            Assert.That(inset.bottom, Is.GreaterThan(0));
            Assert.That(inset.left + inset.right, Is.LessThan(r.Width));
            Assert.That(inset.top + inset.bottom, Is.LessThan(r.Height));

            // Köşe şeffaf (dış zemin kalktı), kenar bandı opak (çerçeve), merkez şeffaf (ızgara oradan görünür).
            Assert.That(ArtFiles.Pixel(r, 0, 0).a, Is.EqualTo(0));
            Assert.That(ArtFiles.Pixel(r, r.Width / 2, r.Height / 2).a, Is.EqualTo(0), "iç boşluk şeffaf olmalı");
            Assert.That(ArtFiles.Pixel(r, inset.left / 2, r.Height / 2).a, Is.EqualTo(255), "çerçeve bandı opak olmalı");

            // Ortadan doldurma (alfa < 128): sınır kutusu JSON'daki boşlukla birebir aynı olmalı.
            RectInt measured = TransparentInteriorBox(r);
            Assert.That(measured.xMin, Is.EqualTo(inset.left), "sol boşluk");
            Assert.That(measured.yMin, Is.EqualTo(inset.top), "üst boşluk");
            Assert.That(r.Width - measured.xMax, Is.EqualTo(inset.right), "sağ boşluk");
            Assert.That(r.Height - measured.yMax, Is.EqualTo(inset.bottom), "alt boşluk");
        }

        private static RectInt TransparentInteriorBox(Raster r)
        {
            bool[] seen = new bool[r.Width * r.Height];
            Stack<int> stack = new Stack<int>();
            int start = (r.Height / 2) * r.Width + r.Width / 2;
            seen[start] = true;
            stack.Push(start);
            int minX = r.Width;
            int minY = r.Height;
            int maxX = -1;
            int maxY = -1;
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                int x = i % r.Width;
                int y = i / r.Width;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                    int ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    if (nx < 0 || ny < 0 || nx >= r.Width || ny >= r.Height) continue;
                    int j = ny * r.Width + nx;
                    if (seen[j] || r.Data[j * 4 + 3] >= 128) continue;
                    seen[j] = true;
                    stack.Push(j);
                }
            }

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        [Test]
        public void Background_Exists_AtThePhoneRatio()
        {
            Assert.That(ArtFiles.Exists("Background/candy-sky.png"), Is.True);
            Raster r = ArtFiles.Load("Background/candy-sky.png");
            Assert.That(r.Width, Is.EqualTo(1170));
            Assert.That(r.Height, Is.EqualTo(2532));
        }

        [Test]
        public void UiKit_NineItems_AreTransparentAtTheCorners_AndOpaqueInTheMiddle()
        {
            foreach (string name in ArtSlicer.UiNames)
            {
                string file = "Ui/" + name + ".png";
                Assert.That(ArtFiles.Exists(file), Is.True, "eksik: " + file);
                Raster r = ArtFiles.Load(file);
                foreach (Vector2Int corner in new[] { new Vector2Int(0, 0), new Vector2Int(r.Width - 1, 0), new Vector2Int(0, r.Height - 1), new Vector2Int(r.Width - 1, r.Height - 1) })
                {
                    Assert.That(ArtFiles.Pixel(r, corner.x, corner.y).a, Is.EqualTo(0), name + " köşesi şeffaf olmalı: " + corner);
                }

                Assert.That(ArtFiles.Pixel(r, r.Width / 2, r.Height / 2).a, Is.GreaterThanOrEqualTo(200), name + " merkezi opak olmalı");
            }

            Raster logo = ArtFiles.Load("Ui/logo.png");
            Assert.That(ArtFiles.Pixel(logo, 0, 0).a, Is.EqualTo(0));
            Assert.That(ArtFiles.Pixel(logo, logo.Width - 1, logo.Height - 1).a, Is.EqualTo(0));
            Assert.That(ArtFiles.Pixel(logo, logo.Width / 2, logo.Height / 2).a, Is.EqualTo(255));
        }

        [Test]
        public void UiMetrics_MatchTheImages_AndTheSlicesAreInsideTheBounds_AndRemeasureTheSame()
        {
            UiMetricsData metrics = JsonUtility.FromJson<UiMetricsData>(ArtFiles.ReadText("Ui/ui-metrics.json"));
            List<string> names = new List<string>(ArtSlicer.UiNames) { "logo" };
            Assert.That(metrics.items.Length, Is.EqualTo(names.Count));
            foreach (string name in names)
            {
                UiItemData item = metrics.Find(name);
                Assert.That(item, Is.Not.Null, "ölçü yok: " + name);
                Raster r = ArtFiles.Load("Ui/" + name + ".png");
                Assert.That(item.width, Is.EqualTo(r.Width), name + " genişliği");
                Assert.That(item.height, Is.EqualTo(r.Height), name + " yüksekliği");
                if (name == "coin" || name == "logo") continue;
                Assert.That(item.left, Is.GreaterThan(0), name);
                Assert.That(item.right, Is.GreaterThan(0), name);
                Assert.That(item.top, Is.GreaterThan(0), name);
                Assert.That(item.bottom, Is.GreaterThan(0), name);
                Assert.That(item.left + item.right, Is.LessThan(item.width), name + " yan dilimler görüntüyü aşıyor");
                Assert.That(item.top + item.bottom, Is.LessThan(item.height), name + " üst/alt dilimler görüntüyü aşıyor");

                // Dilimler gerçek görüntüden yeniden ölçülünce JSON'la aynı olmalı: bir kayık değer yakalanır.
                UiItemData fresh = ArtSlicer.MeasureItem(name, r);
                Assert.That(item.left, Is.EqualTo(fresh.left), name + " sol dilim");
                Assert.That(item.top, Is.EqualTo(fresh.top), name + " üst dilim");
                Assert.That(item.right, Is.EqualTo(fresh.right), name + " sağ dilim");
                Assert.That(item.bottom, Is.EqualTo(fresh.bottom), name + " alt dilim");
            }
        }

        [Test]
        public void Logo_KeepsItsAspectRatio_InTheCutFile()
        {
            Raster logo = ArtFiles.Load("Ui/logo.png");
            Assert.That(logo.Width / (float)logo.Height, Is.EqualTo(LogoAspect).Within(0.005f), "kesilmiş logonun oranı değişti (yeniden kesildiyse sabiti bilerek güncelle)");
            UiMetricsData metrics = JsonUtility.FromJson<UiMetricsData>(ArtFiles.ReadText("Ui/ui-metrics.json"));
            UiItemData item = metrics.Find("logo");
            Assert.That(item.width / (float)item.height, Is.EqualTo(LogoAspect).Within(0.005f));
        }
    }
}
