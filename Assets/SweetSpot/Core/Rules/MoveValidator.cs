using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Rules
{
    /// <summary>İki komşu hücrenin takası. Numaralandırmada A, B'den önce gelir (B sağ ya da alt komşu).</summary>
    public readonly struct SwapMove
    {
        public readonly GridPos A;
        public readonly GridPos B;

        public SwapMove(GridPos a, GridPos b)
        {
            A = a;
            B = b;
        }
    }

    /// <summary>
    /// Geçerli hamle: iki komşu, takas edilebilir taş; takas ya bir eşleşme doğurur ya da taşlardan biri booster'dır.
    /// <para>
    /// İş parçacığı güvenli DEĞİLDİR: <see cref="IsValidMove"/> ve onu çağıran <see cref="FindValidMoves"/> ile
    /// <see cref="HasValidMove"/>, okuma gibi görünse de verilen tahtayı geçici olarak takaslar (<c>board.Swap</c>) ve geri alır.
    /// Aynı <see cref="Board"/> üzerinde eşzamanlı çağrı ya da çağrı sürerken tahtayı okuyan başka bir iş parçacığı ara durumu görür.
    /// Çağıran tahtanın başka bir iş parçacığıyla paylaşılmadığını bilir (oturum tahtasını yalnız kendi hamle akışında kullanır).
    /// Çözüm olarak kopya üzerinde çalışılmadı: kopya çağrı başına tahta kopyalamak demektir ve mevcut hız (paket a ölçümü: yaklaşık 0,118 ms/çağrı)
    /// bozulur; geri alma testle sınanır (tahta çağrı sonrasında birebir aynıdır).
    /// </para>
    /// <para>Yerel eşleşme kontrolü, tahtanın yerleşik (hazır eşleşmesiz) olduğu varsayımına dayanır.</para>
    /// </summary>
    public static class MoveValidator
    {
        public static bool IsValidMove(Board board, PieceRegistry pieces, GridPos a, GridPos b)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            if (!board.InBounds(a) || !board.InBounds(b) || !a.IsAdjacentTo(b)) return false;
            Piece pa = board.Get(a);
            Piece pb = board.Get(b);
            if (!pa.IsPiece || !pb.IsPiece) return false;
            if (!pieces.Get(pa.Type).Swappable || !pieces.Get(pb.Type).Swappable) return false;
            if (pieces.BehaviorOf(pa.Type).IsBooster || pieces.BehaviorOf(pb.Type).IsBooster) return true;

            board.Swap(a, b);
            bool creates = MatchFinder.CreatesMatchAt(board, pieces, a) || MatchFinder.CreatesMatchAt(board, pieces, b);
            board.Swap(a, b);
            return creates;
        }

        /// <summary>Bütün geçerli hamleler, satır-sütun sırasında (önce sağ komşu, sonra alt komşu).</summary>
        public static List<SwapMove> FindValidMoves(Board board, PieceRegistry pieces)
        {
            List<SwapMove> moves = new List<SwapMove>();
            for (int r = 0; r < board.Height; r++)
            {
                for (int c = 0; c < board.Width; c++)
                {
                    GridPos a = new GridPos(r, c);
                    GridPos right = new GridPos(r, c + 1);
                    GridPos down = new GridPos(r + 1, c);
                    if (IsValidMove(board, pieces, a, right)) moves.Add(new SwapMove(a, right));
                    if (IsValidMove(board, pieces, a, down)) moves.Add(new SwapMove(a, down));
                }
            }

            return moves;
        }

        public static bool HasValidMove(Board board, PieceRegistry pieces)
        {
            for (int r = 0; r < board.Height; r++)
            {
                for (int c = 0; c < board.Width; c++)
                {
                    GridPos a = new GridPos(r, c);
                    if (IsValidMove(board, pieces, a, new GridPos(r, c + 1))) return true;
                    if (IsValidMove(board, pieces, a, new GridPos(r + 1, c))) return true;
                }
            }

            return false;
        }
    }
}
