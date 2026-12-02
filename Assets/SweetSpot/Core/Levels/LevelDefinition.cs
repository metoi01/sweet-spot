using System;
using System.Collections.Generic;
using SweetSpot.Core.Goals;

namespace SweetSpot.Core.Levels
{
    /// <summary>Tasarımcının niyeti; ritim kuralı (ardışık iki zor seviye yok) için.</summary>
    public enum LevelTier
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    /// <summary>
    /// Seviye verisi (değişmez). Hücreler <see cref="RandomCell"/> (rastgele renk), <see cref="HoleCell"/> (delik)
    /// ya da sabit bir taş türü (PieceRegistry sırası) taşır. Hedefler şablondur; her oturum kendi kopyasını üretir.
    /// </summary>
    public sealed class LevelDefinition
    {
        public const int RandomCell = -1;
        public const int HoleCell = -2;

        public const int MinColors = 3;

        /// <summary>Açık Dolum: önizleme derinliği P için varsayılan (VARSAYIM) ve üst sınır.</summary>
        public const int DefaultPreview = 2;

        public const int MaxPreview = 5;

        private readonly int[] cells;
        private readonly IGoal[] goalTemplates;

        public LevelDefinition(string id, LevelTier tier, int moves, int continueMoves, int colors,
            int width, int height, IReadOnlyList<int> cells, IReadOnlyList<IGoal> goals)
            : this(id, tier, moves, continueMoves, colors, DefaultPreview, width, height, cells, goals)
        {
        }

        public LevelDefinition(string id, LevelTier tier, int moves, int continueMoves, int colors, int preview,
            int width, int height, IReadOnlyList<int> cells, IReadOnlyList<IGoal> goals)
        {
            if (preview < 0 || preview > MaxPreview) throw new ArgumentOutOfRangeException(nameof(preview));
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id boş olamaz", nameof(id));
            if (moves < 1) throw new ArgumentOutOfRangeException(nameof(moves));
            if (continueMoves < 0) throw new ArgumentOutOfRangeException(nameof(continueMoves));
            if (colors < MinColors) throw new ArgumentOutOfRangeException(nameof(colors));
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.Count != width * height) throw new ArgumentException("hücre sayısı genişlik * yükseklik olmalı", nameof(cells));
            if (goals == null) throw new ArgumentNullException(nameof(goals));
            if (goals.Count < 1) throw new ArgumentException("en az bir hedef gerekir", nameof(goals));

            Id = id;
            Tier = tier;
            Moves = moves;
            ContinueMoves = continueMoves;
            Colors = colors;
            Preview = preview;
            Width = width;
            Height = height;
            this.cells = new int[cells.Count];
            for (int i = 0; i < cells.Count; i++) this.cells[i] = cells[i];
            goalTemplates = new IGoal[goals.Count];
            for (int i = 0; i < goals.Count; i++) goalTemplates[i] = goals[i].CreateFresh();
        }

        public string Id { get; }

        public LevelTier Tier { get; }

        /// <summary>Seviyenin hamle sayısı (>= 1).</summary>
        public int Moves { get; }

        /// <summary>Ücretli devamın verdiği hamle sayısı N; 0 = devam sunulmaz.</summary>
        public int ContinueMoves { get; }

        /// <summary>Oyundaki renk sayısı; renkler PieceRegistry'deki ilk <c>Colors</c> renktir.</summary>
        public int Colors { get; }

        /// <summary>Açık Dolum: her sütunun üstünde gösterilecek sıradaki taş sayısı; 0 = mekanik kapalı (kontrol grubu).</summary>
        public int Preview { get; }

        public int Width { get; }

        public int Height { get; }

        public int GoalCount => goalTemplates.Length;

        /// <summary>Hücre içeriği: <see cref="RandomCell"/>, <see cref="HoleCell"/> ya da sabit taş türü.</summary>
        public int GetCell(int row, int column)
        {
            if (row < 0 || row >= Height) throw new ArgumentOutOfRangeException(nameof(row));
            if (column < 0 || column >= Width) throw new ArgumentOutOfRangeException(nameof(column));
            return cells[row * Width + column];
        }

        /// <summary>Oturum için ilerlemesi sıfır yeni hedef izleyicisi.</summary>
        public GoalTracker CreateGoalTracker()
        {
            IGoal[] fresh = new IGoal[goalTemplates.Length];
            for (int i = 0; i < fresh.Length; i++) fresh[i] = goalTemplates[i].CreateFresh();
            return new GoalTracker(fresh);
        }
    }
}
