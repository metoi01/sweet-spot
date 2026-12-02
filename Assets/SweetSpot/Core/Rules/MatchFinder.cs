using System;
using System.Collections.Generic;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Rules
{
    /// <summary>
    /// Tahtadaki eşleşmeleri bulur: aynı renkteki en az 3 taşlık yatay ya da dikey sıralar.
    /// Kesişen sıralar tek bir <see cref="MatchShape.LOrT"/> grubunda birleşir. Saf işlev: tahtayı değiştirmez.
    /// Gruplar ve hücreler satır-sütun sırasındadır (determinizm).
    /// </summary>
    public static class MatchFinder
    {
        public const int MinRunLength = 3;

        private struct Run
        {
            public int Start;
            public int Length;
            public int Step;
            public bool Horizontal;
        }

        public static IReadOnlyList<MatchGroup> Find(Board board, PieceRegistry pieces)
        {
            return FindCore(board, pieces, false, default(GridPos), default(GridPos));
        }

        /// <summary>Oyuncunun takas ettiği iki hücre bilinirken; gruplar takas hücresini taşır.</summary>
        public static IReadOnlyList<MatchGroup> Find(Board board, PieceRegistry pieces, GridPos swapA, GridPos swapB)
        {
            return FindCore(board, pieces, true, swapA, swapB);
        }

        /// <summary>Hücrenin eşleşme rengi; eşleşemiyorsa (boş, delik, engel, booster) ya da sınır dışıysa -1.</summary>
        public static int MatchColorAt(Board board, PieceRegistry pieces, GridPos p)
        {
            if (!board.InBounds(p)) return -1;
            Piece piece = board.Get(p);
            if (!piece.IsPiece) return -1;
            if (!pieces.BehaviorOf(piece.Type).CanMatch(in piece)) return -1;
            return pieces.Get(piece.Type).ColorId;
        }

        /// <summary>
        /// Hücreden geçen yatay ya da dikey sıra en az 3 mü (yerel kontrol; takas doğrulaması için hızlıdır).
        /// </summary>
        public static bool CreatesMatchAt(Board board, PieceRegistry pieces, GridPos p)
        {
            int color = MatchColorAt(board, pieces, p);
            if (color < 0) return false;
            int horizontal = 1 + CountDirection(board, pieces, p, 0, 1, color) + CountDirection(board, pieces, p, 0, -1, color);
            if (horizontal >= MinRunLength) return true;
            int vertical = 1 + CountDirection(board, pieces, p, 1, 0, color) + CountDirection(board, pieces, p, -1, 0, color);
            return vertical >= MinRunLength;
        }

        private static int CountDirection(Board board, PieceRegistry pieces, GridPos from, int dRow, int dCol, int color)
        {
            int count = 0;
            GridPos cursor = from.Offset(dRow, dCol);
            while (MatchColorAt(board, pieces, cursor) == color)
            {
                count++;
                cursor = cursor.Offset(dRow, dCol);
            }

            return count;
        }

        private static IReadOnlyList<MatchGroup> FindCore(Board board, PieceRegistry pieces, bool hasSwap, GridPos swapA, GridPos swapB)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            int w = board.Width;
            int h = board.Height;
            int[] color = new int[w * h];
            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++) color[r * w + c] = MatchColorAt(board, pieces, new GridPos(r, c));
            }

            List<Run> runs = new List<Run>();
            for (int r = 0; r < h; r++)
            {
                int c = 0;
                while (c < w)
                {
                    int col = color[r * w + c];
                    if (col < 0)
                    {
                        c++;
                        continue;
                    }

                    int start = c;
                    while (c < w && color[r * w + c] == col) c++;
                    if (c - start >= MinRunLength) runs.Add(new Run { Start = r * w + start, Length = c - start, Step = 1, Horizontal = true });
                }
            }

            for (int c = 0; c < w; c++)
            {
                int r = 0;
                while (r < h)
                {
                    int col = color[r * w + c];
                    if (col < 0)
                    {
                        r++;
                        continue;
                    }

                    int start = r;
                    while (r < h && color[r * w + c] == col) r++;
                    if (r - start >= MinRunLength) runs.Add(new Run { Start = start * w + c, Length = r - start, Step = w, Horizontal = false });
                }
            }

            int[] parent = new int[runs.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int[] owner = new int[w * h];
            for (int i = 0; i < owner.Length; i++) owner[i] = -1;
            for (int i = 0; i < runs.Count; i++)
            {
                for (int k = 0; k < runs[i].Length; k++)
                {
                    int cell = runs[i].Start + k * runs[i].Step;
                    if (owner[cell] < 0) owner[cell] = i;
                    else Union(parent, i, owner[cell]);
                }
            }

            int[] groupOfRoot = new int[runs.Count];
            for (int i = 0; i < groupOfRoot.Length; i++) groupOfRoot[i] = -1;
            List<List<int>> runsOfGroup = new List<List<int>>();
            for (int i = 0; i < runs.Count; i++)
            {
                int root = Root(parent, i);
                if (groupOfRoot[root] < 0)
                {
                    groupOfRoot[root] = runsOfGroup.Count;
                    runsOfGroup.Add(new List<int>());
                }

                runsOfGroup[groupOfRoot[root]].Add(i);
            }

            List<KeyValuePair<int, MatchGroup>> built = new List<KeyValuePair<int, MatchGroup>>();
            bool[] seen = new bool[w * h];
            for (int g = 0; g < runsOfGroup.Count; g++)
            {
                List<int> members = runsOfGroup[g];
                List<int> cellIndexes = new List<int>();
                int longest = 0;
                for (int m = 0; m < members.Count; m++)
                {
                    Run run = runs[members[m]];
                    if (run.Length > longest) longest = run.Length;
                    for (int k = 0; k < run.Length; k++)
                    {
                        int cell = run.Start + k * run.Step;
                        if (!seen[cell])
                        {
                            seen[cell] = true;
                            cellIndexes.Add(cell);
                        }
                    }
                }

                cellIndexes.Sort();
                for (int k = 0; k < cellIndexes.Count; k++) seen[cellIndexes[k]] = false;

                List<GridPos> cells = new List<GridPos>(cellIndexes.Count);
                for (int k = 0; k < cellIndexes.Count; k++) cells.Add(new GridPos(cellIndexes[k] / w, cellIndexes[k] % w));

                bool single = members.Count == 1;
                MatchShape shape = single ? MatchShape.Line : MatchShape.LOrT;
                MatchDirection direction = single
                    ? (runs[members[0]].Horizontal ? MatchDirection.Horizontal : MatchDirection.Vertical)
                    : MatchDirection.Both;

                bool hasSwapCell = false;
                GridPos swapCell = default(GridPos);
                if (hasSwap)
                {
                    if (cells.Contains(swapA))
                    {
                        hasSwapCell = true;
                        swapCell = swapA;
                    }
                    else if (cells.Contains(swapB))
                    {
                        hasSwapCell = true;
                        swapCell = swapB;
                    }
                }

                int groupColor = color[cellIndexes[0]];
                built.Add(new KeyValuePair<int, MatchGroup>(cellIndexes[0],
                    new MatchGroup(cells, groupColor, shape, direction, longest, hasSwapCell, swapCell)));
            }

            built.Sort((x, y) => x.Key.CompareTo(y.Key));
            List<MatchGroup> result = new List<MatchGroup>(built.Count);
            for (int i = 0; i < built.Count; i++) result.Add(built[i].Value);
            return result;
        }

        private static int Root(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Root(parent, a);
            int rb = Root(parent, b);
            if (ra != rb) parent[rb] = ra;
        }
    }
}
