using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;

namespace SweetSpot.Core.Rules
{
    /// <summary>Karıştırmada bir taşın yer değiştirmesi (From konumundaki taş To konumuna geçti).</summary>
    public readonly struct ShuffleMove
    {
        public readonly GridPos From;
        public readonly GridPos To;

        public ShuffleMove(GridPos from, GridPos to)
        {
            From = from;
            To = to;
        }
    }

    /// <summary>
    /// Hamle kalmayınca deterministik karıştırma (<see cref="RngStream.Shuffle"/> akışı). Yalnız düşen ve takas edilebilen
    /// taşlar yer değiştirir; engeller ve delikler yerinde kalır. Sonuç hazır eşleşmesizdir ve en az bir geçerli hamle içerir.
    /// </summary>
    public static class Shuffler
    {
        public const int MaxAttempts = 1000;

        /// <summary>Tahtayı yerinde karıştırır; kaç taşın nereye gittiğini döner. Çözüm bulunamazsa <see cref="InvalidOperationException"/>.</summary>
        public static IReadOnlyList<ShuffleMove> Shuffle(Board board, PieceRegistry pieces, long seed, int shuffleIndex)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            if (shuffleIndex < 0) throw new ArgumentOutOfRangeException(nameof(shuffleIndex));

            List<GridPos> positions = new List<GridPos>();
            for (int r = 0; r < board.Height; r++)
            {
                for (int c = 0; c < board.Width; c++)
                {
                    Piece p = board.Get(r, c);
                    if (!p.IsPiece) continue;
                    PieceDefinition def = pieces.Get(p.Type);
                    if (def.FallsWithGravity && def.Swappable) positions.Add(new GridPos(r, c));
                }
            }

            int n = positions.Count;
            if (n < 2) throw new InvalidOperationException("karıştırılacak yeterli taş yok");
            Piece[] original = new Piece[n];
            for (int i = 0; i < n; i++) original[i] = board.Get(positions[i]);

            Board work = board.Clone();
            int[] perm = new int[n];
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                for (int i = 0; i < n; i++) perm[i] = i;
                ulong a = (ulong)shuffleIndex * (ulong)MaxAttempts + (ulong)attempt;
                for (int i = n - 1; i >= 1; i--)
                {
                    int j = CounterRng.Range(CounterRng.Hash(seed, RngStream.Shuffle, a, (ulong)i), i + 1);
                    int tmp = perm[i];
                    perm[i] = perm[j];
                    perm[j] = tmp;
                }

                for (int k = 0; k < n; k++) work.Set(positions[k], original[perm[k]]);
                if (MatchFinder.Find(work, pieces).Count != 0) continue;
                if (!MoveValidator.HasValidMove(work, pieces)) continue;

                List<ShuffleMove> moves = new List<ShuffleMove>();
                for (int k = 0; k < n; k++)
                {
                    board.Set(positions[k], original[perm[k]]);
                    if (perm[k] != k) moves.Add(new ShuffleMove(positions[perm[k]], positions[k]));
                }

                return moves;
            }

            throw new InvalidOperationException("karıştırma " + MaxAttempts + " denemede geçerli bir tahta üretemedi");
        }
    }
}
