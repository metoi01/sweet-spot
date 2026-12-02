using System;
using System.Globalization;

namespace SweetSpot.Core.Model
{
    /// <summary>
    /// Tahta koordinatı. Satır 0 en üsttür, sütun 0 en soldur.
    /// Sıralama satır-sütun (row-major) sırasıdır; botların eşitlik bozması bu sıraya dayanır.
    /// </summary>
    public readonly struct GridPos : IEquatable<GridPos>, IComparable<GridPos>
    {
        public readonly int Row;
        public readonly int Column;

        public GridPos(int row, int column)
        {
            Row = row;
            Column = column;
        }

        public GridPos Offset(int deltaRow, int deltaColumn)
        {
            return new GridPos(Row + deltaRow, Column + deltaColumn);
        }

        /// <summary>Dört yönden birinde komşu mu (çapraz değil, kendisi değil).</summary>
        public bool IsAdjacentTo(GridPos other)
        {
            int dr = Row - other.Row;
            int dc = Column - other.Column;
            if (dr < 0) dr = -dr;
            if (dc < 0) dc = -dc;
            return dr + dc == 1;
        }

        public bool Equals(GridPos other)
        {
            return Row == other.Row && Column == other.Column;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPos other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked(Row * 397) ^ Column;
        }

        public int CompareTo(GridPos other)
        {
            int byRow = Row.CompareTo(other.Row);
            return byRow != 0 ? byRow : Column.CompareTo(other.Column);
        }

        public static bool operator ==(GridPos left, GridPos right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(GridPos left, GridPos right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return "(" + Row.ToString(CultureInfo.InvariantCulture) + "," + Column.ToString(CultureInfo.InvariantCulture) + ")";
        }
    }
}
