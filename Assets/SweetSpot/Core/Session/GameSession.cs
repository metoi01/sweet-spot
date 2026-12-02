using System;
using System.Collections.Generic;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;

namespace SweetSpot.Core.Session
{
    /// <summary>
    /// Bir seviyenin tek denemesi. <see cref="TrySwap"/> hamleyi eşzamanlı ve tamamen çözer, olayları döner.
    /// Hamle bitince (hedef tamamlanmamışsa) teklif akışı: önce telafi (deneme başına en çok bir kez, politikaya sorulur),
    /// sonra ücretli devam (deneme başına en çok bir kez, hiçbir politika kaldıramaz), ikisi de bitince Lost.
    /// Teklifler <see cref="SessionState.OutOfMoves"/> durumunda <see cref="RespondToRescue"/> ve
    /// <see cref="RespondToContinue"/> ile yanıtlanır. Won'da politika çağrılmaz.
    /// Tahtayı yalnız oturum değiştirir; dışarıya <see cref="Snapshot"/> verilir.
    /// <para>
    /// Hata sözleşmesi: hamle yarıdayken bir istisna atılırsa (kaskad kalkanı <see cref="MaxCascadeSteps"/>, <c>Shuffler</c>,
    /// geçersiz booster tarifi ya da politika istisnası) tahta ve sayaçlar hamlenin ortasında kalır; oturum "faulted" olur
    /// (<see cref="IsFaulted"/>). İstisna çağırana aynen iletilir; sonraki <see cref="TrySwap"/>, <see cref="RespondToRescue"/> ve
    /// <see cref="RespondToContinue"/> çağrıları <see cref="InvalidOperationException"/> ("session faulted ...") atar. Faulted oturum
    /// atılır; yeni oturum açılır. Okuma üyeleri çalışır ama ara durumu gösterir (geçerli bir oyun durumu değildir).
    /// </para>
    /// </summary>
    public sealed class GameSession
    {
        /// <summary>Bir hamledeki kaskad adımı üst sınırı (sonsuz döngü kalkanı).</summary>
        public const int MaxCascadeSteps = CascadeResolver.MaxSteps;

        private readonly LevelDefinition level;
        private readonly long seed;
        private readonly PieceRegistry pieces;
        private readonly BoosterRecipeRegistry recipes;
        private readonly IRescuePolicy policy;
        private readonly IPlayerSignals signals;
        private readonly AttemptHistory history;

        private readonly Board board;
        private readonly GoalTracker goals;
        private readonly GoalProgressView goalView;
        private readonly IRefillSource refill;
        private readonly CascadeResolver cascade;
        private int movesLeft;
        private int movesUsed;
        private int shuffleCount;
        private int rescuesGranted;
        private int rescuesAsked;
        private bool continueTaken;
        private bool faulted;
        private SessionState state;
        private bool hasPendingRescue;
        private RescueOffer pendingRescue;
        private ContinueOffer pendingContinue;
        private bool hasLastDecision;
        private RescueOffer lastDecision;

        /// <summary>Hamle çözüldükçe (olay listesi boş değilse) tetiklenir; görünüm listeyi oynatır.</summary>
        public event Action<MoveResult> MoveResolved;

        public GameSession(LevelDefinition level, long seed, PieceRegistry pieces, BoosterRecipeRegistry recipes,
            IRescuePolicy policy, IPlayerSignals signals)
            : this(level, seed, pieces, recipes, policy, signals, AttemptHistory.First, null)
        {
        }

        /// <param name="history">Önceki denemelerden gelen sayaçlar (telafi bağlamı için).</param>
        /// <param name="refill">null ise tohumdan <see cref="RefillQueue"/> kurulur; dolum kaynağını elle vermek testler ve
        /// bot bilgi sınırı (maskeleme) içindir.</param>
        public GameSession(LevelDefinition level, long seed, PieceRegistry pieces, BoosterRecipeRegistry recipes,
            IRescuePolicy policy, IPlayerSignals signals, AttemptHistory history, IRefillSource refill)
        {
            this.level = level ?? throw new ArgumentNullException(nameof(level));
            this.pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
            this.recipes = recipes ?? throw new ArgumentNullException(nameof(recipes));
            this.policy = policy ?? throw new ArgumentNullException(nameof(policy));
            this.signals = signals ?? new LossStreakSignals();
            this.seed = seed;
            this.history = history;

            if (pieces.ColorCount < level.Colors)
                throw new ArgumentException("seviye " + level.Colors + " renk istiyor, kayıtta " + pieces.ColorCount + " renk var");
            for (int r = 0; r < level.Height; r++)
            {
                for (int c = 0; c < level.Width; c++)
                {
                    int cell = level.GetCell(r, c);
                    if (cell >= pieces.Count) throw new ArgumentException("seviye kayıtta olmayan bir taş türü içeriyor: " + cell);
                }
            }

            board = InitialBoardBuilder.Build(level, seed, pieces);
            goals = level.CreateGoalTracker();
            goalView = new GoalProgressView(goals, pieces);
            this.refill = refill ?? new RefillQueue(seed, ColorTypes(), level.Width);
            cascade = new CascadeResolver(board, goals, this.refill, pieces, recipes);
            movesLeft = level.Moves;
            state = SessionState.Playing;
        }

