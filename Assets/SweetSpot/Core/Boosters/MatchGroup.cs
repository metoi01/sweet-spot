using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;

namespace SweetSpot.Core.Boosters
{
    /// <summary>Eşleşmenin biçimi. Küme sabittir; yeni biçim <c>MatchFinder</c> değişikliği ister.</summary>
    public enum MatchShape
    {
        /// <summary>Tek bir düz sıra (yatay ya da dikey, en az 3).</summary>
        Line = 0,

        /// <summary>Kesişen birden çok sıra (L, T, artı).</summary>
        LOrT = 1
    }

    public enum MatchDirection
    {
        Horizontal = 0,
        Vertical = 1,

        /// <summary>Hem yatay hem dikey sıra içeren grup (<see cref="MatchShape.LOrT"/>).</summary>
        Both = 2
    }

    /// <summary>Bulunan bir eşleşme grubu (değişmez). Hücreler satır-sütun sırasındadır.</summary>
    public sealed class MatchGroup
    {
        private readonly GridPos[] cells;

        public MatchGroup(IReadOnlyList<GridPos> cells, int colorId, MatchShape shape, MatchDirection direction, int length,
            bool hasSwapCell, GridPos swapCell)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.Count < 3) throw new ArgumentException("eşleşme en az 3 hücre içerir", nameof(cells));
            if (length < 3) throw new ArgumentOutOfRangeException(nameof(length));
            this.cells = new GridPos[cells.Count];
            for (int i = 0; i < cells.Count; i++) this.cells[i] = cells[i];
            ColorId = colorId;
            Shape = shape;
            Direction = direction;
            Length = length;
            HasSwapCell = hasSwapCell;
            SwapCell = hasSwapCell ? swapCell : default(GridPos);
        }

        public IReadOnlyList<GridPos> Cells => cells;

        public int ColorId { get; }

        public MatchShape Shape { get; }

        public MatchDirection Direction { get; }

        /// <summary>Line için sıranın uzunluğu; LOrT için gruptaki en uzun sıranın uzunluğu.</summary>
        public int Length { get; }

        /// <summary>Oyuncunun takas ettiği hücrelerden biri bu grupta mı.</summary>
        public bool HasSwapCell { get; }

        /// <summary>Takas hücresi (yalnız <see cref="HasSwapCell"/> ise anlamlı).</summary>
        public GridPos SwapCell { get; }

        /// <summary>
        /// Booster'ın doğacağı doğal hücre: takas hücresi varsa o; yoksa Line için ortadaki hücre,
        /// LOrT için hem yatay hem dikey komşusu grupta olan ilk hücre (kesişim).
        /// </summary>
        public GridPos AnchorCell
        {
            get
            {
                if (HasSwapCell) return SwapCell;
                if (Shape == MatchShape.LOrT)
                {
                    for (int i = 0; i < cells.Length; i++)
                    {
                        if (HasNeighbor(cells[i], 0, 1) && HasNeighbor(cells[i], 1, 0)) return cells[i];
                    }
                }

                return cells[cells.Length / 2];
            }
        }

        public bool Contains(GridPos p)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == p) return true;
            }

            return false;
        }

        // Hücrenin (dRow, dCol) ya da (-dRow, -dCol) yönünde grup komşusu var mı.
        private bool HasNeighbor(GridPos p, int dRow, int dCol)
        {
            return Contains(p.Offset(dRow, dCol)) || Contains(p.Offset(-dRow, -dCol));
        }
    }
}
