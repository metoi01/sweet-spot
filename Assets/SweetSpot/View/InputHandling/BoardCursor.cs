using System;
using SweetSpot.Core.Model;

namespace SweetSpot.View.InputHandling
{
    public enum CursorAction
    {
        None = 0,
        Select = 1,
        Deselect = 2,
        Swap = 3
    }

    /// <summary>Etkinleştirmenin (Enter/Boşluk) sonucu. Swap ise A seçili olandı, B odaktaki komşu.</summary>
    public readonly struct CursorOutcome
    {
        public CursorOutcome(CursorAction action, GridPos a, GridPos b)
        {
            Action = action;
            A = a;
            B = b;
        }

        public CursorAction Action { get; }

        public GridPos A { get; }

        public GridPos B { get; }

        public static CursorOutcome None => new CursorOutcome(CursorAction.None, default(GridPos), default(GridPos));
    }

    /// <summary>
    /// Klavye odağı ve seçim modeli (saf C#). Ok tuşları odağı gezdirir (delikleri atlar, kenarda durur);
    /// Enter/Boşluk (<see cref="Activate"/>) odaktaki taşı seçer, seçili taşın komşusunda ise takası ister; Esc (<see cref="Cancel"/>) seçimi iptal eder.
    /// Aynı model fare/dokunuşla tıklayıp seçmeyi de taşır (<see cref="Select"/>).
    /// </summary>
    public sealed class BoardCursor
    {
        private readonly int rows;
        private readonly int columns;
        private readonly Func<GridPos, bool> isPlayable;
        private readonly Func<GridPos, bool> isSelectable;

        public BoardCursor(int rows, int columns, Func<GridPos, bool> isPlayable, Func<GridPos, bool> isSelectable)
        {
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            this.rows = rows;
            this.columns = columns;
            this.isPlayable = isPlayable ?? throw new ArgumentNullException(nameof(isPlayable));
            this.isSelectable = isSelectable ?? throw new ArgumentNullException(nameof(isSelectable));
            Focus = FirstPlayableNearCenter();
        }

        public GridPos Focus { get; private set; }

        public GridPos? Selected { get; private set; }

        /// <summary>Odağı bir yönde bir sonraki oynanabilir hücreye götürür; yoksa yerinde kalır. Hareket ettiyse true.</summary>
        public bool Move(int deltaRow, int deltaColumn)
        {
            if (deltaRow == 0 && deltaColumn == 0) return false;
            GridPos probe = Focus;
            while (true)
            {
                probe = probe.Offset(deltaRow, deltaColumn);
                if (probe.Row < 0 || probe.Row >= rows || probe.Column < 0 || probe.Column >= columns) return false;
                if (isPlayable(probe))
                {
                    Focus = probe;
                    return true;
                }
            }
        }

        /// <summary>Odağı doğrudan bir hücreye koyar (fare ile tıklandığında).</summary>
        public void FocusOn(GridPos cell)
        {
            if (cell.Row < 0 || cell.Row >= rows || cell.Column < 0 || cell.Column >= columns) return;
            if (isPlayable(cell)) Focus = cell;
        }

        /// <summary>Enter ya da Boşluk.</summary>
        public CursorOutcome Activate()
        {
            return Select(Focus);
        }

        /// <summary>Odaktaki (ya da tıklanan) hücreyi seçme/takas mantığına sokar.</summary>
        public CursorOutcome Select(GridPos cell)
        {
            Focus = isPlayable(cell) ? cell : Focus;
            if (!Selected.HasValue)
            {
                if (!isSelectable(cell)) return CursorOutcome.None;
                Selected = cell;
                return new CursorOutcome(CursorAction.Select, cell, cell);
            }

            GridPos from = Selected.Value;
            if (from == cell)
            {
                Selected = null;
                return new CursorOutcome(CursorAction.Deselect, from, cell);
            }

            if (from.IsAdjacentTo(cell))
            {
                Selected = null;
                return new CursorOutcome(CursorAction.Swap, from, cell);
            }

            if (!isSelectable(cell)) return CursorOutcome.None;
            Selected = cell;
            return new CursorOutcome(CursorAction.Select, cell, cell);
        }

        /// <summary>Esc: seçimi iptal eder. Bir seçim vardıysa true.</summary>
        public bool Cancel()
        {
            if (!Selected.HasValue) return false;
            Selected = null;
            return true;
        }

        /// <summary>Takas istendikten sonra seçim kalkar.</summary>
        public void ClearSelection()
        {
            Selected = null;
        }

        private GridPos FirstPlayableNearCenter()
        {
            GridPos center = new GridPos(rows / 2, columns / 2);
            if (isPlayable(center)) return center;
            for (int radius = 1; radius < Math.Max(rows, columns); radius++)
            {
                for (int r = center.Row - radius; r <= center.Row + radius; r++)
                {
                    for (int c = center.Column - radius; c <= center.Column + radius; c++)
                    {
                        GridPos p = new GridPos(r, c);
                        if (r >= 0 && r < rows && c >= 0 && c < columns && isPlayable(p)) return p;
                    }
                }
            }

            return center;
        }
    }
}