        private GameSession(GameSession other, IRefillSource refillOverride)
        {
            level = other.level;
            seed = other.seed;
            pieces = other.pieces;
            recipes = other.recipes;
            policy = other.policy;
            signals = other.signals;
            history = other.history;
            board = other.board.Clone();
            goals = other.goals.Clone();
            goalView = new GoalProgressView(goals, pieces);
            refill = refillOverride ?? other.refill.Clone();
            cascade = new CascadeResolver(board, goals, refill, pieces, recipes);
            movesLeft = other.movesLeft;
            movesUsed = other.movesUsed;
            shuffleCount = other.shuffleCount;
            rescuesGranted = other.rescuesGranted;
            rescuesAsked = other.rescuesAsked;
            continueTaken = other.continueTaken;
            faulted = other.faulted;
            state = other.state;
            hasPendingRescue = other.hasPendingRescue;
            pendingRescue = other.pendingRescue;
            pendingContinue = other.pendingContinue;
            hasLastDecision = other.hasLastDecision;
            lastDecision = other.lastDecision;
        }

        public LevelDefinition Level => level;

        public long Seed => seed;

        public PieceRegistry Pieces => pieces;

        public SessionState State => state;

        public int MovesLeft => movesLeft;

        public int MovesUsed => movesUsed;

        public int Width => board.Width;

        public int Height => board.Height;

        /// <summary>Hedef ilerlemesi ve hedef başına tür/taş adı/miktar, salt okunur (ilerlemeyi yalnız oturum değiştirir).</summary>
        public IGoalProgress Goals => goalView;

        /// <summary>Bu denemede telafi soruldu mu (kaç kez sorulabileceği <see cref="RescueLimits.MaxRescuesPerAttempt"/>).</summary>
        public bool RescueAsked => rescuesAsked > 0;

        /// <summary>Bu denemede kabul edilen telafi sayısı.</summary>
        public int RescuesGranted => rescuesGranted;

        /// <summary>Hamle yarıdayken istisna atıldı mı; true ise oturum kullanılamaz (sınıf belgesindeki hata sözleşmesi).</summary>
        public bool IsFaulted => faulted;

        /// <summary>Bu denemede ücretli devam alındı mı.</summary>
        public bool ContinueTaken => continueTaken;

        /// <summary>Bekleyen telafi teklifi (yoksa null).</summary>
        public RescueOffer? PendingRescue => hasPendingRescue ? pendingRescue : (RescueOffer?)null;

        /// <summary>Bekleyen ücretli devam teklifi (yoksa null).</summary>
        public ContinueOffer PendingContinue => pendingContinue;

        /// <summary>Politikanın bu denemedeki son kararı (None ise "neden verilmedi" bilgisi taşır); sorulmadıysa null.</summary>
        public RescueOffer? LastRescueDecision => hasLastDecision ? lastDecision : (RescueOffer?)null;

        /// <summary>Açık Dolum: her sütunun üstünde gösterilen sıradaki taş sayısı (seviyedeki preview); 0 = mekanik kapalı.</summary>
        public int PreviewDepth => level.Preview;

        /// <summary>
        /// Açık Dolum önizlemesi: sütuna düşecek sıradaki <see cref="PreviewDepth"/> taşın türü, ilk düşecek önce.
        /// Dolum dizisi yalnız (tohum, sütun, sıra)'ya bağlıdır; bu liste oyuncunun hamlesine göre değil, yalnız kaç taşın
        /// tüketildiğine göre kayar. preview 0 ise boştur (dizinin kendisi değişmez, yalnız görünmez).
        /// </summary>
        public IReadOnlyList<int> GetPreview(int column)
        {
            if (column < 0 || column >= board.Width) throw new ArgumentOutOfRangeException(nameof(column));
            int[] upcoming = new int[level.Preview];
            for (int k = 0; k < upcoming.Length; k++) upcoming[k] = refill.Peek(column, k);
            return upcoming;
        }

