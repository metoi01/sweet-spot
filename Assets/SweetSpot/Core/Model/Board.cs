using System;

namespace SweetSpot.Core.Model
{
    /// <summary>
    /// Değişebilir ızgara. Oyun mantığı yalnız <c>GameSession</c> içinde tahtayı değiştirir;
    /// dışarıya <see cref="BoardSnapshot"/> verilir. Yeni tahta bütün hücreleri <see cref="Piece.Empty"/> olarak başlar.
    /// </summary>
    public sealed class Board
    {
        private readonly Piece[] cells;

        public Board(int width, int height)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            cells = new Piece[width * height];
            for (int i = 0; i < cells.Length; i++) cells[i] = Piece.Empty;
        }

        private Board(int width, int height, Piece[] source)
        {
            Width = width;
            Height = height;
            cells = (Piece[])source.Clone();
        }

        public int Width { get; }

        public int Height { get; }

        public bool InBounds(GridPos p)
        {
            return p.Row >= 0 && p.Row < Height && p.Column >= 0 && p.Column < Width;
        }

        public Piece Get(GridPos p)
        {
            return cells[IndexOf(p)];
        }

        public Piece Get(int row, int column)
        {
            return Get(new GridPos(row, column));
        }

        public void Set(GridPos p, Piece piece)
        {
            cells[IndexOf(p)] = piece;
        }

        public void Swap(GridPos a, GridPos b)
        {
            int ia = IndexOf(a);
            int ib = IndexOf(b);
            Piece tmp = cells[ia];
            cells[ia] = cells[ib];
            cells[ib] = tmp;
        }

        public Board Clone()
        {
            return new Board(Width, Height, cells);
        }

        public BoardSnapshot Snapshot()
        {
            return new BoardSnapshot(Width, Height, cells);
        }

        public static Board FromSnapshot(BoardSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            Board board = new Board(snapshot.Width, snapshot.Height);
            for (int r = 0; r < snapshot.Height; r++)
            {
                for (int c = 0; c < snapshot.Width; c++)
                {
                    board.Set(new GridPos(r, c), snapshot.Get(r, c));
                }
            }

            return board;
        }

        /// <summary>Satır-sütun sırasında doğrusal indeks (satır * genişlik + sütun).</summary>
        public int IndexOf(GridPos p)
        {
            if (!InBounds(p)) throw new ArgumentOutOfRangeException(nameof(p), p.ToString());
            return p.Row * Width + p.Column;
        }
    }
}
