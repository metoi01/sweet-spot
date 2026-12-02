using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Goals
{
    /// <summary>
    /// Oturumun hedeflerini toplar. Toplam ve kalan hedef birimi (TotalUnits, RemainingUnits) telafi bağlamının girdisidir:
    /// kalan = her hedefin kalanının toplamı; hedefler tamamlanınca 0.
    /// Değiştiren üyeler (<see cref="OnPieceDestroyed"/>) ve hedef nesnelerine erişim (dizinleyici) internal'dır: oturum dışarıya
    /// bu sınıfı değil, salt okunur <see cref="IGoalProgress"/> görünümünü verir.
    /// </summary>
    public sealed class GoalTracker
    {
        private readonly IGoal[] goals;

        public GoalTracker(IEnumerable<IGoal> goals)
        {
            if (goals == null) throw new ArgumentNullException(nameof(goals));
            List<IGoal> list = new List<IGoal>(goals);
            if (list.Count < 1) throw new ArgumentException("en az bir hedef gerekir", nameof(goals));
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null) throw new ArgumentException("hedef null olamaz", nameof(goals));
            }

            this.goals = list.ToArray();
        }

        public int Count => goals.Length;

        internal IGoal this[int index] => goals[index];

        /// <summary>Hedeflerin hedef miktarlarının toplamı (>= 1).</summary>
        public int TotalUnits
        {
            get
            {
                int total = 0;
                for (int i = 0; i < goals.Length; i++) total += goals[i].Target;
                return total;
            }
        }

        /// <summary>Hedeflerin kalan miktarlarının toplamı; 0 = hepsi tamam.</summary>
        public int RemainingUnits
        {
            get
            {
                int remaining = 0;
                for (int i = 0; i < goals.Length; i++) remaining += goals[i].Remaining;
                return remaining;
            }
        }

        public bool IsComplete
        {
            get
            {
                for (int i = 0; i < goals.Length; i++)
                {
                    if (!goals[i].IsComplete) return false;
                }

                return true;
            }
        }

        /// <summary>Yok olan taşı bütün hedeflere bildirir (yalnız oturum çağırır).</summary>
        internal void OnPieceDestroyed(in Piece piece, PieceDefinition definition)
        {
            for (int i = 0; i < goals.Length; i++) goals[i].OnPieceDestroyed(in piece, definition);
        }

        /// <summary>Hedeflerin o anki ilerlemeleri (sıra = hedef sırası).</summary>
        public int[] ProgressSnapshot()
        {
            int[] snapshot = new int[goals.Length];
            for (int i = 0; i < goals.Length; i++) snapshot[i] = goals[i].Progress;
            return snapshot;
        }

        public GoalTracker Clone()
        {
            IGoal[] copy = new IGoal[goals.Length];
            for (int i = 0; i < goals.Length; i++) copy[i] = goals[i].Clone();
            return new GoalTracker(copy);
        }
    }
}
