using System;
using System.Collections.Generic;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Levels;

namespace SweetSpot.Sim.Runner
{
    /// <summary>Seviyenin deney için türetilmiş kopyaları.</summary>
    public static class LevelVariants
    {
        /// <summary>
        /// Aynı seviye, yalnız Açık Dolum derinliği (preview) değiştirilmiş. Derinlik zaten aynıysa seviyenin kendisi döner.
        /// Tahta, hedefler, hamle ve devam sayısı aynıdır; dolum dizisi tohumdan geldiği için de aynıdır:
        /// önizleme yalnız oyuncunun (botun) ne gördüğünü değiştirir (eşli karşılaştırma).
        /// </summary>
        public static LevelDefinition WithPreview(LevelDefinition level, int preview)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            if (level.Preview == preview) return level;
            List<int> cells = new List<int>(level.Width * level.Height);
            for (int r = 0; r < level.Height; r++)
            {
                for (int c = 0; c < level.Width; c++) cells.Add(level.GetCell(r, c));
            }

            GoalTracker tracker = level.CreateGoalTracker();
            List<IGoal> goals = new List<IGoal>(tracker.Count);
            for (int i = 0; i < tracker.Count; i++) goals.Add(tracker[i]);
            return new LevelDefinition(level.Id, level.Tier, level.Moves, level.ContinueMoves, level.Colors, preview,
                level.Width, level.Height, cells, goals);
        }
    }
}
