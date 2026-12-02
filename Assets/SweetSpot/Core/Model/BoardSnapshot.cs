using System;
using System.Globalization;
using System.Text;

namespace SweetSpot.Core.Model
{
    /// <summary>
    /// Tahtanın değişmez kopyası. Olay sözleşmesi testinde ve altın tekrar testinde karşılaştırma birimidir.
    /// </summary>
    public sealed class BoardSnapshot : IEquatable<BoardSnapshot>
    {
        private readonly Piece[] cells;

        internal BoardSnapshot(int width, int height, Piece[] source)
        {
            Width = width;
            Height = height;
            cells = (Piece[])source.Clone();
        }

        public int Width { get; }

        public int Height { get; }

        public Piece Get(int row, int column)
        {
            if (row < 0 || row >= Height) throw new ArgumentOutOfRangeException(nameof(row));
            if (column < 0 || column >= Width) throw new ArgumentOutOfRangeException(nameof(column));
            return cells[row * Width + column];
        }

        public bool Equals(BoardSnapshot other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (Width != other.Width || Height != other.Height) return false;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] != other.cells[i]) return false;
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as BoardSnapshot);
        }

        public override int GetHashCode()
        {
            return unchecked((int)Fnv1a64());
        }

        /// <summary>
        /// Kültürden bağımsız, kararlı 16 haneli onaltılık özet (FNV-1a 64: boyut + her hücrenin tür ve canı).
        /// Altın tekrar testi bu değeri sabitler.
        /// </summary>
        public string Digest()
        {
            return Fnv1a64().ToString("x16", CultureInfo.InvariantCulture);
        }

        /// <summary>Satır satır "tür:can" biçimi; hata ayıklama ve test mesajları içindir.</summary>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            for (int r = 0; r < Height; r++)
            {
                for (int c = 0; c < Width; c++)
                {
                    if (c > 0) sb.Append(' ');
                    sb.Append(cells[r * Width + c].ToString());
                }

                sb.Append('\n');
            }

            return sb.ToString();
        }

        private ulong Fnv1a64()
        {
            ulong hash = 14695981039346656037UL;
            hash = Mix(hash, Width);
            hash = Mix(hash, Height);
            for (int i = 0; i < cells.Length; i++)
            {
                hash = Mix(hash, cells[i].Type);
                hash = Mix(hash, cells[i].Hp);
            }

            return hash;
        }

        private static ulong Mix(ulong hash, int value)
        {
            unchecked
            {
                uint v = (uint)value;
                for (int shift = 0; shift < 32; shift += 8)
                {
                    hash ^= (v >> shift) & 0xFFu;
                    hash *= 1099511628211UL;
                }
            }

            return hash;
        }
    }
}