        public BoardSnapshot Snapshot()
        {
            return board.Snapshot();
        }

        public Piece PieceAt(GridPos p)
        {
            return board.Get(p);
        }

        public bool IsValidMove(GridPos a, GridPos b)
        {
            return MoveValidator.IsValidMove(board, pieces, a, b);
        }

        /// <summary>Geçerli hamleler, satır-sütun sırasında.</summary>
        public IReadOnlyList<SwapMove> GetValidMoves()
        {
            return MoveValidator.FindValidMoves(board, pieces);
        }

        /// <summary>
        /// İki komşu taşı takas eder ve hamleyi tamamen çözer. Geçersiz takas hamle yemez
        /// (Accepted false, tek olay: <see cref="SwapRejectedEvent"/>). Durum Playing değilse hiçbir şey olmaz.
        /// </summary>
        public MoveResult TrySwap(GridPos a, GridPos b)
        {
            ThrowIfFaulted();
            List<BoardEvent> events = new List<BoardEvent>();
            if (state != SessionState.Playing) return new MoveResult(false, events, state);
            if (!MoveValidator.IsValidMove(board, pieces, a, b))
            {
                events.Add(new SwapRejectedEvent(a, b));
                return Publish(new MoveResult(false, events, state));
            }

            movesLeft--;
            movesUsed++;
            try
            {
                board.Swap(a, b);
                events.Add(new SwapEvent(a, b));
                int step = cascade.Settle(events, a, b);
                Conclude(events, step);
            }
            catch
            {
                faulted = true;
                throw;
            }

            return Publish(new MoveResult(true, events, state));
        }

        /// <summary>Bekleyen telafi teklifini kabul eder ya da reddeder. Bekleyen teklif yoksa Accepted false döner.</summary>
        public MoveResult RespondToRescue(bool accept)
        {
            ThrowIfFaulted();
            List<BoardEvent> events = new List<BoardEvent>();
            if (!hasPendingRescue) return new MoveResult(false, events, state);
            RescueOffer offer = pendingRescue;
            hasPendingRescue = false;
            if (accept)
            {
                movesLeft += offer.ExtraMoves;
                rescuesGranted++;
                state = SessionState.Playing;
                events.Add(new ExtraMovesGrantedEvent(0, ExtraMovesSource.Rescue, offer.ExtraMoves));
            }
            else
            {
                OfferContinueOrLose(events, 0);
            }

            return Publish(new MoveResult(true, events, state));
        }

        /// <summary>Bekleyen ücretli devam teklifini kabul eder ya da reddeder (reddedilirse Lost). Teklif yoksa Accepted false.</summary>
        public MoveResult RespondToContinue(bool accept)
        {
            ThrowIfFaulted();
            List<BoardEvent> events = new List<BoardEvent>();
            if (pendingContinue == null) return new MoveResult(false, events, state);
            ContinueOffer offer = pendingContinue;
            pendingContinue = null;
            if (accept)
            {
                movesLeft += offer.ExtraMoves;
                continueTaken = true;
                state = SessionState.Playing;
                events.Add(new ExtraMovesGrantedEvent(0, ExtraMovesSource.Continue, offer.ExtraMoves));
            }
            else
            {
                Lose(events, 0);
            }

            return Publish(new MoveResult(true, events, state));
        }

        /// <summary>
        /// Simülasyon içindir (<c>internal</c>; InternalsVisibleTo listesindeki derlemeler görür): teklif akışını atlayıp doğrudan
        /// hamle ekler ve Playing'e döner (ham kayıt, "hamle bitince oturum klonlanır ve E_max ek hamleye kadar oynanır").
        /// Teklif akışının güvencelerini (E_max kırpması, deneme başına bir telafi/devam) uygulamaz; oyun koduna açık değildir.
        /// Won oturumda hata verir.
        /// </summary>
        internal void GrantMoves(int count)
        {
            ThrowIfFaulted();
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (state == SessionState.Won) throw new InvalidOperationException("kazanılmış oturuma hamle eklenemez");
            movesLeft += count;
            hasPendingRescue = false;
            pendingContinue = null;
            state = SessionState.Playing;
        }

        /// <summary>Bağımsız kopya (tahta, hedefler, dolum sayaçları dahil); olay abonelikleri kopyalanmaz.</summary>
        public GameSession Clone()
        {
            return new GameSession(this, null);
        }

