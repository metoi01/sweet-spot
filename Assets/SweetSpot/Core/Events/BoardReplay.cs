using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;

namespace SweetSpot.Core.Events
{
    /// <summary>
    /// Olay sözleşmesinin uygulayıcısı: olayları sırayla tahtaya uygular. Başlangıç tahtasından başlayıp
    /// bir hamlenin (ya da birçok hamlenin) olaylarını uygulamak, çekirdeğin son tahtasını verir.
    /// Bilgi olayları (eşleşme, etkinleşme, hedef, teklif, bitiş) tahtayı değiştirmez.
    /// </summary>
    public static class BoardReplay
    {
        public static void Apply(Board board, IEnumerable<BoardEvent> events)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            if (events == null) throw new ArgumentNullException(nameof(events));
            foreach (BoardEvent e in events) Apply(board, e);
        }

        public static void Apply(Board board, BoardEvent e)
        {
            switch (e)
            {
                case SwapEvent swap:
                    board.Swap(swap.A, swap.B);
                    break;
                case PieceDamagedEvent damaged:
                    board.Set(damaged.At, damaged.After);
                    break;
                case PieceDestroyedEvent destroyed:
                    board.Set(destroyed.At, Piece.Empty);
                    break;
                case BoosterCreatedEvent created:
                    board.Set(created.At, created.Piece);
                    break;
                case FallEvent fall:
                    board.Set(fall.To, board.Get(fall.From));
                    board.Set(fall.From, Piece.Empty);
                    break;
                case SpawnEvent spawn:
                    board.Set(new GridPos(spawn.Row, spawn.Column), spawn.Piece);
                    break;
                case ShuffleEvent shuffle:
                    ApplyShuffle(board, shuffle);
                    break;
            }
        }

        private static void ApplyShuffle(Board board, ShuffleEvent shuffle)
        {
            IReadOnlyList<ShuffleMove> moves = shuffle.Moves;
            Piece[] pieces = new Piece[moves.Count];
            for (int i = 0; i < moves.Count; i++) pieces[i] = board.Get(moves[i].From);
            for (int i = 0; i < moves.Count; i++) board.Set(moves[i].To, pieces[i]);
        }
    }
}
