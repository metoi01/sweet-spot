using System;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Goals
{
    /// <summary>Belirli engelden temizle: o türden yok olan her taş bir birimdir.</summary>
    public sealed class ClearBlockerGoal : IGoal
    {
        private int progress;

        /// <param name="pieceType">Engelin taş türü (PieceRegistry sırası).</param>
        public ClearBlockerGoal(int pieceType, int target)
        {
            if (pieceType < 0) throw new ArgumentOutOfRangeException(nameof(pieceType));
            if (target < 1) throw new ArgumentOutOfRangeException(nameof(target));
            PieceType = pieceType;
            Target = target;
        }

        public int PieceType { get; }

        public int Target { get; }

        public int Progress => progress;

        public int Remaining => progress >= Target ? 0 : Target - progress;

        public bool IsComplete => progress >= Target;

        public bool OnPieceDestroyed(in Piece piece, PieceDefinition definition)
        {
            if (piece.Type != PieceType) return false;
            progress++;
            return true;
        }

        public IGoal Clone()
        {
            ClearBlockerGoal copy = new ClearBlockerGoal(PieceType, Target);
            copy.progress = progress;
            return copy;
        }

        public IGoal CreateFresh()
        {
            return new ClearBlockerGoal(PieceType, Target);
        }
    }
}
