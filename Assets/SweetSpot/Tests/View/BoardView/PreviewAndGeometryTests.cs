using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.Tests.BoardView
{
    public class PreviewAndGeometryTests
    {
        [Test]
        public void Timeline_ShowsTheWindowOfTheFullSequence()
        {
            // Sütun 0: tüketilenler [3, 1, 4]; hamle sonu önizleme [1, 5] değil, gerçek sıra: [tüketilenler ++ son önizleme].
            List<BoardEvent> events = new List<BoardEvent>
            {
                new SpawnEvent(0, 0, 10, 8, new Piece(3, 1)),
                new SpawnEvent(0, 0, 11, 7, new Piece(1, 1)),
                new SpawnEvent(1, 0, 12, 8, new Piece(4, 1))
            };
            PreviewTimeline t = PreviewTimeline.Build(2, 2, events, c => c == 0 ? new[] { 0, 2 } : new[] { 2, 2 });
            Assert.That(t.TotalConsumed(0), Is.EqualTo(3));
            Assert.That(t.TotalConsumed(1), Is.EqualTo(0));
            Assert.That(t.PreviewAfter(0, 0), Is.EqualTo(new[] { 3, 1 }));
            Assert.That(t.PreviewAfter(0, 1), Is.EqualTo(new[] { 1, 4 }));
            Assert.That(t.PreviewAfter(0, 2), Is.EqualTo(new[] { 4, 0 }));
            Assert.That(t.PreviewAfter(0, 3), Is.EqualTo(new[] { 0, 2 }));
            Assert.That(t.PreviewAfter(1, 0), Is.EqualTo(new[] { 2, 2 }));
        }

        [Test]
        public void Timeline_AtTheEndOfARealMove_EqualsTheSessionsPreview()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            LevelDefinition level = LevelTextParser.Parse(DemoLevel.Text, pieces);
            GameSession session = new GameSession(level, 11, pieces, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), new LossStreakSignals());
            for (int m = 0; m < 8 && session.State == SessionState.Playing; m++)
            {
                List<IReadOnlyList<int>> before = new List<IReadOnlyList<int>>();
                for (int c = 0; c < session.Width; c++) before.Add(session.GetPreview(c));
                SwapMove move = session.GetValidMoves()[0];
                MoveResult result = session.TrySwap(move.A, move.B);
                PreviewTimeline t = PreviewTimeline.Build(session.Width, session.PreviewDepth, result.Events, session.GetPreview);
                for (int c = 0; c < session.Width; c++)
                {
                    Assert.That(t.PreviewAfter(c, 0), Is.EqualTo(new List<int>(before[c])), "başlangıç önizlemesi, sütun " + c);
                    Assert.That(t.PreviewAfter(c, t.TotalConsumed(c)), Is.EqualTo(new List<int>(session.GetPreview(c))), "bitiş önizlemesi, sütun " + c);
                }
            }
        }

        [Test]
        public void Geometry_FitsTheAvailableArea_AndMapsPointsToCells()
        {
            BoardGeometry g = BoardGeometry.Fit(9, 9, 2, 358f, 640f);
            Assert.That(g.Width, Is.LessThanOrEqualTo(358f + 0.01f));
            Assert.That(g.Height, Is.LessThanOrEqualTo(640f + 0.01f));
            Assert.That(g.Cell, Is.EqualTo(System.Math.Floor(g.Cell)));
            int row;
            int col;
            Assert.That(g.TryCellAt(g.OriginX + g.Cell * 3.5f, g.OriginY + g.Cell * 4.5f, out row, out col), Is.True);
            Assert.That(row, Is.EqualTo(4));
            Assert.That(col, Is.EqualTo(3));
            Assert.That(g.TryCellAt(g.OriginX - 1f, g.OriginY + 5f, out row, out col), Is.False);
            Assert.That(g.TryCellAt(g.OriginX + 5f, g.OriginY - 5f, out row, out col), Is.False, "şerit alanı ızgara değildir");
        }

        [Test]
        public void Geometry_IsWidthLimitedOnPhones_HeightLimitedOnWideScreens()
        {
            BoardGeometry phone = BoardGeometry.Fit(9, 9, 2, 358f, 700f);
            Assert.That(phone.Width, Is.GreaterThan(340f), "telefonda genişliği doldurur");
            BoardGeometry wide = BoardGeometry.Fit(9, 9, 2, 560f, 420f);
            Assert.That(wide.Height, Is.LessThanOrEqualTo(420.01f));
            Assert.That(wide.Cell, Is.LessThan(phone.Cell + 100f));
        }

        [Test]
        public void TheFrame_VoidAlignsWithTheGrid_AtEveryBoardSize()
        {
            // Çerçeve sanatının ölçülen iç boşluğu (kesici), ızgaranın dikdörtgenine piksel hassasiyetiyle oturur: bir kayık değer görünür.
            FrameInsetData inset = GameArt.FrameInset();
            Assert.That(inset, Is.Not.Null, "frame-inset.json yüklenemedi");
            foreach (Vector2 size in new[] { new Vector2(360f, 520f), new Vector2(358f, 700f), new Vector2(560f, 420f) })
            {
                GameController c = Support.ViewFixtures.NewController();
                c.Board.SetAvailableSize(size.x, size.y);
                BoardGeometry g = c.Board.Geometry;
                VisualElement frame = c.Board.Q<VisualElement>(className: "board__frame");
                Assert.That(frame, Is.Not.Null);
                float left = frame.style.left.value.value;
                float top = frame.style.top.value.value;
                float width = frame.style.width.value.value;
                float height = frame.style.height.value.value;
                float scale = frame.style.unitySliceScale.value;
                Assert.That(scale, Is.GreaterThan(0f), "dilim ölçeği uygulanmamış");
                Assert.That(left + inset.left * scale, Is.EqualTo(g.OriginX).Within(0.5f), size + " sol");
                Assert.That(top + inset.top * scale, Is.EqualTo(g.OriginY).Within(0.5f), size + " üst");
                Assert.That(left + width - inset.right * scale, Is.EqualTo(g.OriginX + g.Columns * g.Cell).Within(0.5f), size + " sağ");
                Assert.That(top + height - inset.bottom * scale, Is.EqualTo(g.OriginY + g.Rows * g.Cell).Within(0.5f), size + " alt");
                Assert.That(frame.style.unitySliceLeft.value, Is.EqualTo(inset.left));
                Assert.That(frame.style.unitySliceTop.value, Is.EqualTo(inset.top));
            }
        }

        [Test]
        public void ThePreviewStrip_SitsAboveTheFrame_NotInsideIt()
        {
            // Şerit yuvaları çerçevenin üst kalınlığının üstündedir; ilk yuva çerçeveye binmez.
            BoardGeometry g = BoardGeometry.Fit(9, 9, 2, 358f, 700f);
            float slot0Bottom = g.OriginY + (BoardGeometry.StripSlotCenterY(0) + 0.25f) * g.Cell;
            Assert.That(slot0Bottom, Is.LessThanOrEqualTo(g.OriginY - g.Pad + 0.5f), "birinci şerit taşının altı çerçevenin üst kenarını geçiyor");
            float slot1Top = g.OriginY + (BoardGeometry.StripSlotCenterY(1) - 0.25f) * g.Cell;
            Assert.That(slot1Top, Is.GreaterThanOrEqualTo(-0.5f), "ikinci şerit taşı kartın dışına taşıyor");
        }

        /// <summary>
        /// Önizleme taşı opaklığı aralığı. GEREKÇE: önizleme okunur ama gerçek taştan ayırt edilir olmalı. Alt sınır: ≤ 0,5 olunca küçük
        /// simge cam şeritte seçilemez (eski 0,55 masaüstünde fazla silikti; 0,6 en az kabul edilen). Üst sınır: ≥ 0,9 olunca önizleme
        /// tahtadaki gerçek taşla (opaklık 1) karışır, oyuncu hangisine dokunabileceğini ayıramaz; 0,85 en çok kabul edilen.
        /// </summary>
        public const float MinStripAlpha = 0.6f;

        public const float MaxStripAlpha = 0.85f;

        [Test]
        public void StripTileAlpha_IsReadableButClearlyDifferentFromARealTile()
        {
            Assert.That(BoardGeometry.StripTileAlpha, Is.InRange(MinStripAlpha, MaxStripAlpha),
                "önizleme taşı opaklığı [" + MinStripAlpha + ", " + MaxStripAlpha + "] dışında: çok soluksa okunmaz (≤ 0,5), gerçek taş kadar opaksa (≥ 0,9) ondan ayrılmaz");
        }

        [Test]
        public void ThePreviewStripTiles_ActuallyRest_AtTheStripAlpha_AfterTheEntranceAndAfterMoves()
        {
            // Sabit değer tek başına yetmez: görünür şerit taşları gerçekten bu opaklıkta durmalı (koda sabit yazılmış bir sayı da yakalanır).
            GameController c = Support.ViewFixtures.NewController(new GameConfig { Seed = 20261129 });
            c.RunUntilIdle(15f);
            AssertStripTilesRestInRange(c, "girişten sonra");
            for (int m = 0; m < 3 && c.Session.State == SessionState.Playing; m++)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                Assert.That(c.OnSwapRequested(move.A, move.B), Is.True);
                c.RunUntilIdle(30f);
                AssertStripTilesRestInRange(c, "hamle " + (m + 1) + " sonrası");
            }
        }

        private static void AssertStripTilesRestInRange(GameController c, string when)
        {
            int expected = 0;
            for (int col = 0; col < c.Board.Columns; col++) expected += c.Board.StripTypes(col).Count;
            Assert.That(expected, Is.GreaterThan(0), "test önkoşulu: demo seviyesinde önizleme var");
            int found = 0;
            foreach (TileView tile in c.Board.Query<TileView>().ToList())
            {
                if (!Mathf.Approximately(tile.Motion.Scale.Target, BoardGeometry.StripTileScale)) continue;
                found++;
                Assert.That(tile.Motion.Alpha.Target, Is.InRange(MinStripAlpha, MaxStripAlpha), when + ": şerit taşı hedef opaklığı");
                Assert.That(tile.Motion.Alpha.Value, Is.InRange(MinStripAlpha, MaxStripAlpha), when + ": şerit taşı oturmuş opaklığı");
                Assert.That(tile.style.opacity.value, Is.InRange(MinStripAlpha, MaxStripAlpha), when + ": öğeye yazılmış opaklık");
            }

            Assert.That(found, Is.EqualTo(expected), when + ": ölçeği şerit boyunda olan taş sayısı şerit taşı sayısına eşit olmalı");
        }

        [Test]
        public void StripSlots_StackUpwardFromTheBoard()
        {
            Assert.That(BoardGeometry.StripSlotCenterY(0), Is.LessThan(0f));
            Assert.That(BoardGeometry.StripSlotCenterY(1), Is.LessThan(BoardGeometry.StripSlotCenterY(0)));
            Assert.That(BoardGeometry.StripUnits(2), Is.GreaterThan(BoardGeometry.StripUnits(0)));
        }

        [Test]
        public void TileAppearance_MapsDefaultPieces()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            int red = pieces.TypeOfColor(0);
            TileAppearance a = TileAppearance.From(pieces.Get(red), pieces.Create(red));
            Assert.That(a.Kind, Is.EqualTo(TileKind.Color));
            Assert.That(a.ColorId, Is.EqualTo(0));
            int box;
            Assert.That(pieces.TryGetById(DefaultPieces.BoxId, out box), Is.True);
            TileAppearance crate = TileAppearance.From(pieces.Get(box), pieces.Create(box).WithHp(0));
            Assert.That(crate.Kind, Is.EqualTo(TileKind.Blocker));
            Assert.That(crate.IsDamaged, Is.True);
            int rocket;
            Assert.That(pieces.TryGetById(DefaultPieces.RocketVerticalId, out rocket), Is.True);
            Assert.That(TileAppearance.From(pieces.Get(rocket), pieces.Create(rocket)).Kind, Is.EqualTo(TileKind.RocketVertical));
        }

        [Test]
        public void Glyphs_AreDistinctPerColor_ForColorBlindness()
        {
            HashSet<PlaceholderTileSkin.Glyph> glyphs = new HashSet<PlaceholderTileSkin.Glyph>();
            for (int c = 0; c < 5; c++) glyphs.Add(PlaceholderTileSkin.GlyphOf(c));
            Assert.That(glyphs.Count, Is.EqualTo(5), "beş renk, beş farklı şekil");
        }
    }
}