        /// <summary>Kopya, ama dolum kaynağı verilen kaynakla değiştirilir (bot bilgi sınırı için maskeleme).</summary>
        public GameSession CloneWithRefill(IRefillSource replacement)
        {
            if (replacement == null) throw new ArgumentNullException(nameof(replacement));
            return new GameSession(this, replacement);
        }

        private void ThrowIfFaulted()
        {
            if (faulted) throw new InvalidOperationException("session faulted: önceki hamle yarıda kesildi, oturum kullanılamaz; yeni oturum açın");
        }

        private MoveResult Publish(MoveResult result)
        {
            Action<MoveResult> handler = MoveResolved;
            if (handler != null && result.Events.Count > 0) handler(result);
            return result;
        }

        private List<int> ColorTypes()
        {
            List<int> types = new List<int>(level.Colors);
            for (int i = 0; i < level.Colors; i++) types.Add(pieces.TypeOfColor(i));
            return types;
        }

        // Hamle çözüldükten sonra: kazanma, hamle kalmadıysa karıştırma, teklif akışı.
        private void Conclude(List<BoardEvent> events, int step)
        {
            if (goals.IsComplete)
            {
                state = SessionState.Won;
                events.Add(new SessionEndedEvent(step, true));
                return;
            }

            if (!MoveValidator.HasValidMove(board, pieces))
            {
                IReadOnlyList<ShuffleMove> moves = Shuffler.Shuffle(board, pieces, seed, shuffleCount);
                shuffleCount++;
                events.Add(new ShuffleEvent(step, moves));
            }

            if (movesLeft > 0)
            {
                state = SessionState.Playing;
                return;
            }

            state = SessionState.OutOfMoves;
            if (rescuesAsked < RescueLimits.MaxRescuesPerAttempt)
            {
                rescuesAsked++;
                RescueOffer offer = EnforceOfferContract(policy.Decide(BuildContext()));
                lastDecision = offer;
                hasLastDecision = true;
                if (offer.Kind != RescueKind.None)
                {
                    pendingRescue = offer.WithExtraMoves(Math.Min(offer.ExtraMoves, RescueLimits.MaxExtraMoves));
                    hasPendingRescue = true;
                    events.Add(new RescueOfferedEvent(step, pendingRescue));
                    return;
                }
            }

            OfferContinueOrLose(events, step);
        }

        // Politika teklifi sözleşmesi: Reason her zaman dolu; Kind == None ise ExtraMoves == 0, değilse >= 1. Fabrika yöntemleri
        // bunu garanti eder, yalnız default(RescueOffer) bozabilir (Reason null). İhlalde istisna yok: telafi verilmez, politikanın
        // hatası LastRescueDecision.Reason'da görünür (güvenli Decline'a normalize).
        private static RescueOffer EnforceOfferContract(RescueOffer offer)
        {
            bool moves = offer.Kind == RescueKind.None ? offer.ExtraMoves == 0 : offer.ExtraMoves >= 1;
            if (moves && !string.IsNullOrWhiteSpace(offer.Reason)) return offer;
            return RescueOffer.Decline("politika sözleşmeyi bozdu (geçersiz teklif, Reason boş); telafi verilmedi");
        }

        private void OfferContinueOrLose(List<BoardEvent> events, int step)
        {
            state = SessionState.OutOfMoves;
            if (!continueTaken && level.ContinueMoves > 0)
            {
                pendingContinue = new ContinueOffer(level.ContinueMoves);
                events.Add(new ContinueOfferedEvent(step, pendingContinue));
                return;
            }

            Lose(events, step);
        }

        private void Lose(List<BoardEvent> events, int step)
        {
            state = SessionState.Lost;
            events.Add(new SessionEndedEvent(step, false));
        }

        private RescueContext BuildContext()
        {
            int frustration = signals.FrustrationScore(history.ConsecutiveLossesOverall, history.NearMissLossesInWindow);
            if (frustration < 0) frustration = 0;
            if (frustration > 100) frustration = 100;
            return new RescueContext(
                level.Id,
                level.Moves,
                movesLeft,
                goals.TotalUnits,
                goals.RemainingUnits,
                history.AttemptIndex,
                history.ConsecutiveLossesOnLevel,
                history.ConsecutiveLossesOverall,
                rescuesGranted,
                history.FreeRescuesInWindow,
                history.PaidContinuesOnLevel + (continueTaken ? 1 : 0),
                frustration);
        }
    }
}
