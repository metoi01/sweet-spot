using SweetSpot.Core.Model;

namespace SweetSpot.Core.Pieces.Behaviors
{
    /// <summary>Renkli taş: eşleşir, doğrudan vurulunca yok olur, komşu eşleşmeden etkilenmez.</summary>
    public sealed class ColorBehavior : IPieceBehavior
    {
        public bool CanMatch(in Piece piece)
        {
            return true;
        }

        public bool IsBooster => false;

        public HitResult OnAdjacentMatch(ref Piece piece)
        {
            return HitResult.None;
        }

        public HitResult OnDirectHit(ref Piece piece)
        {
            return HitResult.Destroyed;
        }

        public void OnActivated(IBoardOps ops, GridPos at)
        {
        }
    }
}
