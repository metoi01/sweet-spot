using UnityEngine;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Support
{
    /// <summary>
    /// Plaka görselinin krem/nane iç alanı (yazının durabileceği düz dolgu): merkez pikselden başlayıp yatay ve dikey yönde, tam opak ve
    /// dolguya RGB uzaklığı ≤ <see cref="FillTolerance"/> olan bitişik piksellerin uç noktaları. Halka, parlama ve gölge iç alana girmez.
    /// </summary>
    public struct PlateInner
    {
        public const float FillTolerance = 45f;

        public int Width;
        public int Height;
        public int Top;
        public int Bottom;
        public int Left;
        public int Right;

        /// <summary>Sol kenardan iç alana kadar (piksel).</summary>
        public int LeftInset => Left;

        /// <summary>Sağ kenardan iç alana kadar (piksel).</summary>
        public int RightInset => Width - 1 - Right;

        public static PlateInner Measure(Raster r)
        {
            int cx = r.Width / 2;
            int cy = r.Height / 2;
            Color32 fill = ArtFiles.Pixel(r, cx, cy);
            PlateInner p = new PlateInner { Width = r.Width, Height = r.Height, Top = cy, Bottom = cy, Left = cx, Right = cx };
            while (p.Top > 0 && IsFill(r, cx, p.Top - 1, fill)) p.Top--;
            while (p.Bottom < r.Height - 1 && IsFill(r, cx, p.Bottom + 1, fill)) p.Bottom++;
            while (p.Left > 0 && IsFill(r, p.Left - 1, cy, fill)) p.Left--;
            while (p.Right < r.Width - 1 && IsFill(r, p.Right + 1, cy, fill)) p.Right++;
            return p;
        }

        private static bool IsFill(Raster r, int x, int y, Color32 fill)
        {
            Color32 c = ArtFiles.Pixel(r, x, y);
            if (c.a != 255) return false;
            float dr = c.r - fill.r;
            float dg = c.g - fill.g;
            float db = c.b - fill.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db) <= FillTolerance;
        }
    }
}
