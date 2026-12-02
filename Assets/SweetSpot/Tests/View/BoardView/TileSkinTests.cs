using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.Tests.BoardView
{
    /// <summary>
    /// Renk körlüğü için ikinci ipucu: her renkli taşın içine şekil GERÇEKTEN çizilir ve beş türün şekli birbirinden farklıdır.
    /// Çizim komutları sahte bir tuvalde kaydedilir (Painter2D'nin yerine; grafik kartı gerekmez).
    /// </summary>
    public class TileSkinTests
    {
        private const float Size = 60f;

        private sealed class Command
        {
            public string Shape;
            public Color Color;
            public Rect Bounds;
        }

        private sealed class RecordingCanvas : ITileCanvas
        {
            public readonly List<Command> Commands = new List<Command>();

            public void FillRoundedRect(float x, float y, float width, float height, float radius, Color fill)
            {
                Commands.Add(new Command { Shape = "rect", Color = fill, Bounds = new Rect(x, y, width, height) });
            }

            public void FillPolygon(Vector2[] points, Color fill)
            {
                Commands.Add(new Command { Shape = "poly" + points.Length, Color = fill, Bounds = BoundsOf(points) });
            }

            public void FillCircle(Vector2 center, float radius, Color fill)
            {
                Commands.Add(new Command { Shape = "circle", Color = fill, Bounds = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f) });
            }

            public void StrokePolyline(Vector2[] points, float width, Color color)
            {
                Commands.Add(new Command { Shape = "stroke", Color = color, Bounds = BoundsOf(points) });
            }

            private static Rect BoundsOf(Vector2[] points)
            {
                Vector2 min = points[0];
                Vector2 max = points[0];
                foreach (Vector2 p in points)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }

                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        private static List<Command> GlyphCommands(PlaceholderTileSkin skin, int colorId)
        {
            RecordingCanvas canvas = new RecordingCanvas();
            skin.Paint(canvas, new TileAppearance(TileKind.Color, colorId, 1, 1), Size);
            Color ink = skin.GlyphInkOf(colorId);
            return canvas.Commands.FindAll(c => c.Color == ink);
        }

        [Test]
        public void EveryColorTile_PaintsItsGlyph_InTheGlyphInk_InsideTheTile()
        {
            PlaceholderTileSkin skin = new PlaceholderTileSkin();
            for (int colorId = 0; colorId < 5; colorId++)
            {
                List<Command> glyph = GlyphCommands(skin, colorId);
                Assert.That(glyph.Count, Is.EqualTo(1), "renk " + colorId + ": şekil çizilmedi (renk körlüğü ipucu yok)");
                Rect b = glyph[0].Bounds;
                Assert.That(b.width, Is.GreaterThan(Size * 0.3f), "renk " + colorId + ": şekil okunamayacak kadar küçük");
                Assert.That(b.height, Is.GreaterThan(Size * 0.3f), "renk " + colorId + ": şekil okunamayacak kadar küçük");
                Assert.That(b.xMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(b.yMin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(b.xMax, Is.LessThanOrEqualTo(Size));
                Assert.That(b.yMax, Is.LessThanOrEqualTo(Size));
            }
        }

        [Test]
        public void TheFiveColorTiles_HaveFiveDifferentShapes_MatchingTheImagePrompts()
        {
            PlaceholderTileSkin skin = new PlaceholderTileSkin();
            // docs/image-prompts.md: kırmızı daire, yeşil altıgen, mavi(teal) baklava, sarı üçgen, mor kare.
            string[] expected = { "circle", "poly6", "poly4", "poly3", "rect" };
            HashSet<string> seen = new HashSet<string>();
            for (int colorId = 0; colorId < 5; colorId++)
            {
                List<Command> glyph = GlyphCommands(skin, colorId);
                Assert.That(glyph.Count, Is.EqualTo(1), "renk " + colorId);
                Assert.That(glyph[0].Shape, Is.EqualTo(expected[colorId]), "renk " + colorId + " şekli");
                seen.Add(glyph[0].Shape);
            }

            Assert.That(seen.Count, Is.EqualTo(5), "beş tür beş farklı şekil olmalı");
        }

        [Test]
        public void GlyphInk_ContrastsWithTheTileFace()
        {
            // Şekil, yüzden ayırt edilebilir olmalı: mürekkep ile yüz arasında WCAG kontrastı en az 3:1 (grafik öğe alt sınırı).
            PlaceholderTileSkin skin = new PlaceholderTileSkin();
            for (int colorId = 0; colorId < 5; colorId++)
            {
                RecordingCanvas canvas = new RecordingCanvas();
                skin.Paint(canvas, new TileAppearance(TileKind.Color, colorId, 1, 1), Size);
                Color face = canvas.Commands[1].Color;
                double ratio = Support.Contrast.Ratio(skin.GlyphInkOf(colorId), face);
                Assert.That(ratio, Is.GreaterThanOrEqualTo(3.0), "renk " + colorId + " şekil/yüz kontrastı " + ratio.ToString("0.00"));
            }
        }
    }
}
