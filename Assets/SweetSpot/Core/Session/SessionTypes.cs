using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;

namespace SweetSpot.Core.Session
{
    /// <summary>Oturum durumu. OutOfMoves: hamle bitti, bekleyen bir telafi ya da devam teklifi yanıt bekliyor.</summary>
    public enum SessionState
    {
        Playing = 0,
        OutOfMoves = 1,
        Won = 2,
        Lost = 3
    }

    /// <summary>Bir çağrının sonucu: kabul edildi mi, sıralı olaylar ve çağrı sonrası durum.</summary>
    public sealed class MoveResult
    {
        public MoveResult(bool accepted, IReadOnlyList<BoardEvent> events, SessionState after)
        {
            Accepted = accepted;
            Events = events ?? throw new ArgumentNullException(nameof(events));
            After = after;
        }

        /// <summary>Takas geçerliydi ve hamle harcandı (ya da teklife yanıt işlendi).</summary>
        public bool Accepted { get; }

        public IReadOnlyList<BoardEvent> Events { get; }

        public SessionState After { get; }
    }

    /// <summary>
    /// Ücretli devam teklifi: <see cref="ExtraMoves"/> (seviyedeki <c>continue</c>) hamle. Hiçbir politika bunu kaldıramaz;
    /// deneme başına bir kez sunulur.
    /// </summary>
    public sealed class ContinueOffer
    {
        public ContinueOffer(int extraMoves)
        {
            if (extraMoves < 1) throw new ArgumentOutOfRangeException(nameof(extraMoves));
            ExtraMoves = extraMoves;
        }

        public int ExtraMoves { get; }
    }

    /// <summary>
    /// Oyuncunun önceki denemelerinden gelen, bu denemenin telafi bağlamını besleyen sayaçlar.
    /// Oturum bunları okur; güncellemek çağıranın (oyun döngüsü ya da simülasyon) işidir.
    /// </summary>
    public readonly struct AttemptHistory
    {
        public AttemptHistory(int attemptIndex, int consecutiveLossesOnLevel, int consecutiveLossesOverall,
            int freeRescuesInWindow, int nearMissLossesInWindow, int paidContinuesOnLevel)
        {
            if (attemptIndex < 0) throw new ArgumentOutOfRangeException(nameof(attemptIndex));
            if (consecutiveLossesOnLevel < 0) throw new ArgumentOutOfRangeException(nameof(consecutiveLossesOnLevel));
            if (consecutiveLossesOverall < 0) throw new ArgumentOutOfRangeException(nameof(consecutiveLossesOverall));
            if (freeRescuesInWindow < 0) throw new ArgumentOutOfRangeException(nameof(freeRescuesInWindow));
            if (nearMissLossesInWindow < 0) throw new ArgumentOutOfRangeException(nameof(nearMissLossesInWindow));
            if (paidContinuesOnLevel < 0) throw new ArgumentOutOfRangeException(nameof(paidContinuesOnLevel));
            AttemptIndex = attemptIndex;
            ConsecutiveLossesOnLevel = consecutiveLossesOnLevel;
            ConsecutiveLossesOverall = consecutiveLossesOverall;
            FreeRescuesInWindow = freeRescuesInWindow;
            NearMissLossesInWindow = nearMissLossesInWindow;
            PaidContinuesOnLevel = paidContinuesOnLevel;
        }

        /// <summary>İlk deneme: tüm sayaçlar sıfır.</summary>
        public static AttemptHistory First => new AttemptHistory(0, 0, 0, 0, 0, 0);

        public int AttemptIndex { get; }

        public int ConsecutiveLossesOnLevel { get; }

        public int ConsecutiveLossesOverall { get; }

        public int FreeRescuesInWindow { get; }

        public int NearMissLossesInWindow { get; }

        public int PaidContinuesOnLevel { get; }
    }
}
