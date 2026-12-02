using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Açık Dolum önizlemesinin bir hamle boyunca nasıl kaydığı (saf C#). Bir sütunun o hamlede tükettiği taşların türleri
    /// (olaylardan, sırayla) ve hamle sonundaki önizleme bilindiği için, her ara andaki önizleme şu dizinin bir penceresidir:
    /// <c>tamDizi = tüketilenler ++ sonÖnizleme</c>; m taş tüketildiğinde önizleme <c>tamDizi[m .. m+derinlik-1]</c>.
    /// Oyuncu hamlesi dolum dizisini değiştirmez; yalnız kaç taşın tüketildiğini belirler (tasarım belgesi §2).
    /// </summary>
    public sealed class PreviewTimeline
    {
        private readonly int depth;
        private readonly List<int>[] full;

        private PreviewTimeline(int columns, int depth)
        {
            this.depth = depth;
            full = new List<int>[columns];
            for (int c = 0; c < columns; c++) full[c] = new List<int>();
        }

        public int Columns => full.Length;

        public int Depth => depth;

        /// <summary>Hamlenin olaylarından ve hamle sonundaki önizlemeden zaman çizelgesi kurar.</summary>
        /// <param name="finalPreview">Sütun başına, hamle bittikten sonraki önizleme (GameSession.GetPreview).</param>
        public static PreviewTimeline Build(int columns, int depth, IReadOnlyList<BoardEvent> events,
            Func<int, IReadOnlyList<int>> finalPreview)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            if (finalPreview == null) throw new ArgumentNullException(nameof(finalPreview));
            PreviewTimeline timeline = new PreviewTimeline(columns, depth);
            for (int i = 0; i < events.Count; i++)
            {
                SpawnEvent spawn = events[i] as SpawnEvent;
                if (spawn != null) timeline.full[spawn.Column].Add(spawn.Piece.Type);
            }

            for (int c = 0; c < columns; c++)
            {
                IReadOnlyList<int> tail = finalPreview(c);
                for (int k = 0; k < tail.Count && k < depth; k++) timeline.full[c].Add(tail[k]);
            }

            return timeline;
        }

        /// <summary>Sütundan bu hamlede toplam kaç taş tüketildi.</summary>
        public int TotalConsumed(int column)
        {
            return Math.Max(0, full[column].Count - depth);
        }

        /// <summary>Sütundan <paramref name="consumed"/> taş tüketildiğinde görünen önizleme (en çok derinlik kadar).</summary>
        public List<int> PreviewAfter(int column, int consumed)
        {
            List<int> result = new List<int>(depth);
            List<int> source = full[column];
            for (int k = 0; k < depth; k++)
            {
                int index = consumed + k;
                if (index >= 0 && index < source.Count) result.Add(source[index]);
            }

            return result;
        }
    }
}
