namespace SweetSpot.Core.Goals
{
    /// <summary>
    /// Hedef ilerlemesinin salt okunur görünümü: <c>GameSession.Goals</c> dışarıya bunu verir. İlerlemeyi yalnız oturum değiştirir
    /// (<see cref="GoalTracker"/>'ın değiştiren üyeleri internal'dır); okuyucu (HUD, bot, rapor) yalnız bu üyelere bakar.
    /// </summary>
    public interface IGoalProgress
    {
        /// <summary>Hedeflerin hedef miktarlarının toplamı (>= 1).</summary>
        int TotalUnits { get; }

        /// <summary>Hedeflerin kalan miktarlarının toplamı; 0 = hepsi tamam.</summary>
        int RemainingUnits { get; }

        /// <summary>Bütün hedefler tamam mı.</summary>
        bool IsComplete { get; }

        /// <summary>Hedeflerin o anki ilerlemeleri (sıra = hedef sırası); her çağrıda yeni bir kopya.</summary>
        int[] ProgressSnapshot();

        /// <summary>Hedef sayısı (>= 1).</summary>
        int GoalCount { get; }

        /// <summary>
        /// Hedefin türü, taş adı, miktarı ve güncel ilerlemesi (salt okunur anlık görüntü); seviye başında, hamle yapılmadan da doludur.
        /// Dışarıdaki dizin 0..GoalCount-1, değilse <see cref="System.ArgumentOutOfRangeException"/>.
        /// </summary>
        GoalInfo GetGoal(int index);
    }
}
