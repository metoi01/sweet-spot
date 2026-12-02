using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Rules
{
    /// <summary>Bir taşın düşüşü: nereden nereye.</summary>
    public readonly struct FallMove
    {
        public readonly GridPos From;
        public readonly GridPos To;
        public readonly Piece Piece;

        public FallMove(GridPos from, GridPos to, Piece piece)
        {
            From = from;
            To = to;
            Piece = piece;
        }
    }

    /// <summary>
    /// Yerçekimi: düşen taşlar sütunlarında aşağı kayar. Delikler ve düşmeyen taşlar (engeller) sınırdır;
    /// taş, sınırın altına geçemez. Hareketler her sütunda alttan yukarı, sütunlar soldan sağa sıralıdır;
    /// böylece olaylar sırayla uygulanınca hedef hücre her zaman boştur.
    /// </summary>
    public static class GravityResolver
    {
        /// <summary>Tahtayı yerinde günceller ve yapılan hareketleri döner.</summary>
        public static IReadOnlyList<FallMove> Apply(Board board, PieceRegistry pieces)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            List<FallMove> moves = new List<FallMove>();
            for (int c = 0; c < board.Width; c++)
            {
                int write = board.Height - 1;
                for (int r = board.Height - 1; r >= 0; r--)
                {
                    Piece p = board.Get(r, c);
                    if (p.IsHole || (p.IsPiece && !pieces.Get(p.Type).FallsWithGravity))
                    {
                        write = r - 1;
                        continue;
                    }

                    if (p.IsEmpty) continue;
                    if (r != write)
                    {
                        board.Set(new GridPos(write, c), p);
                        board.Set(new GridPos(r, c), Piece.Empty);
                        moves.Add(new FallMove(new GridPos(r, c), new GridPos(write, c), p));
                    }

                    write--;
                }
            }

            return moves;
        }
    }
}
