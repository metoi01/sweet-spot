using System;
using System.Collections.Generic;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Core.Events
{
    /// <summary>
    /// Hamle sonucunda oluşan olayların tabanı. Sözleşme: olaylar başlangıç anlık görüntüsüne sırayla uygulanınca
    /// çekirdeğin son tahtası çıkar (<see cref="BoardReplay"/>). Görünüm listeyi oynatır.
    /// </summary>
    public abstract class BoardEvent
    {
        protected BoardEvent(int cascadeStep)
        {
            CascadeStep = cascadeStep;
        }

        /// <summary>Hamle içindeki kaskad adımı; takas ve ilk eşleşme 0'dır, her zincirleme dolum sonrası 1 artar.</summary>
        public int CascadeStep { get; }
    }

    /// <summary>Geçerli takas yapıldı (tahtada a ile b yer değiştirir).</summary>
    public sealed class SwapEvent : BoardEvent
    {
        public SwapEvent(GridPos a, GridPos b) : base(0)
        {
            A = a;
            B = b;
        }

        public GridPos A { get; }

        public GridPos B { get; }
    }

    /// <summary>Takas geçersiz: hamle harcanmadı, tahta değişmedi.</summary>
    public sealed class SwapRejectedEvent : BoardEvent
    {
        public SwapRejectedEvent(GridPos a, GridPos b) : base(0)
        {
            A = a;
            B = b;
        }

        public GridPos A { get; }

        public GridPos B { get; }
    }

    /// <summary>Bir eşleşme grubu bulundu (bilgi; tahtayı değiştiren olaylar ardından gelir).</summary>
    public sealed class MatchEvent : BoardEvent
    {
        public MatchEvent(int cascadeStep, MatchGroup group) : base(cascadeStep)
        {
            Group = group ?? throw new ArgumentNullException(nameof(group));
        }

        public MatchGroup Group { get; }
    }

    /// <summary>Taş hasar aldı ama kaldı; <see cref="After"/> güncel can ile taşın yeni hâlidir.</summary>
    public sealed class PieceDamagedEvent : BoardEvent
    {
        public PieceDamagedEvent(int cascadeStep, GridPos at, Piece after) : base(cascadeStep)
        {
            At = at;
            After = after;
        }

        public GridPos At { get; }

        public Piece After { get; }
    }

    /// <summary>Taş yok oldu (hücre boşalır); <see cref="Piece"/> yok olmadan önceki hâlidir.</summary>
    public sealed class PieceDestroyedEvent : BoardEvent
    {
        public PieceDestroyedEvent(int cascadeStep, GridPos at, Piece piece) : base(cascadeStep)
        {
            At = at;
            Piece = piece;
        }

        public GridPos At { get; }

        public Piece Piece { get; }
    }

    /// <summary>Hücrede yeni bir booster doğdu (hücreyi bu taş doldurur).</summary>
    public sealed class BoosterCreatedEvent : BoardEvent
    {
        public BoosterCreatedEvent(int cascadeStep, GridPos at, Piece piece) : base(cascadeStep)
        {
            At = at;
            Piece = piece;
        }

        public GridPos At { get; }

        public Piece Piece { get; }
    }

    /// <summary>Booster etkinleşti (bilgi; taşın kendisi ardından <see cref="PieceDestroyedEvent"/> ile tüketilir).</summary>
    public sealed class BoosterActivatedEvent : BoardEvent
    {
        public BoosterActivatedEvent(int cascadeStep, GridPos at, Piece piece) : base(cascadeStep)
        {
            At = at;
            Piece = piece;
        }

        public GridPos At { get; }

        public Piece Piece { get; }
    }

    /// <summary>Taş düştü: From hücresinden To hücresine.</summary>
    public sealed class FallEvent : BoardEvent
    {
        public FallEvent(int cascadeStep, GridPos from, GridPos to, Piece piece) : base(cascadeStep)
        {
            From = from;
            To = to;
            Piece = piece;
        }

        public GridPos From { get; }

        public GridPos To { get; }

        public Piece Piece { get; }
    }

    /// <summary>Sütunun dolum kuyruğundan taş geldi: sütun, kuyruk sırası, hedef satır ve taş.</summary>
    public sealed class SpawnEvent : BoardEvent
    {
        public SpawnEvent(int cascadeStep, int column, int queueIndex, int row, Piece piece) : base(cascadeStep)
        {
            Column = column;
            QueueIndex = queueIndex;
            Row = row;
            Piece = piece;
        }

        public int Column { get; }

        /// <summary>Taşın sütunun dolum dizisindeki sırası (0'dan); yalnız (tohum, sütun, sıra)'ya bağlıdır.</summary>
        public int QueueIndex { get; }

        public int Row { get; }

        public Piece Piece { get; }

        public int PieceType => Piece.Type;
    }

    /// <summary>Hamle kalmadığı için tahta karıştırıldı.</summary>
    public sealed class ShuffleEvent : BoardEvent
    {
        private readonly ShuffleMove[] moves;

        public ShuffleEvent(int cascadeStep, IReadOnlyList<ShuffleMove> moves) : base(cascadeStep)
        {
            if (moves == null) throw new ArgumentNullException(nameof(moves));
            this.moves = new ShuffleMove[moves.Count];
            for (int i = 0; i < moves.Count; i++) this.moves[i] = moves[i];
        }

        /// <summary>Yer değiştiren taşlar. Hepsi aynı anda uygulanır (önce hepsi okunur, sonra yazılır).</summary>
        public IReadOnlyList<ShuffleMove> Moves => moves;
    }

    /// <summary>Bir hedefin ilerlemesi değişti.</summary>
    public sealed class GoalProgressEvent : BoardEvent
    {
        public GoalProgressEvent(int cascadeStep, int goalIndex, int progress, int target) : base(cascadeStep)
        {
            GoalIndex = goalIndex;
            Progress = progress;
            Target = target;
        }

        public int GoalIndex { get; }

        public int Progress { get; }

        public int Target { get; }
    }

    /// <summary>Politika telafi önerdi (yalnız Kind != None iken); oturum <c>OutOfMoves</c>'ta yanıt bekler.</summary>
    public sealed class RescueOfferedEvent : BoardEvent
    {
        public RescueOfferedEvent(int cascadeStep, RescueOffer offer) : base(cascadeStep)
        {
            Offer = offer;
        }

        public RescueOffer Offer { get; }
    }

    /// <summary>Ücretli devam sunuldu; oturum <c>OutOfMoves</c>'ta yanıt bekler.</summary>
    public sealed class ContinueOfferedEvent : BoardEvent
    {
        public ContinueOfferedEvent(int cascadeStep, ContinueOffer offer) : base(cascadeStep)
        {
            Offer = offer ?? throw new ArgumentNullException(nameof(offer));
        }

        public ContinueOffer Offer { get; }
    }

    public enum ExtraMovesSource
    {
        Rescue = 0,
        Continue = 1
    }

    /// <summary>Kabul edilen telafi ya da devam sonrası ek hamleler eklendi (tasarım belgesi listesine ek olay).</summary>
    public sealed class ExtraMovesGrantedEvent : BoardEvent
    {
        public ExtraMovesGrantedEvent(int cascadeStep, ExtraMovesSource source, int moves) : base(cascadeStep)
        {
            Source = source;
            Moves = moves;
        }

        public ExtraMovesSource Source { get; }

        public int Moves { get; }
    }

    /// <summary>Oturum bitti: kazanıldı ya da kaybedildi.</summary>
    public sealed class SessionEndedEvent : BoardEvent
    {
        public SessionEndedEvent(int cascadeStep, bool won) : base(cascadeStep)
        {
            Won = won;
        }

        public bool Won { get; }
    }
}
