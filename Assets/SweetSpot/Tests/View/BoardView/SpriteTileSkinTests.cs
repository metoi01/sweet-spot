using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.View.BoardView;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.BoardView
{
    /// <summary>
    /// Gerçek taş sanatı: çekirdeğin her taş kimliği için bir sprite var, beş renk birbirinden ayrı, hasarlı kutu çatlak sprite'ı kullanır,
    /// tanınmayan kimlik güvenli yedeğe düşer, oyunun varsayılan skin'i sprite skin'idir ve taşlar gerçekten sprite çizer.
    /// </summary>
    public class SpriteTileSkinTests
    {
        private static TileAppearance Of(PieceRegistry pieces, string id, int hp = -1)
        {
            int type;
            Assert.That(pieces.TryGetById(id, out type), Is.True, id);
            Piece piece = pieces.Create(type);
            if (hp >= 0) piece = piece.WithHp(hp);
            return TileAppearance.From(pieces.Get(type), piece);
        }

        [Test]
        public void EveryDefaultPiece_HasASprite_ThatLoads()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            string[] ids =
            {
                DefaultPieces.RedId, DefaultPieces.GreenId, DefaultPieces.BlueId, DefaultPieces.YellowId, DefaultPieces.PurpleId,
                DefaultPieces.BoxId, DefaultPieces.RocketHorizontalId, DefaultPieces.RocketVerticalId
            };
            Assert.That(pieces.Count, Is.EqualTo(ids.Length), "yeni bir taş eklendiyse buraya ve skin'e de eklenmeli");
            foreach (string id in ids)
            {
                string key = SpriteTileSkin.SpriteKey(Of(pieces, id));
                Assert.That(key, Is.Not.Null, id + " için sprite eşlemesi yok");
                Assert.That(GameArt.Tile(key), Is.Not.Null, id + " -> " + key + " yüklenemedi (Resources/Art/Tiles)");
            }

            Assert.That(SpriteTileSkin.SpriteKey(new TileAppearance(TileKind.Other, -1, 1, 1, SpriteTileSkin.HoleId)), Is.EqualTo(SpriteTileSkin.Hole));
            Assert.That(GameArt.Tile(SpriteTileSkin.Hole), Is.Not.Null, "delik sprite'ı yüklenemedi");
        }

        [Test]
        public void TheFiveColors_HaveFiveDifferentSprites_WithDifferentSilhouettes()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            string[] ids = { DefaultPieces.RedId, DefaultPieces.GreenId, DefaultPieces.BlueId, DefaultPieces.YellowId, DefaultPieces.PurpleId };
            string[] expected = { SpriteTileSkin.Cherry, SpriteTileSkin.Mint, SpriteTileSkin.Crystal, SpriteTileSkin.Lemon, SpriteTileSkin.Jelly };
            List<string> keys = new List<string>();
            List<Texture2D> textures = new List<Texture2D>();
            List<float> coverage = new List<float>();
            List<float> aspect = new List<float>();
            for (int i = 0; i < ids.Length; i++)
            {
                string key = SpriteTileSkin.SpriteKey(Of(pieces, ids[i]));
                Assert.That(key, Is.EqualTo(expected[i]), ids[i] + " yanlış sprite'a eşlendi");
                keys.Add(key);
                textures.Add(GameArt.Tile(key));
                Raster raster = ArtFiles.Load("Tiles/" + key + ".png");
                coverage.Add(ArtFiles.Coverage(raster));
                RectInt box = ArtFiles.OpaqueBox(raster);
                aspect.Add(box.width / (float)box.height);
            }

            Assert.That(new HashSet<string>(keys).Count, Is.EqualTo(5), "beş renk beş farklı sprite olmalı");
            Assert.That(new HashSet<Texture2D>(textures).Count, Is.EqualTo(5), "beş renk beş farklı doku olmalı");
            for (int a = 0; a < 5; a++)
            {
                for (int b = a + 1; b < 5; b++)
                {
                    // Siluet imzası: kapladığı alan ve sınır kutusunun en-boy oranı; ikisi de benzerse şekil ayırt edilemez (renk körlüğü).
                    bool differentArea = Mathf.Abs(coverage[a] - coverage[b]) > 0.004f;
                    bool differentShape = Mathf.Abs(aspect[a] - aspect[b]) > 0.04f;
                    Assert.That(differentArea || differentShape, Is.True,
                        keys[a] + " ve " + keys[b] + " silüetleri ayırt edilemez (alan farkı " + Mathf.Abs(coverage[a] - coverage[b]).ToString("0.0000")
                        + ", oran farkı " + Mathf.Abs(aspect[a] - aspect[b]).ToString("0.000") + ")");
                }
            }
        }

        /// <summary>
        /// Renk körlüğü iddiasının sınanabilir kanıtı: beş renk taşının İKİLİ siluetleri (alfa &gt; 128) birbirinden ayrışır. Sprite'lar aynı kare
        /// tuvalde, silüet merkezine hizalı kesilir (ArtSlicer), bu yüzden maskeler doğrudan üst üste konur: kesişim/birleşim (IoU) her çift için
        /// ≤ <see cref="MaxSilhouetteIoU"/>. Ek imza: dairesellik 4πA/P² (P: 4-komşulu sınır kenarı sayısı) raporlanır. Alan ve en-boy farkı
        /// kabadır (nane ile jöle alanı 0,0004 farklı); IoU şeklin kendisini karşılaştırır: altıgen ile yuvarlak kare aynı alanda bile ayrışır.
        /// </summary>
        public const float MaxSilhouetteIoU = 0.92f;

        [Test]
        public void TheFiveColorSilhouettes_DoNotOverlap_MoreThanTheIoULimit_ForAllTenPairs()
        {
            string[] keys = { SpriteTileSkin.Cherry, SpriteTileSkin.Mint, SpriteTileSkin.Crystal, SpriteTileSkin.Lemon, SpriteTileSkin.Jelly };
            bool[][] masks = new bool[5][];
            int size = -1;
            for (int i = 0; i < 5; i++)
            {
                Raster r = ArtFiles.Load("Tiles/" + keys[i] + ".png");
                if (size < 0) size = r.Width;
                Assert.That(r.Width, Is.EqualTo(size));
                masks[i] = new bool[r.Width * r.Height];
                for (int p = 0; p < masks[i].Length; p++) masks[i][p] = r.Data[p * 4 + 3] > 128;
                TestContext.Out.WriteLine(keys[i] + " dairesellik " + Circularity(masks[i], r.Width, r.Height).ToString("0.000"));
            }

            int pairs = 0;
            for (int a = 0; a < 5; a++)
            {
                for (int b = a + 1; b < 5; b++)
                {
                    int inter = 0;
                    int union = 0;
                    for (int p = 0; p < masks[a].Length; p++)
                    {
                        if (masks[a][p] && masks[b][p]) inter++;
                        if (masks[a][p] || masks[b][p]) union++;
                    }

                    float iou = union == 0 ? 1f : inter / (float)union;
                    TestContext.Out.WriteLine(keys[a] + "↔" + keys[b] + " IoU " + iou.ToString("0.000"));
                    Assert.That(iou, Is.LessThanOrEqualTo(MaxSilhouetteIoU), keys[a] + " ve " + keys[b] + " siluetleri neredeyse aynı (IoU " + iou.ToString("0.000") + ")");
                    pairs++;
                }
            }

            Assert.That(pairs, Is.EqualTo(10));
        }

        private static float Circularity(bool[] mask, int w, int h)
        {
            int area = 0;
            int perimeter = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!mask[y * w + x]) continue;
                    area++;
                    if (x == 0 || !mask[y * w + x - 1]) perimeter++;
                    if (x == w - 1 || !mask[y * w + x + 1]) perimeter++;
                    if (y == 0 || !mask[(y - 1) * w + x]) perimeter++;
                    if (y == h - 1 || !mask[(y + 1) * w + x]) perimeter++;
                }
            }

            return perimeter == 0 ? 0f : 4f * Mathf.PI * area / (perimeter * (float)perimeter);
        }

        [Test]
        public void ColorTilesBuiltFromPlainAppearances_WithoutAnId_StillMapByColorId()
        {
            // Kimliksiz (eski) görünümler renk sırasıyla eşlenir: 0 kırmızı, 1 yeşil, 2 mavi, 3 sarı, 4 mor.
            string[] expected = { SpriteTileSkin.Cherry, SpriteTileSkin.Mint, SpriteTileSkin.Crystal, SpriteTileSkin.Lemon, SpriteTileSkin.Jelly };
            for (int c = 0; c < 5; c++)
            {
                Assert.That(SpriteTileSkin.SpriteKey(new TileAppearance(TileKind.Color, c, 1, 1)), Is.EqualTo(expected[c]), "renk " + c);
            }
        }

        [Test]
        public void TheBox_UsesTheIntactSprite_UntilDamaged_ThenTheCrackedOne()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            // Tek canlı kutu: sağlam. Test engeli (2 can): 1 can kalınca çatlak.
            Assert.That(SpriteTileSkin.SpriteKey(Of(pieces, DefaultPieces.BoxId)), Is.EqualTo(SpriteTileSkin.Gift));
            Assert.That(SpriteTileSkin.SpriteKey(new TileAppearance(TileKind.Blocker, -1, 2, 2, DefaultPieces.BoxId)), Is.EqualTo(SpriteTileSkin.Gift), "2/2 can sağlam");
            Assert.That(SpriteTileSkin.SpriteKey(new TileAppearance(TileKind.Blocker, -1, 1, 2, DefaultPieces.BoxId)), Is.EqualTo(SpriteTileSkin.GiftCracked), "1/2 can çatlak");
            Assert.That(SpriteTileSkin.SpriteKey(new TileAppearance(TileKind.Blocker, -1, 0, 1, DefaultPieces.BoxId)), Is.EqualTo(SpriteTileSkin.GiftCracked), "canı tükenen çatlak");
            Assert.That(GameArt.Tile(SpriteTileSkin.Gift), Is.Not.SameAs(GameArt.Tile(SpriteTileSkin.GiftCracked)));
        }

        [Test]
        public void TheRockets_UseTheirOwnSprites()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            Assert.That(SpriteTileSkin.SpriteKey(Of(pieces, DefaultPieces.RocketHorizontalId)), Is.EqualTo(SpriteTileSkin.RocketH));
            Assert.That(SpriteTileSkin.SpriteKey(Of(pieces, DefaultPieces.RocketVerticalId)), Is.EqualTo(SpriteTileSkin.RocketV));
        }

        [Test]
        public void AnUnknownPiece_FallsBackToThePlaceholder_WithoutThrowing()
        {
            SpriteTileSkin skin = new SpriteTileSkin();
            TileAppearance unknown = new TileAppearance(TileKind.Other, -1, 1, 1, "bilinmeyen-tas");
            Assert.That(SpriteTileSkin.SpriteKey(unknown), Is.Null);
            VisualElement visual = null;
            Assert.DoesNotThrow(() => visual = skin.Build(unknown));
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.resolvedStyle.backgroundImage.texture, Is.Null, "yedek sprite değil, yer tutucu çizer");
            Assert.DoesNotThrow(() => skin.Refresh(visual, unknown));
        }

        [Test]
        public void TheGameDefaultSkin_IsTheSpriteSkin_AndTheTilesDrawSprites()
        {
            GameController c = ViewFixtures.NewController();
            Assert.That(c.Skin, Is.InstanceOf<SpriteTileSkin>(), "oyunun varsayılan skin'i sprite skin'i olmalı");
            c.RunUntilIdle(15f);
            int sprites = 0;
            for (int r = 0; r < c.Board.Rows; r++)
            {
                for (int col = 0; col < c.Board.Columns; col++)
                {
                    TileView tile = c.Board.TileAt(new GridPos(r, col));
                    if (tile == null) continue;
                    VisualElement visual = tile[0];
                    StyleBackground bg = visual.style.backgroundImage;
                    Assert.That(bg.value.texture, Is.Not.Null, "(" + r + "," + col + ") taşı sprite çizmiyor");
                    Assert.That(bg.value.texture.name, Is.EqualTo(SpriteTileSkin.SpriteKey(tile.Appearance)), "(" + r + "," + col + ") yanlış sprite");
                    sprites++;
                }
            }

            Assert.That(sprites, Is.GreaterThan(60));
        }

        [Test]
        public void ADamagedBoxOnTheBoard_ShowsTheCrackedSprite_AfterSetPiece()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(15f);
            TileView box = null;
            for (int r = 0; r < c.Board.Rows && box == null; r++)
            {
                for (int col = 0; col < c.Board.Columns; col++)
                {
                    TileView t = c.Board.TileAt(new GridPos(r, col));
                    if (t != null && t.Appearance.Kind == TileKind.Blocker)
                    {
                        box = t;
                        break;
                    }
                }
            }

            Assert.That(box, Is.Not.Null);
            Assert.That(box[0].style.backgroundImage.value.texture.name, Is.EqualTo(SpriteTileSkin.Gift));
            TileAppearance hurt = new TileAppearance(TileKind.Blocker, -1, 1, 2, DefaultPieces.BoxId);
            box.SetPiece(box.Piece, hurt);
            Assert.That(box[0].style.backgroundImage.value.texture.name, Is.EqualTo(SpriteTileSkin.GiftCracked), "hasar görünce çatlak sprite gelmeli");
        }

        [Test]
        public void AHoleCell_DrawsTheHoleSprite_AndHoldsNoTile()
        {
            string level = "id: holes\nmoves: 5\ncolors: 5\npreview: 0\ngoal: collect red 3\ngrid:\n" +
                "# . . . . . . . #\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                ". . . . . . . . .\n" +
                "# . . . . . . . #\n";
            GameController c = ViewFixtures.NewController(new GameConfig { LevelText = level });
            c.RunUntilIdle(15f);
            Assert.That(c.Board.IsHole(new GridPos(0, 0)), Is.True);
            Assert.That(c.Board.TileAt(new GridPos(0, 0)), Is.Null);
            List<VisualElement> holes = c.Board.Query<VisualElement>(className: "board__hole").ToList();
            Assert.That(holes.Count, Is.EqualTo(4), "dört köşe deliği de sanat çizer");
            foreach (VisualElement hole in holes)
            {
                Assert.That(hole[0].style.backgroundImage.value.texture.name, Is.EqualTo(SpriteTileSkin.Hole));
            }
        }

        [Test]
        public void TheSprites_FillTheCell_AtAboutEightyEightPercent()
        {
            // Sprite tuvali hücreden taşar (BleedPercent); nesne (sınır kutusu) hücrenin ~%88'ini doldurmalı: ne küçük ne taşan.
            float element = 0.9f; // taş öğesi = kare - aralık = 0,9 kare
            float canvas = element * (1f + 2f * SpriteTileSkin.BleedPercent / 100f);
            foreach (string name in ArtSlicer.TileNames)
            {
                Raster r = ArtFiles.Load("Tiles/" + name + ".png");
                RectInt box = ArtFiles.OpaqueBox(r);
                float fill = Mathf.Max(box.width, box.height) / (float)r.Width * canvas;
                Assert.That(fill, Is.InRange(0.62f, 0.98f), name + " hücreyi " + fill.ToString("0.00") + " oranında dolduruyor");
            }
        }
    }
}
