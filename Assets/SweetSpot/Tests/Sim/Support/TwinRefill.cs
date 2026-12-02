using System.Collections.Generic;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Session;

namespace SweetSpot.Sim.Tests.Support
{
    /// <summary>
    /// "İkiz kuyruk": oturumun şu an GÖRÜNEN önizlemesini (GetPreview) aynen verir, önizlemenin ötesinde ise başka bir
    /// tohumdan türeyen farklı taşlar verir. <c>session.CloneWithRefill(TwinRefill.For(...))</c> ile elde edilen ikiz oturum,
    /// tahtası ve önizlemesi aynı, gizli geleceği farklı bir oturumdur. Bilgi sınırına uyan bot ikisinde de aynı kararı vermelidir.
    /// </summary>
    public sealed class TwinRefill : IRefillSource
    {
        private readonly int[][] visible;
        private readonly int colors;
        private readonly long salt;
        private readonly int[] taken;

        private TwinRefill(int[][] visible, int colors, long salt)
        {
            this.visible = visible;
            this.colors = colors;
            this.salt = salt;
            taken = new int[visible.Length];
        }

        private TwinRefill(TwinRefill other)
        {
            visible = other.visible;
            colors = other.colors;
            salt = other.salt;
            taken = (int[])other.taken.Clone();
        }

        /// <summary>Gizli gelecek, seviyedeki renk sayısından türer (varsayılan kayıtta tür numarası = renk numarası).</summary>
        public static TwinRefill For(GameSession session, long salt)
        {
            int[][] visible = new int[session.Width][];
            for (int c = 0; c < visible.Length; c++)
            {
                IReadOnlyList<int> preview = session.GetPreview(c);
                visible[c] = new int[preview.Count];
                for (int k = 0; k < preview.Count; k++) visible[c][k] = preview[k];
            }

            return new TwinRefill(visible, session.Level.Colors, salt);
        }

        public int Take(int column, out int queueIndex)
        {
            queueIndex = taken[column];
            taken[column] = queueIndex + 1;
            return TypeAt(column, queueIndex);
        }

        public int Taken(int column)
        {
            return taken[column];
        }

        public int Peek(int column, int offset)
        {
            return TypeAt(column, taken[column] + offset);
        }

        public IRefillSource Clone()
        {
            return new TwinRefill(this);
        }

        private int TypeAt(int column, int index)
        {
            int[] known = visible[column];
            if (index < known.Length) return known[index];
            return CounterRng.Range(CounterRng.Hash(salt, RngStream.Refill, (ulong)column, (ulong)index), colors);
        }
    }
}
