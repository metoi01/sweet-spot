using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// Elle kurulmuş (tamamen sabit harfli) tahtalar ve eşleşme çıkarmayan dolum ile oturum davranışı.
    /// Dolum: çift sütun [P,Y], tek sütun [Y,P]; tahtalarda yalnız R/G/U/B/H/V olduğundan dolum hiçbir hedefe katkı vermez.
    /// </summary>
    public sealed class GameSessionTests
    {
        // 3 kırmızı (0,0) (0,1) ve (0,3); (0,2) ile (0,3) takası üç kırmızıyı yan yana getirir. Tahtada başka kırmızı yok.
        private const string WinBoard = "RRGR\nUGUG\nGUGU";

        private static readonly GridPos WinA = new GridPos(0, 2);
        private static readonly GridPos WinB = new GridPos(0, 3);

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private GameSession Make(string grid, string goals, int moves, int cont, IRescuePolicy policy = null, AttemptHistory? history = null,
            IPlayerSignals signals = null, string id = "fx", bool columnRefill = false, int colors = 3)
        {
            string text = Fixtures.LevelText(id, moves, cont, colors, goals, grid);
            LevelDefinition level = Fixtures.Level(reg, text);
            IRefillSource refill = columnRefill ? (IRefillSource)Fixtures.ColumnRefill(reg, level.Width) : Fixtures.InertRefill(reg, level.Width);
            return Fixtures.NewSession(reg, level, 1, policy, refill, history, signals);
        }

        private string BoardText(GameSession session)
        {
            return TestBoard.ToText(session.Snapshot(), reg);
        }

        // Olayları başlangıç tahtasına uygular, ama karıştırma olayını atlar (karıştırma tohuma bağlı; beklenen tahta ondan önceki hâldir).
        private string BoardWithoutShuffle(BoardSnapshot start, MoveResult result)
        {
            Board board = Board.FromSnapshot(start);
            BoardReplay.Apply(board, result.Events.Where(e => !(e is ShuffleEvent)));
            return TestBoard.ToText(board, reg);
        }

        private static void PlayOneMove(GameSession session)
        {
            SwapMove move = session.GetValidMoves()[0];
            Assert.IsTrue(session.TrySwap(move.A, move.B).Accepted);
        }

        // ---- geçersiz takas ----

        [Test]
        public void InvalidSwap_CostsNoMove_AndChangesNothing()
        {
            GameSession session = Make(WinBoard, "collect red 3", 5, 2);
            string before = BoardText(session);
            MoveResult result = session.TrySwap(new GridPos(0, 0), new GridPos(1, 0));
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(1, result.Events.Count);
            Assert.IsInstanceOf<SwapRejectedEvent>(result.Events[0]);
            Assert.AreEqual(5, session.MovesLeft);
            Assert.AreEqual(0, session.MovesUsed);
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(before, BoardText(session));
        }

        [Test]
        public void NonAdjacentOutOfBoundsAndBlockerSwaps_AreRejectedWithoutExceptions()
        {
            GameSession session = Make("RRGR\nUBUG\nGUGU", "collect red 3", 5, 2);
            Assert.IsFalse(session.TrySwap(new GridPos(0, 0), new GridPos(0, 2)).Accepted);
            Assert.IsFalse(session.TrySwap(new GridPos(0, 3), new GridPos(0, 4)).Accepted);
            Assert.IsFalse(session.TrySwap(new GridPos(-1, 0), new GridPos(0, 0)).Accepted);
            Assert.IsFalse(session.TrySwap(new GridPos(1, 1), new GridPos(1, 0)).Accepted, "engel takas edilemez");
            Assert.AreEqual(5, session.MovesLeft);
        }

        [Test]
        public void ValidSwap_SpendsOneMove_AndStartsWithTheSwapEvent()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            MoveResult result = session.TrySwap(WinA, WinB);
            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(4, session.MovesLeft);
            Assert.AreEqual(1, session.MovesUsed);
            Assert.IsInstanceOf<SwapEvent>(result.Events[0]);
            Assert.AreEqual(SessionState.Playing, result.After);
        }

        // ---- hedef, kazanma ----

        [Test]
        public void CompletingTheGoal_Wins_AndTheEventsTellTheStory()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Free(3, "olmamalı"));
            GameSession session = Make(WinBoard, "collect red 3", 5, 2, policy);
            MoveResult result = session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Won, session.State);
            Assert.AreEqual(SessionState.Won, result.After);
            Assert.AreEqual(0, policy.Calls, "Won'da telafi politikası çağrılmaz");
            Assert.IsNull(session.PendingContinue);
            Assert.IsFalse(session.PendingRescue.HasValue);

            MatchEvent match = result.Events.OfType<MatchEvent>().Single();
            Assert.AreEqual(3, match.Group.Cells.Count);
            Assert.AreEqual(3, result.Events.OfType<PieceDestroyedEvent>().Count());
            GoalProgressEvent progress = result.Events.OfType<GoalProgressEvent>().Single();
            Assert.AreEqual(3, progress.Progress);
            Assert.AreEqual(3, progress.Target);
            Assert.AreEqual(3, result.Events.OfType<SpawnEvent>().Count());
            SessionEndedEvent ended = (SessionEndedEvent)result.Events[result.Events.Count - 1];
            Assert.IsTrue(ended.Won);
            Assert.AreEqual(TestBoard.Normalize("PYPG\nUGUG\nGUGU"), BoardText(session));
        }

        [Test]
        public void AfterWinning_NoFurtherMovesAreAccepted()
        {
            GameSession session = Make(WinBoard, "collect red 3", 5, 2);
            session.TrySwap(WinA, WinB);
            string board = BoardText(session);
            MoveResult result = session.TrySwap(new GridPos(1, 0), new GridPos(1, 1));
            Assert.IsFalse(result.Accepted);
            Assert.AreEqual(0, result.Events.Count);
            Assert.AreEqual(board, BoardText(session));
        }

        [Test]
        public void WinningOnTheLastMove_IsAWin_NotAnOutOfMoves()
        {
            GameSession session = Make(WinBoard, "collect red 3", 1, 2);
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Won, session.State);
            Assert.AreEqual(0, session.MovesLeft);
        }

        [Test]
        public void AllGoalsMustComplete_ForAWin()
        {
            GameSession session = Make("RRGR\nUBUG\nGUGU", "collect red 3; clear box 1", 5, 2, columnRefill: true);
            // Üç kırmızı gidince kutu da komşu eşleşmeden hasar alır: (1,1) kutusu (0,1) eşleşmesinin altında.
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Won, session.State);

            GameSession partial = Make("RRGR\nUGUG\nGUGU", "collect red 3; clear box 1", 5, 2);
            partial.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Playing, partial.State, "kutu hedefi tamamlanmadı");
            Assert.AreEqual(1, partial.Goals.RemainingUnits);
        }

        [Test]
        public void AdjacentMatch_DestroysAOneHpBlocker_AndCountsItForTheGoal()
        {
            GameSession session = Make("RRGR\nGBRU\nUGUG", "clear box 1; collect red 99", 5, 2, columnRefill: true);
            MoveResult result = session.TrySwap(WinA, WinB);
            PieceDestroyedEvent boxEvent = result.Events.OfType<PieceDestroyedEvent>().Single(e => e.At == new GridPos(1, 1));
            Assert.AreEqual(Fixtures.TypeOf(reg, 'B'), boxEvent.Piece.Type);
            Assert.AreEqual(1, session.Goals.ProgressSnapshot()[0], "kutu hedefi ilk hedef ve ilerlemesi 1");
            Assert.IsFalse(session.Goals.IsComplete);
        }

        [Test]
        public void AdjacentMatch_HitsBlockersOnEverySide_OfTheMatchedCells()
        {
            // Eşleşme (1,1)-(1,3); kutular: (0,1) üstte, (1,0) solda, (1,4) sağda, (2,2) altta. Hamle: (1,3) <-> (2,3).
            GameSession session = Make("UBUGU\nBRRGB\nGUBRG", "clear box 4", 5, 2, columnRefill: true);
            MoveResult result = session.TrySwap(new GridPos(1, 3), new GridPos(2, 3));
            Assert.IsTrue(result.Accepted);
            int box = Fixtures.TypeOf(reg, 'B');
            HashSet<GridPos> destroyedBoxes = new HashSet<GridPos>(result.Events.OfType<PieceDestroyedEvent>().Where(e => e.Piece.Type == box).Select(e => e.At));
            Assert.IsTrue(destroyedBoxes.Contains(new GridPos(0, 1)), "üstteki kutu");
            Assert.IsTrue(destroyedBoxes.Contains(new GridPos(1, 0)), "soldaki kutu");
            Assert.IsTrue(destroyedBoxes.Contains(new GridPos(1, 4)), "sağdaki kutu");
            Assert.IsTrue(destroyedBoxes.Contains(new GridPos(2, 2)), "alttaki kutu");
            Assert.AreEqual(SessionState.Won, session.State);
        }

        [Test]
        public void AdjacentMatch_DamagesAMultiHpBlocker_WithoutRemovingIt()
        {
            int tough = reg.Register(new PieceDefinition("tough", 'T', DefaultPieces.BlockerBehaviorKey, -1, 2, false, false));
            GameSession session = Make("RRGR\nGTRU\nUGUG", "clear tough 1; collect red 99", 5, 2);
            MoveResult result = session.TrySwap(WinA, WinB);
            PieceDamagedEvent damaged = result.Events.OfType<PieceDamagedEvent>().Single();
            Assert.AreEqual(new GridPos(1, 1), damaged.At);
            Assert.AreEqual(new Piece(tough, 1), damaged.After);
            Assert.AreEqual(new Piece(tough, 1), session.PieceAt(new GridPos(1, 1)));
            Assert.AreEqual(0, result.Events.OfType<PieceDestroyedEvent>().Count(e => e.Piece.Type == tough));
        }

        // ---- booster'lar ----

        [Test]
        public void FourInARow_CreatesAHorizontalRocketAtTheSwapCell()
        {
            GameSession session = Make("RRUR\nGURG\nUGGU", "collect red 99", 5, 2);
            MoveResult result = session.TrySwap(new GridPos(0, 2), new GridPos(1, 2));
            BoosterCreatedEvent created = result.Events.OfType<BoosterCreatedEvent>().Single();
            Assert.AreEqual(new GridPos(0, 2), created.At);
            Assert.AreEqual(Fixtures.TypeOf(reg, 'H'), created.Piece.Type);
            Assert.AreEqual(4, result.Events.OfType<MatchEvent>().Single().Group.Length);
            Assert.AreEqual(Fixtures.TypeOf(reg, 'H'), session.PieceAt(new GridPos(0, 2)).Type);
            Assert.AreEqual(4, result.Events.OfType<PieceDestroyedEvent>().Count(), "4 eşleşen taş yok olur, roket onların yerine doğar");
        }

        [Test]
        public void SwappingARocket_ClearsItsRow_WithoutAnyMatch()
        {
            GameSession session = Make("RGUR\nGHRG\nURGU", "collect red 99", 5, 2);
            BoardSnapshot start = session.Snapshot();
            MoveResult result = session.TrySwap(new GridPos(1, 1), new GridPos(1, 0));
            Assert.IsTrue(result.Accepted, "booster takası eşleşme olmadan da geçerli");
            Assert.AreEqual(0, result.Events.OfType<MatchEvent>().Count());
            Assert.AreEqual(1, result.Events.OfType<BoosterActivatedEvent>().Count());
            Assert.AreEqual(4, result.Events.OfType<PieceDestroyedEvent>().Count(e => e.CascadeStep == 0), "roket dahil satırın dört taşı");
            Assert.AreEqual(TestBoard.Normalize("PYPY\nRGUR\nURGU"), BoardWithoutShuffle(start, result), "yerçekimi ve dolum sonrası (olası karıştırma hariç)");
            Assert.AreEqual(1, session.Goals.ProgressSnapshot().Length);
            Assert.AreEqual(98, session.Goals.RemainingUnits, "satırdaki tek kırmızı sayılır");
        }

        [Test]
        public void ARocketHittingAnotherRocket_ChainsItsActivation()
        {
            GameSession session = Make("RGUR\nGHVG\nURGU", "collect red 99", 5, 2);
            MoveResult result = session.TrySwap(new GridPos(1, 1), new GridPos(1, 0));
            Assert.AreEqual(2, result.Events.OfType<BoosterActivatedEvent>().Count());
            Assert.AreEqual(6, result.Events.OfType<PieceDestroyedEvent>().Count(e => e.CascadeStep == 0));
            Assert.AreEqual(TestBoard.Normalize("PYPY\nRGYR\nURPU"), BoardText(session));
        }

        // ---- teklif akışı ----

        [Test]
        public void RunningOutOfMoves_AsksThePolicy_ThenOffersContinue_UnderTheNoRescuePolicy()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Decline("telafi yok"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            MoveResult result = session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.OutOfMoves, session.State);
            Assert.AreEqual(1, policy.Calls);
            Assert.IsFalse(session.PendingRescue.HasValue);
            Assert.IsNotNull(session.PendingContinue);
            Assert.AreEqual(2, session.PendingContinue.ExtraMoves);
            Assert.IsInstanceOf<ContinueOfferedEvent>(result.Events[result.Events.Count - 1]);
            Assert.AreEqual(0, result.Events.OfType<RescueOfferedEvent>().Count());
            Assert.IsTrue(session.LastRescueDecision.HasValue);
            Assert.AreEqual(RescueKind.None, session.LastRescueDecision.Value.Kind);
            Assert.AreEqual("telafi yok", session.LastRescueDecision.Value.Reason);
        }

        [Test]
        public void DecliningTheContinue_LosesTheSession()
        {
            GameSession session = Make(WinBoard, "collect red 99", 1, 2);
            session.TrySwap(WinA, WinB);
            MoveResult response = session.RespondToContinue(false);
            Assert.IsTrue(response.Accepted);
            Assert.AreEqual(SessionState.Lost, session.State);
            SessionEndedEvent ended = (SessionEndedEvent)response.Events[response.Events.Count - 1];
            Assert.IsFalse(ended.Won);
            Assert.IsNull(session.PendingContinue);
        }

        [Test]
        public void AcceptingTheContinue_AddsMoves_ButOnlyOnceAttempt()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Decline("yok"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            session.TrySwap(WinA, WinB);
            MoveResult response = session.RespondToContinue(true);
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(2, session.MovesLeft);
            Assert.IsTrue(session.ContinueTaken);
            ExtraMovesGrantedEvent granted = (ExtraMovesGrantedEvent)response.Events.Single();
            Assert.AreEqual(ExtraMovesSource.Continue, granted.Source);
            Assert.AreEqual(2, granted.Moves);

            PlayOneMove(session);
            PlayOneMove(session);
            Assert.AreEqual(SessionState.Lost, session.State, "ikinci devam sunulmaz");
            Assert.IsNull(session.PendingContinue);
            Assert.AreEqual(1, policy.Calls, "telafi aynı denemede ikinci kez sorulmaz");
        }

        [Test]
        public void ContinueMovesZero_MeansNoContinueIsOffered()
        {
            GameSession session = Make(WinBoard, "collect red 99", 1, 0);
            MoveResult result = session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Lost, session.State);
            Assert.AreEqual(0, result.Events.OfType<ContinueOfferedEvent>().Count());
        }

        [Test]
        public void ARescueOffer_WaitsForAnswer_AndIsAcceptedOncePerAttempt_ThenContinueIsStillOffered()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Free(3, "hak ettin"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            MoveResult last = session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.OutOfMoves, session.State);
            Assert.IsTrue(session.PendingRescue.HasValue);
            Assert.AreEqual(RescueKind.Free, session.PendingRescue.Value.Kind);
            Assert.AreEqual(3, session.PendingRescue.Value.ExtraMoves);
            Assert.IsNull(session.PendingContinue, "önce telafi, devam henüz sunulmaz");
            RescueOfferedEvent offered = (RescueOfferedEvent)last.Events[last.Events.Count - 1];
            Assert.AreEqual("hak ettin", offered.Offer.Reason);

            MoveResult accepted = session.RespondToRescue(true);
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(3, session.MovesLeft);
            Assert.AreEqual(1, session.RescuesGranted);
            Assert.AreEqual(ExtraMovesSource.Rescue, ((ExtraMovesGrantedEvent)accepted.Events.Single()).Source);

            PlayOneMove(session);
            PlayOneMove(session);
            PlayOneMove(session);
            Assert.AreEqual(SessionState.OutOfMoves, session.State);
            Assert.AreEqual(1, policy.Calls, "telafi deneme başına bir kez sorulur");
            Assert.IsFalse(session.PendingRescue.HasValue);
            Assert.IsNotNull(session.PendingContinue, "telafiden sonra hamle yine biterse devam yine sunulur");

            session.RespondToContinue(true);
            Assert.AreEqual(2, session.MovesLeft);
            PlayOneMove(session);
            PlayOneMove(session);
            Assert.AreEqual(SessionState.Lost, session.State);
            Assert.AreEqual(1, policy.Calls);
        }

        [Test]
        public void DecliningTheRescue_MovesStraightToTheContinueOffer()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.RewardedAd(3, "reklam izle"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            session.TrySwap(WinA, WinB);
            MoveResult response = session.RespondToRescue(false);
            Assert.AreEqual(SessionState.OutOfMoves, session.State);
            Assert.IsNotNull(session.PendingContinue);
            Assert.IsInstanceOf<ContinueOfferedEvent>(response.Events.Single());
            Assert.AreEqual(0, session.RescuesGranted);
        }

        [Test]
        public void AnAdRescue_IsGrantedLikeAFreeOne()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.RewardedAd(3, "reklam izle"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            session.TrySwap(WinA, WinB);
            session.RespondToRescue(true);
            Assert.AreEqual(3, session.MovesLeft);
        }

        [Test]
        public void ExtraMovesOfAnOffer_AreClampedToMaxExtraMoves()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Free(99, "çok cömert"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(RescueLimits.MaxExtraMoves, session.PendingRescue.Value.ExtraMoves);
            session.RespondToRescue(true);
            Assert.AreEqual(RescueLimits.MaxExtraMoves, session.MovesLeft);
        }

        [Test]
        public void ResponsesWithoutAPendingOffer_AreIgnored()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            Assert.IsFalse(session.RespondToRescue(true).Accepted);
            Assert.IsFalse(session.RespondToContinue(true).Accepted);
            Assert.AreEqual(5, session.MovesLeft);
            session.TrySwap(WinA, WinB);
            Assert.IsFalse(session.RespondToContinue(true).Accepted, "oyun sürerken devam yanıtı geçersiz");
        }

        [Test]
        public void ThePolicyContext_ReflectsTheSessionAndTheHistory()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Decline("bak"));
            AttemptHistory history = new AttemptHistory(4, 2, 3, 1, 2, 1);
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy, history, new FixedSignals(77), "ctx");
            session.TrySwap(WinA, WinB);
            RescueContext c = policy.Contexts.Single();
            Assert.AreEqual("ctx", c.LevelId);
            Assert.AreEqual(1, c.TotalMoves);
            Assert.AreEqual(0, c.MovesLeft);
            Assert.AreEqual(99, c.TotalGoalUnits);
            Assert.AreEqual(96, c.RemainingGoalUnits);
            Assert.AreEqual(4, c.AttemptIndex);
            Assert.AreEqual(2, c.ConsecutiveLossesOnLevel);
            Assert.AreEqual(3, c.ConsecutiveLossesOverall);
            Assert.AreEqual(0, c.RescuesGrantedThisAttempt);
            Assert.AreEqual(1, c.FreeRescuesInWindow);
            Assert.AreEqual(1, c.PaidContinuesOnLevel);
            Assert.AreEqual(77, c.FrustrationScore);
        }

        [TestCase(500, 100)]
        [TestCase(-20, 0)]
        public void OutOfRangeSignals_AreClampedBeforeTheContext(int signal, int expected)
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Decline("bak"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy, null, new FixedSignals(signal));
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(expected, policy.Contexts.Single().FrustrationScore);
        }

        [Test]
        public void ThePolicyContext_TakesPaidContinuesFromTheHistory()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => c.RescuesGrantedThisAttempt == 0 ? RescueOffer.Free(1, "ilk") : RescueOffer.Decline("ikinci"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy, new AttemptHistory(0, 0, 0, 0, 0, 2));
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(2, policy.Contexts[0].PaidContinuesOnLevel);
            Assert.AreEqual(1, policy.Calls);
        }

        // ---- referans politikalar oturumda ----

        private static IEnumerable<TestCaseData> AllPolicies()
        {
            yield return new TestCaseData(new Func<IRescuePolicy>(() => new NoRescuePolicy())).SetName("None");
            yield return new TestCaseData(new Func<IRescuePolicy>(() => new FixedExtraMovesPolicy())).SetName("FixedExtraMoves");
            yield return new TestCaseData(new Func<IRescuePolicy>(() => new FrustrationGatedPolicy())).SetName("FrustrationGated");
            yield return new TestCaseData(new Func<IRescuePolicy>(() => new RewardedAdRescuePolicy())).SetName("RewardedAd");
            yield return new TestCaseData(new Func<IRescuePolicy>(() => new AdaptiveRescuePolicy())).SetName("Adaptive");
        }

        // Kıl payı kayıp: yalnız 3 kırmızı var, hedef 4; ilk hamleden sonra kalan 1, hamle 0. Hayal kırıklığı 85.
        private GameSession NearMissSession(IRescuePolicy policy)
        {
            return Make(WinBoard, "collect red 4", 1, 2, policy, new AttemptHistory(3, 2, 3, 0, 1, 0));
        }

        [TestCaseSource(nameof(AllPolicies))]
        public void PaidContinue_IsOfferedUnderEveryPolicy_WhenTheRescueIsDeclined(Func<IRescuePolicy> factory)
        {
            GameSession session = NearMissSession(factory());
            List<BoardEvent> events = new List<BoardEvent>(session.TrySwap(WinA, WinB).Events);
            if (session.PendingRescue.HasValue) events.AddRange(session.RespondToRescue(false).Events);
            Assert.AreEqual(1, events.OfType<ContinueOfferedEvent>().Count());
            Assert.IsNotNull(session.PendingContinue);
            Assert.AreEqual(SessionState.OutOfMoves, session.State);
        }

        [TestCaseSource(nameof(AllPolicies))]
        public void PaidContinue_IsOfferedUnderEveryPolicy_AfterAnAcceptedRescueRunsOut(Func<IRescuePolicy> factory)
        {
            GameSession session = NearMissSession(factory());
            List<BoardEvent> events = new List<BoardEvent>(session.TrySwap(WinA, WinB).Events);
            events.AddRange(Fixtures.Play(session, 5, 40, true, false));
            Assert.AreEqual(1, events.OfType<ContinueOfferedEvent>().Count(), "devam deneme başına tam bir kez sunulur");
            Assert.AreEqual(SessionState.Lost, session.State);
            Assert.LessOrEqual(events.OfType<RescueOfferedEvent>().Count(), 1, "telafi deneme başına en çok bir kez");
        }

        [Test]
        public void ReferencePolicies_OfferTheirOwnRescue_AtTheNearMiss()
        {
            GameSession fixedSession = NearMissSession(new FixedExtraMovesPolicy());
            fixedSession.TrySwap(WinA, WinB);
            Assert.AreEqual(RescueKind.Free, fixedSession.PendingRescue.Value.Kind);

            GameSession gated = NearMissSession(new FrustrationGatedPolicy());
            gated.TrySwap(WinA, WinB);
            Assert.AreEqual(RescueKind.Free, gated.PendingRescue.Value.Kind);
            Assert.AreEqual(3, gated.PendingRescue.Value.ExtraMoves);

            GameSession ad = NearMissSession(new RewardedAdRescuePolicy());
            ad.TrySwap(WinA, WinB);
            Assert.AreEqual(RescueKind.RewardedAd, ad.PendingRescue.Value.Kind);

            GameSession none = NearMissSession(new NoRescuePolicy());
            none.TrySwap(WinA, WinB);
            Assert.IsFalse(none.PendingRescue.HasValue);
        }

        [Test]
        public void GatedPolicy_DeclinesAtTheSameNearMiss_WhenThePlayerIsNotFrustrated()
        {
            GameSession session = Make(WinBoard, "collect red 4", 1, 2, new FrustrationGatedPolicy(), AttemptHistory.First);
            session.TrySwap(WinA, WinB);
            Assert.IsFalse(session.PendingRescue.HasValue);
            Assert.AreEqual(RescueKind.None, session.LastRescueDecision.Value.Kind);
            Assert.IsNotNull(session.PendingContinue, "ücretli devam yine sunulur");
        }

        [Test]
        public void FarMiss_GetsNoRescueFromAnyReferencePolicy_ButStillGetsTheContinue()
        {
            foreach (IRescuePolicy policy in new IRescuePolicy[] { new FixedExtraMovesPolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy() })
            {
                GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy, new AttemptHistory(3, 2, 3, 0, 1, 0));
                session.TrySwap(WinA, WinB);
                Assert.IsFalse(session.PendingRescue.HasValue, policy.Name);
                Assert.IsNotNull(session.PendingContinue, policy.Name);
            }
        }

        // ---- karıştırma ----

        [Test]
        public void WhenNoMoveIsLeft_TheBoardIsShuffled_AndTheEventReplaysToTheSameBoard()
        {
            GameSession session = Make("RRG\nGUR\nYPY", "collect red 99", 5, 2, colors: 5);
            Board replay = Board.FromSnapshot(session.Snapshot());
            MoveResult result = session.TrySwap(new GridPos(0, 2), new GridPos(1, 2));
            ShuffleEvent shuffle = result.Events.OfType<ShuffleEvent>().Single();
            Assert.Greater(shuffle.Moves.Count, 0);
            Assert.AreEqual(0, MatchFinder.Find(Board.FromSnapshot(session.Snapshot()), reg).Count, "karıştırma sonrası hazır eşleşme yok");
            Assert.Greater(session.GetValidMoves().Count, 0);
            BoardReplay.Apply(replay, result.Events);
            Assert.AreEqual(session.Snapshot(), replay.Snapshot());
            Assert.AreEqual(SessionState.Playing, session.State);
        }

        // ---- yardımcılar: geçmiş, sonuç türleri ----

        [Test]
        public void MoveResolved_FiresForAcceptedAndRejectedSwaps_ButNotForNoOps()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            List<MoveResult> seen = new List<MoveResult>();
            session.MoveResolved += seen.Add;
            session.TrySwap(new GridPos(0, 0), new GridPos(1, 0));
            session.TrySwap(WinA, WinB);
            session.RespondToContinue(true);
            Assert.AreEqual(2, seen.Count);
            Assert.IsFalse(seen[0].Accepted);
            Assert.IsTrue(seen[1].Accepted);
        }

        [Test]
        public void Clone_IsIndependent_AndContinuesTheSameSequence()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            GameSession clone = session.Clone();
            Assert.AreEqual(session.Snapshot(), clone.Snapshot());
            clone.TrySwap(WinA, WinB);
            Assert.AreEqual(5, session.MovesLeft);
            Assert.AreEqual(4, clone.MovesLeft);
            Assert.AreEqual(99, session.Goals.RemainingUnits);
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(clone.Snapshot(), session.Snapshot(), "klon aynı dolum sırasını sürdürür");
        }

        [Test]
        public void CloneWithRefill_UsesTheReplacementSource()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            int yellow = Fixtures.TypeOf(reg, 'Y');
            int purple = Fixtures.TypeOf(reg, 'P');
            // Varsayılan dolum üst satıra mor, sarı, mor koyar; yedek kaynak sarı, mor, sarı koymalı.
            GameSession clone = session.CloneWithRefill(new ScriptedRefill(new[] { yellow }, new[] { purple }, new[] { yellow }, new[] { purple }));
            clone.TrySwap(WinA, WinB);
            Assert.AreEqual(yellow, clone.PieceAt(new GridPos(0, 0)).Type);
            Assert.AreEqual(purple, clone.PieceAt(new GridPos(0, 1)).Type);
            Assert.Throws<ArgumentNullException>(() => session.CloneWithRefill(null));
        }

        [Test]
        public void GrantMoves_ReopensALostSession_AndRejectsWonOnes()
        {
            GameSession session = Make(WinBoard, "collect red 99", 1, 0);
            session.TrySwap(WinA, WinB);
            Assert.AreEqual(SessionState.Lost, session.State);
            session.GrantMoves(4);
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(4, session.MovesLeft);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.GrantMoves(0));

            GameSession won = Make(WinBoard, "collect red 3", 5, 2);
            won.TrySwap(WinA, WinB);
            Assert.Throws<InvalidOperationException>(() => won.GrantMoves(1));
        }

        [Test]
        public void GetValidMoves_MatchesTheMoveValidator()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            Board board = Board.FromSnapshot(session.Snapshot());
            List<SwapMove> expected = MoveValidator.FindValidMoves(board, reg);
            IReadOnlyList<SwapMove> actual = session.GetValidMoves();
            Assert.AreEqual(expected.Count, actual.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].A, actual[i].A);
                Assert.AreEqual(expected[i].B, actual[i].B);
            }

            Assert.IsTrue(session.IsValidMove(WinA, WinB));
            Assert.IsFalse(session.IsValidMove(new GridPos(0, 0), new GridPos(1, 0)));
        }

        [Test]
        public void Constructor_RejectsLevelsThatDoNotFitTheRegistry()
        {
            LevelDefinition tooManyColors = Fixtures.Level(reg, Fixtures.LevelText("c", 5, 2, 5, "collect red 1", "...\n..."));
            PieceRegistry small = new PieceRegistry();
            small.RegisterBehavior(DefaultPieces.ColorBehaviorKey, new SweetSpot.Core.Pieces.Behaviors.ColorBehavior());
            small.Register(new PieceDefinition("red", 'R', DefaultPieces.ColorBehaviorKey, 0, 1, true, true));
            small.Register(new PieceDefinition("green", 'G', DefaultPieces.ColorBehaviorKey, 1, 1, true, true));
            Assert.Throws<ArgumentException>(() => Fixtures.NewSession(small, tooManyColors, 1));

            LevelDefinition unknownType = new LevelDefinition("u", LevelTier.Normal, 5, 2, 3, 2, 1,
                new[] { LevelDefinition.RandomCell, 99 }, new SweetSpot.Core.Goals.IGoal[] { new SweetSpot.Core.Goals.CollectColorGoal(0, 1) });
            Assert.Throws<ArgumentException>(() => Fixtures.NewSession(reg, unknownType, 1));
        }

        [Test]
        public void Constructor_RejectsNulls()
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("n", 5, 2, 3, "collect red 1", "...\n..."));
            Assert.Throws<ArgumentNullException>(() => new GameSession(null, 1, reg, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), null));
            Assert.Throws<ArgumentNullException>(() => new GameSession(level, 1, null, DefaultPieces.CreateRecipes(), new NoRescuePolicy(), null));
            Assert.Throws<ArgumentNullException>(() => new GameSession(level, 1, reg, null, new NoRescuePolicy(), null));
            Assert.Throws<ArgumentNullException>(() => new GameSession(level, 1, reg, DefaultPieces.CreateRecipes(), null, null));
        }

        [Test]
        public void SessionTypes_ValidateTheirArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ContinueOffer(0));
            Assert.Throws<ArgumentNullException>(() => new MoveResult(true, null, SessionState.Playing));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AttemptHistory(-1, 0, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AttemptHistory(0, 0, 0, 0, 0, -1));
            Assert.AreEqual(0, AttemptHistory.First.AttemptIndex);
        }
    }
}
