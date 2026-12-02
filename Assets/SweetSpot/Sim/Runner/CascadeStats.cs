using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;

namespace SweetSpot.Sim.Runner
{
    /// <summary>
    /// Bir hamlenin olay listesinden kutlama metrikleri.
    /// Zincirleme derinliği = 1 + en yüksek <see cref="BoardEvent.CascadeStep"/> (yalnız <see cref="MatchEvent"/> ve
    /// <see cref="BoosterActivatedEvent"/>'ten): 1 = yalnız oyuncunun hamlesinin doğrudan sonucu, 2 ve üstü = zincirleme;
    /// hamlede eşleşme ya da booster yoksa 0.
    /// </summary>
    public static class CascadeStats
    {
        public static int Depth(IReadOnlyList<BoardEvent> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            int depth = 0;
            for (int i = 0; i < events.Count; i++)
            {
                BoardEvent e = events[i];
                if (!(e is MatchEvent) && !(e is BoosterActivatedEvent)) continue;
                if (e.CascadeStep + 1 > depth) depth = e.CascadeStep + 1;
            }

            return depth;
        }

        public static int BoostersActivated(IReadOnlyList<BoardEvent> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            int count = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is BoosterActivatedEvent) count++;
            }

            return count;
        }
    }
}
