using System;
using SweetSpot.Core.Model;

namespace SweetSpot.View.InputHandling
{
    /// <summary>
    /// Sürükleme hareketini bir takas yönüne çevirir (saf C#). Baskın eksen kazanır; eşik kare boyunun bir kesridir
    /// (kare büyüdükçe eşik de büyür, parmak ve fare aynı hissi verir).
    /// </summary>
    public static class SwapGesture
    {
        /// <summary>Takasın başlaması için gereken sürükleme (kare kesri).</summary>
        public const float ThresholdFraction = 0.35f;

        /// <summary>
        /// (dx, dy) piksel kaymasından komşu yönünü çıkarır: (satır, sütun) farkı. Eşik aşılmadıysa (0, 0).
        /// Ekran y'si aşağı artar, satır da aşağı artar: dy &gt; 0 → satır +1.
        /// </summary>
        public static GridPos Direction(float dx, float dy, float cellPixels)
        {
            if (!(cellPixels > 0f)) throw new ArgumentOutOfRangeException(nameof(cellPixels));
            float ax = Math.Abs(dx);
            float ay = Math.Abs(dy);
            if (Math.Max(ax, ay) < ThresholdFraction * cellPixels) return new GridPos(0, 0);
            if (ax >= ay) return new GridPos(0, dx > 0f ? 1 : -1);
            return new GridPos(dy > 0f ? 1 : -1, 0);
        }
    }
}
