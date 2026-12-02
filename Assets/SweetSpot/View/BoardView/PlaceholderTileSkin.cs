using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Yer tutucu skin: düz renkli taş + renk körlüğü için ikinci ayırt edici olarak vektör şekil (daire, altıgen, baklava, üçgen, kare).
    /// Raster sprite değildir: Painter2D ile çizilir. Gerçek taş seti gelince yerine yeni bir <see cref="ITileSkin"/> konur
    /// (README'de "görsel bekleniyor"). Renkler USS özel özelliklerinden (--tile-0 ... --tile-4 vb.) okunur; okunamazsa açık tema varsayılanları geçerlidir.
    /// </summary>
    public sealed class PlaceholderTileSkin : ITileSkin
    {
        /// <summary>Renk kimliğine göre şekil: kırmızı daire, yeşil altıgen, mavi baklava, sarı üçgen, mor kare (docs/image-prompts.md ile aynı eşleme).</summary>
        public enum Glyph
        {
            Circle = 0,
            Hexagon = 1,
            Diamond = 2,
            Triangle = 3,
            Square = 4
        }

        private static readonly Glyph[] GlyphByColor =
        {
            Glyph.Circle, Glyph.Hexagon, Glyph.Diamond, Glyph.Triangle, Glyph.Square
        };

        private static readonly string[] FaceTokens = { "--tile-0", "--tile-1", "--tile-2", "--tile-3", "--tile-4" };
        private static readonly string[] GlyphTokens = { "--tile-glyph-0", "--tile-glyph-1", "--tile-glyph-2", "--tile-glyph-3", "--tile-glyph-4" };

        private readonly Palette palette = new Palette();

        public event Action Changed;

        public static Glyph GlyphOf(int colorId)
        {
            int index = colorId < 0 ? 0 : colorId % GlyphByColor.Length;
            return GlyphByColor[index];
        }

        public VisualElement Build(TileAppearance appearance)
        {
            return new GlyphTileElement(this, appearance);
        }

        public void Refresh(VisualElement visual, TileAppearance appearance)
        {
            GlyphTileElement element = visual as GlyphTileElement;
            if (element == null) return;
            element.Appearance = appearance;
            element.MarkDirtyRepaint();
        }

        public bool ApplyTheme(ICustomStyle style)
        {
            bool changed = false;
            for (int i = 0; i < palette.Face.Length; i++)
            {
                changed |= Read(style, FaceTokens[i], ref palette.Face[i]);
                changed |= Read(style, GlyphTokens[i], ref palette.GlyphInk[i]);
            }

            changed |= Read(style, "--crate", ref palette.Crate);
            changed |= Read(style, "--crate-line", ref palette.CrateLine);
            changed |= Read(style, "--rocket-face", ref palette.RocketFace);
            changed |= Read(style, "--rocket-ink", ref palette.RocketInk);
            changed |= Read(style, "--rocket-accent", ref palette.RocketAccent);
            if (changed)
            {
                Action handler = Changed;
                if (handler != null) handler();
            }

            return changed;
        }

        private static bool Read(ICustomStyle style, string name, ref Color target)
        {
            Color value;
            if (!style.TryGetValue(new CustomStyleProperty<Color>(name), out value)) return false;
            if (value == target) return false;
            target = value;
            return true;
        }

        /// <summary>Renk tablosu; USS token okunamazsa açık tema değerleri (Theme.uss ile aynı).</summary>
        internal sealed class Palette
        {
            public readonly Color[] Face =
            {
                Hex(0xD8553F), Hex(0x4F9A3C), Hex(0x1F7A7A), Hex(0xDDA42A), Hex(0x7B3F6E)
            };

            public readonly Color[] GlyphInk =
            {
                Hex(0xFFF8EE), Hex(0xFFF8EE), Hex(0xFFF8EE), Hex(0x1F2328), Hex(0xFFF8EE)
            };

            public Color Crate = Hex(0xB98B5E);
            public Color CrateLine = Hex(0x6E4F31);
            public Color RocketFace = Hex(0xFBF9F4);
            public Color RocketInk = Hex(0x1F2328);
            public Color RocketAccent = Hex(0x8FA68E);

            private static Color Hex(int rgb)
            {
                return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
            }
        }

        /// <summary>Tek bir taşın vektör çizimi.</summary>
        internal sealed class GlyphTileElement : VisualElement
        {
            private readonly PlaceholderTileSkin owner;

            public GlyphTileElement(PlaceholderTileSkin owner, TileAppearance appearance)
            {
                this.owner = owner;
                Appearance = appearance;
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0;
                style.top = 0;
                style.right = 0;
                style.bottom = 0;
                generateVisualContent += OnGenerate;
                RegisterCallback<AttachToPanelEvent>(e => owner.Changed += Repaint);
                RegisterCallback<DetachFromPanelEvent>(e => owner.Changed -= Repaint);
            }

            public TileAppearance Appearance { get; set; }

            private void Repaint()
            {
                MarkDirtyRepaint();
            }

            private void OnGenerate(MeshGenerationContext context)
            {
                Rect rect = contentRect;
                float s = Mathf.Min(rect.width, rect.height);
                if (s < 2f) return;
                owner.Paint(new Painter2DCanvas(context.painter2D), Appearance, s);
            }
        }

        /// <summary>
        /// Taşı verilen tuvale çizer (s = kenar uzunluğu). Komutlar <see cref="ITileCanvas"/>'a gider: oyunda Painter2D, testte komutları
        /// kaydeden sahte tuval (renk körlüğü için ikinci ipucu olan şeklin gerçekten çizildiği böyle sınanır).
        /// </summary>
        public void Paint(ITileCanvas canvas, TileAppearance appearance, float s)
        {
            if (canvas == null) throw new ArgumentNullException(nameof(canvas));
            if (s < 2f) return;
            switch (appearance.Kind)
            {
                case TileKind.Blocker: PaintCrate(canvas, palette, appearance, s); break;
                case TileKind.RocketHorizontal: PaintRocket(canvas, palette, s, true); break;
                case TileKind.RocketVertical: PaintRocket(canvas, palette, s, false); break;
                default: PaintColorTile(canvas, palette, appearance, s); break;
            }
        }

        /// <summary>Renk kimliğinin şekil mürekkebi (güncel temadan).</summary>
        public Color GlyphInkOf(int colorId)
        {
            return palette.GlyphInk[Mathf.Max(0, colorId) % palette.GlyphInk.Length];
        }

        private static void PaintColorTile(ITileCanvas p, Palette pal, TileAppearance appearance, float s)
        {
            int colorId = Mathf.Max(0, appearance.ColorId) % pal.Face.Length;
            Color face = pal.Face[colorId];
            float raise = s * 0.07f;
            p.FillRoundedRect(0f, raise, s, s - raise, s * 0.26f, Darken(face, 0.22f));
            p.FillRoundedRect(0f, 0f, s, s - raise, s * 0.26f, face);
            PaintGlyph(p, GlyphOf(colorId), new Vector2(s * 0.5f, (s - raise) * 0.5f), s * 0.23f, pal.GlyphInk[colorId]);
        }

        private static void PaintCrate(ITileCanvas p, Palette pal, TileAppearance appearance, float s)
        {
            float raise = s * 0.07f;
            float h = s - raise;
            p.FillRoundedRect(0f, raise, s, h, s * 0.14f, Darken(pal.Crate, 0.25f));
            p.FillRoundedRect(0f, 0f, s, h, s * 0.14f, pal.Crate);
            Color line = pal.CrateLine;
            line.a = 0.55f;
            for (int i = 1; i <= 2; i++)
            {
                p.StrokePolyline(new[] { new Vector2(s * 0.06f, h * i / 3f), new Vector2(s * 0.94f, h * i / 3f) }, s * 0.04f, line);
            }

            if (appearance.IsDamaged)
            {
                p.StrokePolyline(new[]
                {
                    new Vector2(s * 0.68f, h * 0.06f), new Vector2(s * 0.52f, h * 0.34f), new Vector2(s * 0.62f, h * 0.5f),
                    new Vector2(s * 0.40f, h * 0.78f), new Vector2(s * 0.46f, h * 0.94f)
                }, s * 0.055f, pal.CrateLine);
            }
        }

        private static void PaintRocket(ITileCanvas p, Palette pal, float s, bool horizontal)
        {
            float raise = s * 0.07f;
            float h = s - raise;
            p.FillRoundedRect(0f, raise, s, h, s * 0.26f, Darken(pal.RocketFace, 0.16f));
            p.FillRoundedRect(0f, 0f, s, h, s * 0.26f, pal.RocketFace);
            Vector2 c = new Vector2(s * 0.5f, h * 0.5f);
            float reach = s * 0.30f;
            Vector2 from = horizontal ? new Vector2(c.x - reach, c.y) : new Vector2(c.x, c.y - reach);
            Vector2 to = horizontal ? new Vector2(c.x + reach, c.y) : new Vector2(c.x, c.y + reach);
            p.StrokePolyline(new[] { from, to }, s * 0.07f, pal.RocketInk);
            float head = s * 0.15f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 tip = horizontal ? new Vector2(c.x + side * (reach + head * 0.4f), c.y) : new Vector2(c.x, c.y + side * (reach + head * 0.4f));
                Vector2 a = horizontal ? new Vector2(tip.x - side * head, tip.y - head) : new Vector2(tip.x - head, tip.y - side * head);
                Vector2 b = horizontal ? new Vector2(tip.x - side * head, tip.y + head) : new Vector2(tip.x + head, tip.y - side * head);
                p.FillPolygon(new[] { tip, a, b }, pal.RocketAccent);
            }
        }

        private static void PaintGlyph(ITileCanvas p, Glyph glyph, Vector2 c, float r, Color ink)
        {
            switch (glyph)
            {
                case Glyph.Circle:
                    p.FillCircle(c, r, ink);
                    break;
                case Glyph.Hexagon:
                {
                    Vector2[] pts = new Vector2[6];
                    for (int i = 0; i < 6; i++)
                    {
                        float a = Mathf.Deg2Rad * (60f * i - 30f);
                        pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.08f;
                    }

                    p.FillPolygon(pts, ink);
                    break;
                }
                case Glyph.Diamond:
                    p.FillPolygon(new[] { c + new Vector2(0f, -r * 1.2f), c + new Vector2(r * 1.05f, 0f), c + new Vector2(0f, r * 1.2f), c + new Vector2(-r * 1.05f, 0f) }, ink);
                    break;
                case Glyph.Triangle:
                    p.FillPolygon(new[] { c + new Vector2(0f, -r * 1.1f), c + new Vector2(r * 1.1f, r * 0.85f), c + new Vector2(-r * 1.1f, r * 0.85f) }, ink);
                    break;
                default:
                    p.FillRoundedRect(c.x - r * 0.92f, c.y - r * 0.92f, r * 1.84f, r * 1.84f, r * 0.22f, ink);
                    break;
            }
        }

        private static Color Darken(Color c, float amount)
        {
            return new Color(c.r * (1f - amount), c.g * (1f - amount), c.b * (1f - amount), c.a);
        }
    }
}
