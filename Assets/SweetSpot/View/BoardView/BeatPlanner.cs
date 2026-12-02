using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Çekirdeğin olay listesini oynatma vuruşlarına böler (saf C#). Kural: aynı (tür, kaskad adımı) çiftindeki ardışık
    /// olaylar tek vuruştur. Düşme ve dolum tek "Drop" vuruşudur (taşlar birlikte iner, dolum hemen arkadan gelir).
    /// Sıra korunur: vuruşları sırayla uygulamak olayları sırayla uygulamaktır (BoardReplay sözleşmesi).
    /// </summary>
    public static class BeatPlanner
    {
        public static List<Beat> Plan(IReadOnlyList<BoardEvent> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            List<Beat> beats = new List<Beat>();
            List<BoardEvent> current = null;
            BeatKind currentKind = BeatKind.Swap;
            int currentStep = -1;

            for (int i = 0; i < events.Count; i++)
            {
                BoardEvent e = events[i];
                BeatKind kind = KindOf(e);
                int step = e.CascadeStep;
                bool merge = current != null && kind == currentKind && step == currentStep && Mergeable(kind);
                if (!merge)
                {
                    if (current != null) beats.Add(new Beat(currentKind, currentStep, current));
                    current = new List<BoardEvent>();
                    currentKind = kind;
                    currentStep = step;
                }

                current.Add(e);
            }

            if (current != null) beats.Add(new Beat(currentKind, currentStep, current));
            return beats;
        }

        /// <summary>Bir olayın hangi vuruş türüne ait olduğu.</summary>
        public static BeatKind KindOf(BoardEvent e)
        {
            switch (e)
            {
                case SwapEvent _: return BeatKind.Swap;
                case SwapRejectedEvent _: return BeatKind.Reject;
                case MatchEvent _:
                case PieceDamagedEvent _:
                case PieceDestroyedEvent _:
                case BoosterCreatedEvent _:
                case BoosterActivatedEvent _:
                case GoalProgressEvent _:
                    return BeatKind.Clear;
                case FallEvent _:
                case SpawnEvent _:
                    return BeatKind.Drop;
                case ShuffleEvent _: return BeatKind.Shuffle;
                case ExtraMovesGrantedEvent _: return BeatKind.Granted;
                case RescueOfferedEvent _:
                case ContinueOfferedEvent _:
                    return BeatKind.Offer;
                case SessionEndedEvent _: return BeatKind.Ended;
                default:
                    throw new ArgumentException("oynatıcının tanımadığı olay türü: " + e.GetType().Name);
            }
        }

        // Takas, geçersiz takas, karıştırma ve sonuç olayları her biri kendi vuruşudur; yalnız Clear ve Drop gruplanır.
        private static bool Mergeable(BeatKind kind)
        {
            return kind == BeatKind.Clear || kind == BeatKind.Drop;
        }

        /// <summary>Kaskad derinliği: eşleşme ya da booster etkinleşmesi içeren farklı kaskad adımı sayısı (gerçek derinlik).</summary>
        public static int CascadeDepth(IReadOnlyList<BoardEvent> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            HashSet<int> steps = new HashSet<int>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is MatchEvent || events[i] is BoosterActivatedEvent) steps.Add(events[i].CascadeStep);
            }

            return steps.Count;
        }
    }
}
