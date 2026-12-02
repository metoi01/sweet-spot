using System;
using System.Collections.Generic;

namespace SweetSpot.Cohort
{
    /// <summary>Farkın işaret değiştirdiği nokta (noktalar arası doğrusal ara değer).</summary>
    public readonly struct Breakpoint
    {
        public Breakpoint(double x, int signBelow, int signAbove)
        {
            X = x;
            SignBelow = signBelow;
            SignAbove = signAbove;
        }

        public readonly double X;

        /// <summary>Kırılmanın altındaki yön: +1 = A önde (A - B &gt; 0), -1 = B önde.</summary>
        public readonly int SignBelow;

        /// <summary>Kırılmanın üstündeki yön.</summary>
        public readonly int SignAbove;
    }

    /// <summary>Güven aralığının sıfırı kapsadığı ardışık tarama noktaları (kapalı aralık).</summary>
    public readonly struct UncertainRange
    {
        public UncertainRange(double from, double to, int firstIndex, int lastIndex)
        {
            From = from;
            To = to;
            FirstIndex = firstIndex;
            LastIndex = lastIndex;
        }

        public readonly double From, To;
        public readonly int FirstIndex, LastIndex;
    }

    public sealed class BreakpointAnalysis
    {
        public BreakpointAnalysis(IReadOnlyList<Breakpoint> breakpoints, IReadOnlyList<UncertainRange> uncertain,
            int leaderAtLow, int leaderAtHigh, bool allUncertain)
        {
            Breakpoints = breakpoints;
            Uncertain = uncertain;
            LeaderAtLow = leaderAtLow;
            LeaderAtHigh = leaderAtHigh;
            AllUncertain = allUncertain;
        }

        public IReadOnlyList<Breakpoint> Breakpoints { get; }

        public IReadOnlyList<UncertainRange> Uncertain { get; }

        /// <summary>Taramanın alt ucundaki ilk sıfırdan farklı yön (0 = hiç fark yok).</summary>
        public int LeaderAtLow { get; }

        /// <summary>Taramanın üst ucundaki son sıfırdan farklı yön.</summary>
        public int LeaderAtHigh { get; }

        /// <summary>Tüm noktalarda aralık sıfırı kapsıyor.</summary>
        public bool AllUncertain { get; }
    }

    /// <summary>
    /// Kırılma noktası: A - B farkının ortalamasının işaret değiştirdiği değer (§10.3). İki ardışık nokta arasında
    /// doğrusal ara değer: x = x0 + (x1 - x0)·d0/(d0 - d1). Tam sıfır noktalar: sıfır dizisinin ilk ve son noktasının ortası.
    /// "Belirsiz bölge" = %95 aralığı sıfırı kapsayan ardışık noktalar.
    /// </summary>
    public static class BreakpointFinder
    {
        public static BreakpointAnalysis Analyze(IReadOnlyList<double> xs, IReadOnlyList<Interval> diffs)
        {
            if (xs.Count != diffs.Count) throw new ArgumentException("x ve fark listeleri aynı uzunlukta olmalı");
            if (xs.Count < 2) throw new ArgumentException("en az 2 nokta gerekli");
            for (int i = 1; i < xs.Count; i++)
            {
                if (!(xs[i] > xs[i - 1])) throw new ArgumentException("x değerleri artan olmalı");
            }

            List<Breakpoint> breakpoints = new List<Breakpoint>();
            int lastNonZero = -1;
            int lastSign = 0;
            for (int j = 0; j < xs.Count; j++)
            {
                double d = diffs[j].Mean;
                int sign = double.IsNaN(d) ? 0 : Math.Sign(d);
                if (sign == 0) continue;
                if (lastNonZero >= 0 && sign != lastSign)
                {
                    double x;
                    if (j == lastNonZero + 1)
                    {
                        double d0 = diffs[lastNonZero].Mean;
                        double d1 = d;
                        x = xs[lastNonZero] + (xs[j] - xs[lastNonZero]) * d0 / (d0 - d1);
                    }
                    else
                    {
                        x = (xs[lastNonZero + 1] + xs[j - 1]) / 2.0;
                    }

                    breakpoints.Add(new Breakpoint(x, lastSign, sign));
                }

                lastNonZero = j;
                lastSign = sign;
            }

            List<UncertainRange> uncertain = new List<UncertainRange>();
            int start = -1;
            for (int i = 0; i <= xs.Count; i++)
            {
                bool inside = i < xs.Count && diffs[i].ContainsZero;
                if (inside && start < 0) start = i;
                if (!inside && start >= 0)
                {
                    uncertain.Add(new UncertainRange(xs[start], xs[i - 1], start, i - 1));
                    start = -1;
                }
            }

            int low = 0;
            for (int i = 0; i < xs.Count && low == 0; i++) low = double.IsNaN(diffs[i].Mean) ? 0 : Math.Sign(diffs[i].Mean);
            int high = 0;
            for (int i = xs.Count - 1; i >= 0 && high == 0; i--) high = double.IsNaN(diffs[i].Mean) ? 0 : Math.Sign(diffs[i].Mean);

            bool all = uncertain.Count == 1 && uncertain[0].FirstIndex == 0 && uncertain[0].LastIndex == xs.Count - 1;
            return new BreakpointAnalysis(breakpoints, uncertain, low, high, all);
        }
    }
}
