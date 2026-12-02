namespace SweetSpot.Core.Goals
{
    /// <summary>Hedefin türü.</summary>
    public enum GoalKind
    {
        /// <summary>Belirli renkten taş topla (<c>goal: collect red 12</c>).</summary>
        CollectColor = 0,

        /// <summary>Belirli engeli temizle (<c>goal: clear box 6</c>).</summary>
        ClearBlocker = 1
    }

    /// <summary>
    /// Tek bir hedefin salt okunur özeti (HUD çipi için: ikon + sayı). Değişmez bir anlık görüntüdür; ilerlemeyi değiştirmez.
    /// </summary>
    public readonly struct GoalInfo
    {
        public GoalInfo(GoalKind kind, string pieceId, int target, int progress, int remaining)
        {
            Kind = kind;
            PieceId = pieceId;
            Target = target;
            Progress = progress;
            Remaining = remaining;
        }

        public GoalKind Kind { get; }

        /// <summary>Hedef satırındaki taş adı (<c>PieceDefinition.Id</c>; örn. "red", "box").</summary>
        public string PieceId { get; }

        /// <summary>Hedef miktarı, toplam birim (>= 1).</summary>
        public int Target { get; }

        /// <summary>Şimdiye dek sayılan miktar (Target'ı aşabilir).</summary>
        public int Progress { get; }

        /// <summary>Kalan birim: max(0, Target - Progress).</summary>
        public int Remaining { get; }
    }
}
