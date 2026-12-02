using System;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Goals
{
    /// <summary>Belirli renkten taş topla: o renkteki yok olan her taş bir birimdir.</summary>
    public sealed class CollectColorGoal : IGoal
    {
        private int progress;

        public CollectColorGoal(int colorId, int target)
        {
            if (colorId < 0) throw new ArgumentOutOfRangeException(nameof(colorId));
            if (target < 1) throw new ArgumentOutOfRangeException(nameof(target));
            ColorId = colorId;
            Target = target;
        }

        public int ColorId { get; }

        public int Target { get; }

        public int Progress => progress;

        public int Remaining => progress >= Target ? 0 : Target - progress;

        public bool IsComplete => progress >= Target;

        public bool OnPieceDestroyed(in Piece piece, PieceDefinition definition)
        {
            if (definition.ColorId != ColorId) return false;
            progress++;
            return true;
        }

        public IGoal Clone()
        {
            CollectColorGoal copy = new CollectColorGoal(ColorId, Target);
            copy.progress = progress;
            return copy;
        }

        public IGoal CreateFresh()
        {
            return new CollectColorGoal(ColorId, Target);
        }
    }
}
