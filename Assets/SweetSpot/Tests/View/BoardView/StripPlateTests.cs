using System;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.BoardView;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.BoardView
{
    /// <summary>
    /// "Sıradaki taşlar" şeridi: her satır, her sütundaki önizleme taşı, arkadaki pill plakanın GÖRÜNEN gövdesinin içinde kalmalı
    /// (yuvarlak kapaklar dahil), her yönde en az <see cref="MinMargin"/> px boşlukla. Ölçüm gerçek yerleşimden gelir: taşların hareket
    /// hedefleri ve plaka öğesinin yazılmış stili; plakanın şekli PNG'nin alfa maskesinden (dilim eşlemesiyle) okunur, geometri sınıfındaki
    /// sabitlere güvenilmez.
    /// </summary>
    public class StripPlateTests
    {
        /// <summary>Taş ile plaka kenarı arası en az boşluk (piksel). Üretim en az 6 px hedefler; 4 px alt sınır, yuvarlama ve maske kenarı payıdır.</summary>
        private const float MinMargin = 4f;

        private static string LevelText(int columns, int rows, int preview)
        {
            StringBuilder sb = new StringBuilder("id: strip\ntier: normal\nmoves: 20\ncontinue: 5\ncolors: 5\npreview: " + preview + "\ngoal: collect red 18\ngrid:\n");
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++) sb.Append(c == 0 ? "." : " .");
                sb.Append('\n');
            }

            return sb.ToString();
        }

        private static GameController Build(int columns, int rows, int preview, Vector2 available)
        {
            GameController c = ViewFixtures.NewController(new GameConfig { LevelText = LevelText(columns, rows, preview) });
            c.Board.SetAvailableSize(available.x, available.y);
            c.RunUntilIdle(15f);
            return c;
        }

        /// <summary>Alfa >= 128 mu: öğe dikdörtgenindeki bir piksel, 9 dilimli çizimde PNG'nin hangi pikseline düşüyorsa onun alfası.</summary>
        private static bool OpaqueAt(Raster art, VisualElement bar, float x, float y)
        {
            float left = bar.style.left.value.value;
            float top = bar.style.top.value.value;
            float width = bar.style.width.value.value;
            float height = bar.style.height.value.value;
            float scale = bar.style.unitySliceScale.value;
            float sliceLeft = bar.style.unitySliceLeft.value;
            float sliceRight = bar.style.unitySliceRight.value;
            float xr = x - left;
            float yr = y - top;
            if (xr < 0f || yr < 0f || xr >= width || yr >= height) return false;
            float u;
            if (xr < sliceLeft * scale) u = xr / scale;
            else if (xr > width - sliceRight * scale) u = art.Width - (width - xr) / scale;
            else u = art.Width * 0.5f;
            float v = yr * art.Height / height;
            int px = Mathf.Clamp((int)u, 0, art.Width - 1);
            int py = Mathf.Clamp((int)v, 0, art.Height - 1);
            return ArtFiles.Pixel(art, px, py).a >= 128;
        }

        private static void AssertEveryStripTileInsideThePlate(GameController c, string label)
        {
            BoardPresenter board = c.Board;
            BoardGeometry g = board.Geometry;
            VisualElement bar = board.Q<VisualElement>(className: "board__strip");
            Assert.That(bar, Is.Not.Null, label + ": plaka öğesi yok");
            Assert.That(bar.style.display.value == DisplayStyle.None, Is.False, label + ": plaka gizli");
            Raster art = ArtFiles.Load("Ui/preview-bar.png");
            float scale = bar.style.unitySliceScale.value;
            Assert.That(scale, Is.GreaterThan(0f), label + ": dilim ölçeği yok");

            int tiles = 0;
            float tilesTop = float.MaxValue;
            float tilesBottom = float.MinValue;
            float tilesLeft = float.MaxValue;
            float tilesRight = float.MinValue;
            foreach (TileView tile in board.Query<TileView>().ToList())
            {
                if (!Mathf.Approximately(tile.Motion.Scale.Target, BoardGeometry.StripTileScale)) continue;
                tiles++;
                // Taşın ekrandaki dikdörtgeni: öğe (kare − aralık) boyunda, hareket çevirisi + merkezden ölçek.
                float size = tile.style.width.value.value;
                float half = size * tile.Motion.Scale.Target * 0.5f;
                float cx = tile.Motion.BasePx.x + tile.Motion.X.Target * tile.Motion.UnitPx + size * 0.5f;
                float cy = tile.Motion.BasePx.y + tile.Motion.Y.Target * tile.Motion.UnitPx + size * 0.5f;
                float l = cx - half;
                float r = cx + half;
                float t = cy - half;
                float b = cy + half;
                tilesLeft = Mathf.Min(tilesLeft, l);
                tilesRight = Mathf.Max(tilesRight, r);
                tilesTop = Mathf.Min(tilesTop, t);
                tilesBottom = Mathf.Max(tilesBottom, b);

                // Kart içinde kal (kart taşmayı keser).
                Assert.That(l - MinMargin, Is.GreaterThanOrEqualTo(-0.01f), label + ": taş kartın solunu geçiyor");
                Assert.That(t - MinMargin, Is.GreaterThanOrEqualTo(-0.01f), label + ": taş kartın üstünü geçiyor");
                Assert.That(r + MinMargin, Is.LessThanOrEqualTo(g.Width + 0.01f), label + ": taş kartın sağını geçiyor");

                // Taşa en çok MinMargin px uzaklıktaki her nokta (dikdörtgen + her köşede MinMargin yarıçaplı yay) plakanın görünen
                // (opak) gövdesinde kalmalı: kenara (kapaklar dahil) 4 px'ten az yaklaşan taş yok.
                Vector2[] corners = { new Vector2(l, t), new Vector2(r, t), new Vector2(r, b), new Vector2(l, b) };
                for (int k = 0; k < 4; k++)
                {
                    for (int deg = 0; deg <= 90; deg += 10)
                    {
                        float angle = (180f + k * 90f + deg) * Mathf.Deg2Rad; // köşe 0 (sol üst) için 180..270 derece
                        Assert.That(OpaqueAt(art, bar, corners[k].x + Mathf.Cos(angle) * MinMargin, corners[k].y + Mathf.Sin(angle) * MinMargin), Is.True,
                            label + ": taşın köşe çevresi plaka dışında (yuvarlak kapağa giriyor), taş (" + l.ToString("0.0") + "," + t.ToString("0.0") + ")");
                    }
                }

                for (float x = l; x <= r + 0.01f; x += 1f)
                {
                    Assert.That(OpaqueAt(art, bar, x, t - MinMargin) && OpaqueAt(art, bar, x, b + MinMargin), Is.True,
                        label + ": taşın üst/alt çevresi plaka dışında, taş (" + l.ToString("0.0") + "," + t.ToString("0.0") + ")");
                }

                for (float y = t; y <= b + 0.01f; y += 1f)
                {
                    Assert.That(OpaqueAt(art, bar, l - MinMargin, y) && OpaqueAt(art, bar, r + MinMargin, y), Is.True,
                        label + ": taşın sol/sağ çevresi plaka dışında, taş (" + l.ToString("0.0") + "," + t.ToString("0.0") + ")");
                }
            }

            int expected = 0;
            for (int col = 0; col < board.Columns; col++) expected += board.StripTypes(col).Count;
            Assert.That(tiles, Is.EqualTo(expected).And.GreaterThan(0), label + ": şerit taşı sayısı");

            // Plakanın görünen gövdesi (PNG ölçüsü x ölçek) ile taşların sınır kutusu arasındaki boşluk: dikeyde eşit ve >= ~6 px.
            float visTop = bar.style.top.value.value + 12f * scale;
            float visBottom = bar.style.top.value.value + 93f * scale;
            float topGap = tilesTop - visTop;
            float bottomGap = visBottom - tilesBottom;
            Assert.That(topGap, Is.GreaterThanOrEqualTo(5.5f), label + ": üst iç boşluk");
            Assert.That(bottomGap, Is.GreaterThanOrEqualTo(5.5f), label + ": alt iç boşluk");
            Assert.That(Mathf.Abs(topGap - bottomGap), Is.LessThanOrEqualTo(1.5f), label + ": üst ve alt iç boşluk eşit değil (" + topGap + " / " + bottomGap + ")");
            float leftSpace = tilesLeft - (bar.style.left.value.value + 12f * scale);
            float rightSpace = bar.style.left.value.value + bar.style.width.value.value - 13f * scale - tilesRight;
            Assert.That(Mathf.Abs(leftSpace - rightSpace), Is.LessThanOrEqualTo(1.5f), label + ": sol ve sağ pay eşit değil (" + leftSpace + " / " + rightSpace + ")");
        }

        // Telefon (dikey ~390 px), 949x730 ve 1920x1080 pencerelerin tahta alanı; farklı sütun/satır/derinlik.
        [TestCase(9, 9, 2, 358f, 520f, TestName = "Phone_9x9_depth2")]
        [TestCase(9, 9, 2, 358f, 700f, TestName = "PhoneTall_9x9_depth2")]
        [TestCase(9, 9, 2, 560f, 420f, TestName = "Wide949x730_9x9_depth2")]
        [TestCase(9, 9, 2, 1000f, 800f, TestName = "Wide1920x1080_9x9_depth2")]
        [TestCase(7, 6, 2, 358f, 520f, TestName = "Phone_7x6_depth2")]
        [TestCase(5, 8, 1, 358f, 600f, TestName = "Phone_5x8_depth1")]
        [TestCase(6, 7, 2, 560f, 420f, TestName = "Wide_6x7_depth2")]
        public void EveryStripTile_StaysInsideThePlate_OnBothRowsAndAllColumns(int columns, int rows, int preview, float w, float h)
        {
            GameController c = Build(columns, rows, preview, new Vector2(w, h));
            Assert.That(c.Board.Columns, Is.EqualTo(columns));
            AssertEveryStripTileInsideThePlate(c, columns + "x" + rows + " derinlik " + preview + " alan " + w + "x" + h);
        }

        [TestCase(9, 9, 2, 358f, 520f)]
        [TestCase(9, 9, 2, 560f, 420f)]
        [TestCase(6, 7, 2, 560f, 420f)]
        public void TheTutorialRing_WrapsTheDrawnPlate_NotTheOldStripBand(int columns, int rows, int preview, float w, float h)
        {
            // Öğretici halkası (Şerit adımı) çizilen plakanın görünen gövdesini sarar: kartın üstünden/yanlarından taşmaz,
            // taşlar halkanın içindedir, sütun aralığı halkası kendi sütunlarında kalır.
            GameController c = Build(columns, rows, preview, new Vector2(w, h));
            BoardPresenter board = c.Board;
            BoardGeometry g = board.Geometry;
            VisualElement bar = board.Q<VisualElement>(className: "board__strip");
            float scale = bar.style.unitySliceScale.value;
            float left = bar.style.left.value.value + 12f * scale;
            float right = bar.style.left.value.value + bar.style.width.value.value - 13f * scale;
            float top = bar.style.top.value.value + 12f * scale;
            float bottom = bar.style.top.value.value + 93f * scale;

            Rect ring = board.StripLocalBounds();
            Assert.That(ring.xMin, Is.EqualTo(left).Within(1.5f), "halka sol");
            Assert.That(ring.xMax, Is.EqualTo(right).Within(1.5f), "halka sağ");
            Assert.That(ring.yMin, Is.EqualTo(top).Within(1.5f), "halka üst");
            Assert.That(ring.yMax, Is.EqualTo(bottom).Within(1.5f), "halka alt");
            Assert.That(ring.yMin, Is.GreaterThanOrEqualTo(0f), "halka kartın üstünden taşıyor (başlığa biner)");
            Assert.That(ring.xMin, Is.GreaterThanOrEqualTo(0f));
            Assert.That(ring.xMax, Is.LessThanOrEqualTo(g.Width + 0.01f));
            Assert.That(ring.yMax, Is.LessThanOrEqualTo(g.OriginY - g.Pad + 0.5f), "halka tahta çerçevesine biniyor");

            for (int col = 0; col < columns; col++)
            {
                for (int slot = 0; slot < preview; slot++)
                {
                    PxRect t = g.StripTileRect(col, slot);
                    Assert.That(t.Left, Is.GreaterThanOrEqualTo(ring.xMin), "taş halkanın solunda, sütun " + col);
                    Assert.That(t.Right, Is.LessThanOrEqualTo(ring.xMax), "taş halkanın sağında, sütun " + col);
                    Assert.That(t.Top, Is.GreaterThanOrEqualTo(ring.yMin), "taş halkanın üstünde");
                    Assert.That(t.Bottom, Is.LessThanOrEqualTo(ring.yMax), "taş halkanın altında");
                }
            }

            Rect cols = board.StripColumnsLocalBounds(1, 2);
            Assert.That(cols.xMin, Is.EqualTo(g.OriginX + g.Cell).Within(0.01f), "sütun halkası sol");
            Assert.That(cols.width, Is.EqualTo(2f * g.Cell).Within(0.01f), "sütun halkası genişliği");
            Assert.That(cols.yMin, Is.EqualTo(ring.yMin).Within(0.01f));
            Assert.That(cols.yMax, Is.EqualTo(ring.yMax).Within(0.01f));
        }

        [Test]
        public void SoftenAboveBody_CapsOnlyTheRowsAboveTheBody()
        {
            // Gövde 5. satırdan başlar (orta sütun opak); 3. satırda zemine yakın renkten kalma opak kıymıklar var.
            Raster r = new Raster(20, 12);
            for (int y = 5; y < 10; y++)
            {
                for (int x = 2; x < 18; x++) r.Set(x, y, 200, 190, 230, 255);
            }

            for (int x = 4; x < 10; x++) r.Set(x, 3, 200, 190, 230, 255); // orta sütun (10) bu satırda şeffaf
            r.Set(9, 2, 200, 190, 230, 25);
            int changed = ArtSlicer.SoftenAboveBody(r);
            Assert.That(changed, Is.EqualTo(6), "yalnız kıymık satırı indirilir");
            for (int x = 4; x < 10; x++) Assert.That(r.Data[r.Index(x, 3) + 3], Is.EqualTo(ArtSlicer.AboveBodyMaxAlpha));
            Assert.That(r.Data[r.Index(9, 2) + 3], Is.EqualTo(25), "zaten yumuşak piksel değişmez");
            for (int x = 2; x < 18; x++) Assert.That(r.Data[r.Index(x, 5) + 3], Is.EqualTo(255), "gövde dokunulmaz");
        }

        [Test]
        public void ThePreviewBarPng_HasNoOpaqueSplinterAboveTheBody()
        {
            // Gövdenin üstündeki satırlarda (y < görünen üst) opak piksel kalırsa, 9 dilimle gerilince üst kenarda beyaz kesik çizgi olur.
            Raster art = ArtFiles.Load("Ui/preview-bar.png");
            int opaque = 0;
            for (int y = 0; y < (int)StripArt.VisibleTop; y++)
            {
                for (int x = 0; x < art.Width; x++)
                {
                    if (ArtFiles.Pixel(art, x, y).a >= 128) opaque++;
                }
            }

            Assert.That(opaque, Is.EqualTo(0), "gövde üstünde " + opaque + " opak kıymık piksel");
        }

        [Test]
        public void TheArtConstants_MatchTheRealPng()
        {
            // Geometri sınıfındaki ölçülmüş sabitler PNG ile aynı mı: yeni görsel gelince sabitler eskirse bu kırılır.
            Raster art = ArtFiles.Load("Ui/preview-bar.png");
            Assert.That(art.Width, Is.EqualTo((int)StripArt.Width));
            Assert.That(art.Height, Is.EqualTo((int)StripArt.Height));
            int cx = art.Width / 2;
            int top = 0;
            while (ArtFiles.Pixel(art, cx, top).a < 128) top++;
            int bottom = art.Height - 1;
            while (ArtFiles.Pixel(art, cx, bottom).a < 128) bottom--;
            int cy = (top + bottom) / 2;
            int left = 0;
            while (ArtFiles.Pixel(art, left, cy).a < 128) left++;
            int right = art.Width - 1;
            while (ArtFiles.Pixel(art, right, cy).a < 128) right--;
            Assert.That(top, Is.EqualTo((int)StripArt.VisibleTop), "görünen üst");
            Assert.That(bottom + 1, Is.EqualTo((int)StripArt.VisibleBottom), "görünen alt");
            Assert.That(left, Is.EqualTo((int)StripArt.VisibleLeft), "görünen sol");
            Assert.That(right + 1, Is.EqualTo((int)StripArt.VisibleRight), "görünen sağ");
        }

        [Test]
        public void ThePlate_IsSizedFromTheTiles_NotFromTheCardWidth()
        {
            // Taşlar büyürse/küçülürse plaka onlarla gelir: şerit taş kutusunun etrafındaki görünen iç boşluk her karede aynı kalır.
            foreach (float available in new[] { 300f, 358f, 450f, 560f })
            {
                BoardGeometry g = BoardGeometry.Fit(9, 9, 2, available, 700f);
                StripPlate plate = g.StripPlateFor();
                PxRect near = g.StripTileRect(0, 0);
                PxRect far = g.StripTileRect(0, 1);
                float visTop = plate.Top + StripArt.VisibleTop * plate.Scale;
                float visBottom = plate.Top + StripArt.VisibleBottom * plate.Scale;
                Assert.That(far.Top - visTop, Is.EqualTo(g.StripInset).Within(1f), "üst boşluk, alan " + available);
                Assert.That(visBottom - near.Bottom, Is.EqualTo(g.StripInset).Within(1f), "alt boşluk, alan " + available);
                Assert.That(g.StripInset, Is.GreaterThanOrEqualTo(5.5f).Or.EqualTo(0.22f * g.Cell).Within(0.01f));
            }
        }
    }
}
