using UnityEngine;
using UnityEngine.UIElements;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Taş çiziminin kullandığı en küçük tuval: dolu yuvarlak dikdörtgen, çokgen, daire ve çizgi. Oyunda <see cref="Painter2DCanvas"/>
    /// (UI Toolkit Painter2D), testte komutları kaydeden sahte tuval kullanılır.
    /// </summary>
    public interface ITileCanvas
    {
        void FillRoundedRect(float x, float y, float width, float height, float radius, Color fill);

        void FillPolygon(Vector2[] points, Color fill);

        void FillCircle(Vector2 center, float radius, Color fill);

        void StrokePolyline(Vector2[] points, float width, Color color);
    }

    /// <summary><see cref="ITileCanvas"/>'ın Painter2D karşılığı (generateVisualContent içinde).</summary>
    public sealed class Painter2DCanvas : ITileCanvas
    {
        private readonly Painter2D p;

        public Painter2DCanvas(Painter2D painter)
        {
            p = painter ?? throw new System.ArgumentNullException(nameof(painter));
        }

        public void FillRoundedRect(float x, float y, float w, float h, float r, Color fill)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(new Vector2(x + r, y));
            p.LineTo(new Vector2(x + w - r, y));
            p.Arc(new Vector2(x + w - r, y + r), r, Angle.Degrees(270f), Angle.Degrees(360f));
            p.LineTo(new Vector2(x + w, y + h - r));
            p.Arc(new Vector2(x + w - r, y + h - r), r, Angle.Degrees(0f), Angle.Degrees(90f));
            p.LineTo(new Vector2(x + r, y + h));
            p.Arc(new Vector2(x + r, y + h - r), r, Angle.Degrees(90f), Angle.Degrees(180f));
            p.LineTo(new Vector2(x, y + r));
            p.Arc(new Vector2(x + r, y + r), r, Angle.Degrees(180f), Angle.Degrees(270f));
            p.ClosePath();
            p.Fill();
        }

        public void FillPolygon(Vector2[] points, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
        }

        public void FillCircle(Vector2 center, float radius, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p.ClosePath();
            p.Fill();
        }

        public void StrokePolyline(Vector2[] points, float width, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.Stroke();
        }
    }
}
