using System;

namespace SweetSpot.Sim.Metrics
{
    /// <summary>
    /// Binom oranı için Wilson güven aralığı (varsayılan %95, z = 1,959963984540054).
    /// p = 0,5 ve N = 1000'de yarı genişlik ≈ 0,031 (tasarım belgesi §5). Aralıklar çoklu karşılaştırma için düzeltilmemiştir.
    /// </summary>
    public static class WilsonInterval
    {
        /// <summary>%95 aralığın standart normal tepe noktası (iki yanlı).</summary>
        public const double Z95 = 1.959963984540054;

        /// <summary>
        /// <paramref name="successes"/> / <paramref name="trials"/> için aralık. trials = 0 ise bilgi yoktur: [0, 1].
        /// Sonuç [0, 1] içine kırpılır.
        /// </summary>
        public static void Compute(int successes, int trials, out double low, out double high)
        {
            if (trials < 0) throw new ArgumentOutOfRangeException(nameof(trials));
            if (successes < 0 || successes > trials) throw new ArgumentOutOfRangeException(nameof(successes));
            if (trials == 0)
            {
                low = 0.0;
                high = 1.0;
                return;
            }

            double n = trials;
            double p = successes / n;
            double z2 = Z95 * Z95;
            double denominator = 1.0 + z2 / n;
            double center = (p + z2 / (2.0 * n)) / denominator;
            double half = Z95 * Math.Sqrt(p * (1.0 - p) / n + z2 / (4.0 * n * n)) / denominator;
            low = Math.Max(0.0, center - half);
            high = Math.Min(1.0, center + half);
        }
    }
}
