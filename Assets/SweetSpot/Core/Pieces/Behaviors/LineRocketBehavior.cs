using SweetSpot.Core.Model;

namespace SweetSpot.Core.Pieces.Behaviors
{
    /// <summary>
    /// Çizgi roketi: etkinleşince kendi satırını (yatay) ya da sütununu (dikey) boydan boya işaretler.
    /// Eşleşmez; takasla ya da başka bir booster'ın vurmasıyla etkinleşir.
    /// </summary>
    public sealed class LineRocketBehavior : IPieceBehavior
    {
        private readonly bool horizontal;

        public LineRocketBehavior(bool horizontal)
        {
            this.horizontal = horizontal;
        }

        public bool Horizontal => horizontal;

        public bool CanMatch(in Piece piece)
        {
            return false;
        }

        public bool IsBooster => true;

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
            if (horizontal)
            {
                for (int c = 0; c < ops.Width; c++) ops.MarkHit(new GridPos(at.Row, c));
            }
            else
            {
                for (int r = 0; r < ops.Height; r++) ops.MarkHit(new GridPos(r, at.Column));
            }
        }
    }
}
