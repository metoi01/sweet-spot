using SweetSpot.Core.Model;

namespace SweetSpot.Core.Pieces.Behaviors
{
    /// <summary>
    /// Engel (kutu): eşleşmez; yanındaki eşleşmeden ve doğrudan vuruştan birer can kaybeder, can 0 olunca yok olur.
    /// </summary>
    public sealed class BlockerBehavior : IPieceBehavior
    {
        public bool CanMatch(in Piece piece)
        {
            return false;
        }

        public bool IsBooster => false;

        public HitResult OnAdjacentMatch(ref Piece piece)
        {
            return Damage(ref piece);
        }

        public HitResult OnDirectHit(ref Piece piece)
        {
            return Damage(ref piece);
        }

        public void OnActivated(IBoardOps ops, GridPos at)
        {
        }

        private static HitResult Damage(ref Piece piece)
        {
            piece = piece.WithHp(piece.Hp - 1);
            return piece.Hp <= 0 ? HitResult.Destroyed : HitResult.Damaged;
        }
    }
}
