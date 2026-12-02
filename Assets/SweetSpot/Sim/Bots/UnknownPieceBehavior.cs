using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Sim.Bots
{
    /// <summary>
    /// "Bilinmeyen" taş: botun göremediği dolum taşının yerini tutar. Hiçbir şeyle eşleşmez, hiçbir hedefe sayılmaz,
    /// doğrudan vurulunca yok olur (renkli taş gibi), boosterlara ve komşu eşleşmelere karşı tepkisizdir.
    /// </summary>
    public sealed class UnknownPieceBehavior : IPieceBehavior
    {
        public bool CanMatch(in Piece piece)
        {
            return false;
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
