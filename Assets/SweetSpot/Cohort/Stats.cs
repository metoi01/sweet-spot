using System;
using System.Collections.Generic;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// Tekrarlar üzerinden ortalama ve %95 güven aralığı (Student t). Aralık düzeltmesizdir (çoklu karşılaştırma
    /// düzeltmesi yok; rapor bunu yazar). n &lt; 2 ise yarı genişlik sonsuz: aralık sıfırı kapsar ("belirsiz").
    /// </summary>
    public readonly struct Interval
    {
        public Interval(double mean, double halfWidth, int n)
        {
            Mean = mean;
            HalfWidth = halfWidth;
            N = n;
        }

        public readonly double Mean, HalfWidth;
        public readonly int N;

        public double Lower => Mean - HalfWidth;
        public double Upper => Mean + HalfWidth;

        public bool IsDefined => !double.IsNaN(Mean);

        /// <summary>Aralık sıfırı kapsıyor mu (tanımsız ortalama da belirsiz sayılır).</summary>
        public bool ContainsZero => double.IsNaN(Mean) || (Lower <= 0.0 && Upper >= 0.0);

        /// <summary>Anlamlı yön: aralık sıfırı kapsamıyorsa ortalamanın işareti (+1/-1), aksi halde 0.</summary>
        public int SignificantSign => ContainsZero ? 0 : (Mean > 0 ? 1 : -1);
    }

    public static class Stats
    {
        // Student t, iki yanlı %95, serbestlik derecesi 1..30 (standart tablo değerleri).
        private static readonly double[] T975 =
        {
            12.706, 4.303, 3.182, 2.776, 2.571, 2.447, 2.365, 2.306, 2.262, 2.228,
            2.201, 2.179, 2.160, 2.145, 2.131, 2.120, 2.110, 2.101, 2.093, 2.086,
            2.080, 2.074, 2.069, 2.064, 2.060, 2.056, 2.052, 2.048, 2.045, 2.042
        };

        /// <summary>İki yanlı %95 kritik t; df &gt; 30 için 1,96 (normal yaklaşım, hafif iyimser).</summary>
        public static double TCritical(int df)
        {
            if (df < 1) throw new ArgumentOutOfRangeException(nameof(df));
            return df <= T975.Length ? T975[df - 1] : 1.96;
        }

        /// <summary>Örneklerin ortalaması ve %95 aralığı; NaN örnekler atlanır, hiç kalmazsa ortalama NaN.</summary>
        public static Interval Of(IReadOnlyList<double> samples)
        {
            List<double> clean = new List<double>(samples.Count);
            for (int i = 0; i < samples.Count; i++)
            {
                if (!double.IsNaN(samples[i])) clean.Add(samples[i]);
            }

            return Summarize(clean);
        }

        /// <summary>Eşli fark a[i] - b[i] için ortalama ve %95 aralığı; çiftte NaN varsa o çift atlanır.</summary>
        public static Interval OfDifference(IReadOnlyList<double> a, IReadOnlyList<double> b)
        {
            if (a.Count != b.Count) throw new ArgumentException("eşli örnekler aynı uzunlukta olmalı");
            List<double> diffs = new List<double>(a.Count);
            for (int i = 0; i < a.Count; i++)
            {
                if (double.IsNaN(a[i]) || double.IsNaN(b[i])) continue;
                diffs.Add(a[i] - b[i]);
            }

            return Summarize(diffs);
        }

        private static Interval Summarize(List<double> values)
        {
            int n = values.Count;
            if (n == 0) return new Interval(double.NaN, double.PositiveInfinity, 0);
            double sum = 0;
            for (int i = 0; i < n; i++) sum += values[i];
            double mean = sum / n;
            if (n < 2) return new Interval(mean, double.PositiveInfinity, n);
            double squares = 0;
            for (int i = 0; i < n; i++)
            {
                double d = values[i] - mean;
                squares += d * d;
            }

            double sd = Math.Sqrt(squares / (n - 1));
            return new Interval(mean, TCritical(n - 1) * sd / Math.Sqrt(n), n);
        }
    }
}
