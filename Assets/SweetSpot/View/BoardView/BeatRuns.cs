using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.View.Springs;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Bir tahta vuruşunun çalıştırıcısı: vuruşa katılan yaylar ve taşlar. Kapılar süre değil durumdur: "bırakıldı" = her yay yolunun
    /// istenen kesrini geçti; "yerleşti" = bütün yaylar (taşların ezilme yayları dahil) durdu.
    /// </summary>
    internal sealed class MotionRun : IBeatRun
    {
        private readonly List<MotionSpring> springs = new List<MotionSpring>();
        private readonly List<TileView> tiles = new List<TileView>();

        public void Add(MotionSpring spring)
        {
            springs.Add(spring);
        }

        /// <summary>Vuruşa katılan taş: "yerleşti" sayılması için taşın bütün yayları (ezilme dahil) durmuş olmalı.</summary>
        public void AddTile(TileView tile)
        {
            tiles.Add(tile);
        }

        public void Advance()
        {
        }

        public bool Released(float fraction)
        {
            for (int i = 0; i < springs.Count; i++)
            {
                if (!springs[i].AtRest && springs[i].Progress < fraction) return false;
            }

            return true;
        }

        public bool Settled
        {
            get
            {
                for (int i = 0; i < springs.Count; i++)
                {
                    if (!springs[i].AtRest) return false;
                }

                for (int i = 0; i < tiles.Count; i++)
                {
                    if (!tiles[i].Motion.AtRest) return false;
                }

                return true;
            }
        }
    }

    /// <summary>
    /// Seviye açılışı: sütunlar soldan sağa domino gibi düşer. Bir sütun, öncekinin en alt taşı yolunun
    /// <see cref="BoardPresenter.EntranceLead"/> kadarını gelince başlar (durum kapısı, süre değil). Yarıda tutmada hepsi hemen başlar.
    /// </summary>
    internal sealed class EntranceRun : IBeatRun
    {
        private readonly BoardPresenter board;
        private readonly bool[] started;
        private readonly MotionRun motion = new MotionRun();

        public EntranceRun(BoardPresenter board)
        {
            this.board = board;
            started = new bool[board.Columns];
        }

        public void Advance()
        {
            for (int c = 0; c < started.Length; c++)
            {
                if (started[c]) continue;
                if (c > 0 && ColumnProgress(c - 1) < BoardPresenter.EntranceLead) break;
                started[c] = true;
                StartColumn(c);
            }
        }

        public void StartAll()
        {
            for (int c = 0; c < started.Length; c++)
            {
                if (started[c]) continue;
                started[c] = true;
                StartColumn(c);
            }
        }

        public bool Released(float fraction)
        {
            return AllStarted() && motion.Released(fraction);
        }

        public bool Settled => AllStarted() && motion.Settled;

        private bool AllStarted()
        {
            for (int c = 0; c < started.Length; c++)
            {
                if (!started[c]) return false;
            }

            return true;
        }

        private void StartColumn(int c)
        {
            for (int r = 0; r < board.Rows; r++)
            {
                TileView tile = board.TileAt(new GridPos(r, c));
                if (tile == null) continue;
                tile.MoveTo(c, r, FeelWords.Fall);
                tile.GrowTo(1f, 1f, FeelWords.Swap);
                motion.Add(tile.Motion.Y);
                motion.AddTile(tile);
            }

            List<TileView> strip = board.Strip(c);
            for (int i = 0; i < strip.Count; i++)
            {
                strip[i].GrowTo(BoardGeometry.StripTileScale, BoardGeometry.StripTileAlpha, FeelWords.Panel);
            }
        }

        private float ColumnProgress(int c)
        {
            for (int r = board.Rows - 1; r >= 0; r--)
            {
                TileView tile = board.TileAt(new GridPos(r, c));
                if (tile != null) return tile.Motion.Y.Progress;
            }

            return 1f;
        }
    }
}
