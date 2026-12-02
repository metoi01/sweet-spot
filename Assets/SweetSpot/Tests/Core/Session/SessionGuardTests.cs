using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// Oturumun güvenceleri: deneme başına telafi sınırı, politika teklifi sözleşmesi, hatalı (faulted) oturum,
    /// booster doğum sözleşmesi ve dolum sırası. Tahtalar elle kurulur; dolum eşleşme çıkarmaz (çift sütun [P,Y], tek sütun [Y,P]).
    /// </summary>
    public sealed class SessionGuardTests
    {
        // 3 kırmızı (0,0) (0,1) ve (0,3); (0,2) ile (0,3) takası üç kırmızıyı yan yana getirir.
        private const string WinBoard = "RRGR\nUGUG\nGUGU";

        private static readonly GridPos WinA = new GridPos(0, 2);
        private static readonly GridPos WinB = new GridPos(0, 3);

        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        private GameSession Make(string grid, string goals, int moves, int cont, IRescuePolicy policy = null, BoosterRecipeRegistry recipes = null, int colors = 3)
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("guard", moves, cont, colors, goals, grid));
            return Fixtures.NewSession(reg, level, 1, policy, Fixtures.InertRefill(reg, level.Width), null, null, recipes);
        }

        // ---- deneme başına telafi sınırı ----

        [Test]
        public void ThePolicyIsAskedExactlyMaxRescuesPerAttemptTimes_EvenWhenEveryRescueIsAccepted()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Free(1, "hep ver"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 0, policy);
            Fixtures.Play(session, 3, 60, true, false);
            Assert.AreEqual(SessionState.Lost, session.State);
            Assert.AreEqual(RescueLimits.MaxRescuesPerAttempt, policy.Calls, "telafi sınırı RescueLimits.MaxRescuesPerAttempt'ten gelir");
            Assert.AreEqual(RescueLimits.MaxRescuesPerAttempt, session.RescuesGranted);
            Assert.IsTrue(session.RescueAsked);
        }

        // ---- politika teklifi sözleşmesi ----

        [Test]
        public void ADefaultOffer_IsNormalizedToASafeDeclineWithAReason_AndTheContinueIsStillOffered()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => default(RescueOffer));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            MoveResult result = session.TrySwap(WinA, WinB);
            Assert.AreEqual(1, policy.Calls);
            Assert.IsFalse(session.PendingRescue.HasValue, "bozuk teklif telafi olmaz");
            Assert.AreEqual(0, result.Events.OfType<RescueOfferedEvent>().Count());
            RescueOffer decision = session.LastRescueDecision.Value;
            Assert.AreEqual(RescueKind.None, decision.Kind);
            Assert.AreEqual(0, decision.ExtraMoves);
            Assert.IsFalse(string.IsNullOrWhiteSpace(decision.Reason), "Reason null kalmamalı: hata günlükte görünsün");
            Assert.IsNotNull(session.PendingContinue, "ücretli devam yine sunulur");
        }

        [Test]
        public void AWellFormedDecline_KeepsItsOwnReason()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => RescueOffer.Decline("kendi gerekçem"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            session.TrySwap(WinA, WinB);
            Assert.AreEqual("kendi gerekçem", session.LastRescueDecision.Value.Reason);
        }

        // ---- hatalı (faulted) oturum ----

        // Geçersiz tarif: eşleşme grubunun dışındaki bir hücreye booster verir; kaskad çözümü hamle yarıdayken istisna atar.
        private sealed class OutOfGroupRecipe : IBoosterRecipe
        {
            public int Priority => 1000;

            public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
            {
                spawn = new BoosterSpawn(new GridPos(9, 9), DefaultPieces.RocketHorizontalId);
                return true;
            }
        }

        private GameSession MakeWithBrokenRecipe(IRescuePolicy policy = null)
        {
            BoosterRecipeRegistry recipes = new BoosterRecipeRegistry();
            recipes.Register(new OutOfGroupRecipe());
            return Make(WinBoard, "collect red 99", 5, 2, policy, recipes);
        }

        private static void AssertFaultedMessage(TestDelegate call)
        {
            InvalidOperationException e = Assert.Throws<InvalidOperationException>(call);
            StringAssert.Contains("session faulted", e.Message);
        }

        [Test]
        public void AnExceptionMidMove_FaultsTheSession_AndEveryLaterCallThrows()
        {
            GameSession session = MakeWithBrokenRecipe();
            Assert.IsFalse(session.IsFaulted);
            List<MoveResult> seen = new List<MoveResult>();
            session.MoveResolved += seen.Add;

            InvalidOperationException original = Assert.Throws<InvalidOperationException>(() => session.TrySwap(WinA, WinB));
            StringAssert.DoesNotContain("session faulted", original.Message, "ilk istisna aynen iletilir");
            Assert.IsTrue(session.IsFaulted);
            Assert.AreEqual(0, seen.Count, "yarım hamle yayımlanmaz");

            AssertFaultedMessage(() => session.TrySwap(WinA, WinB));
            AssertFaultedMessage(() => session.TrySwap(new GridPos(0, 0), new GridPos(1, 0)));
            AssertFaultedMessage(() => session.RespondToRescue(true));
            AssertFaultedMessage(() => session.RespondToContinue(false));
            AssertFaultedMessage(() => session.GrantMoves(1));
            Assert.IsTrue(session.Clone().IsFaulted, "klon da hatalı kalır");
        }

        [Test]
        public void AnExceptionFromThePolicy_FaultsTheSessionToo()
        {
            ScriptedPolicy policy = new ScriptedPolicy(c => throw new InvalidOperationException("kötü politika"));
            GameSession session = Make(WinBoard, "collect red 99", 1, 2, policy);
            InvalidOperationException e = Assert.Throws<InvalidOperationException>(() => session.TrySwap(WinA, WinB));
            Assert.AreEqual("kötü politika", e.Message);
            Assert.IsTrue(session.IsFaulted);
            AssertFaultedMessage(() => session.RespondToRescue(true));
        }

        [Test]
        public void ARejectedSwap_IsNotAFault()
        {
            GameSession session = Make(WinBoard, "collect red 99", 5, 2);
            Assert.IsFalse(session.TrySwap(new GridPos(0, 0), new GridPos(1, 0)).Accepted);
            Assert.IsFalse(session.IsFaulted);
            Assert.IsTrue(session.TrySwap(WinA, WinB).Accepted);
            Assert.IsFalse(session.IsFaulted);
        }

        // ---- booster doğum sözleşmesi ----

        // Eşleşmeye katılan booster: renkle eşleşir (ColorId 5), ama yok edilmez; takas ya da eşleşmeyle etkinleşir ve tüketilir.
        private sealed class MatchingBoosterBehavior : IPieceBehavior
        {
            public bool CanMatch(in Piece piece) { return true; }

            public bool IsBooster => true;

            public HitResult OnAdjacentMatch(ref Piece piece) { return HitResult.None; }

            public HitResult OnDirectHit(ref Piece piece) { return HitResult.Destroyed; }

            public void OnActivated(IBoardOps ops, GridPos at) { }
        }

        private sealed class FirstCellRocketRecipe : IBoosterRecipe
        {
            public int Priority => 1000;

            public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
            {
                spawn = new BoosterSpawn(group.Cells[0], DefaultPieces.RocketHorizontalId);
                return true;
            }
        }

        [Test]
        public void ARecipeCell_HeldByAMatchedBooster_SpawnsNothing_AndTheBoosterActivatesInstead()
        {
            reg.RegisterBehavior("matching-booster", new MatchingBoosterBehavior());
            int wild = reg.Register(new PieceDefinition("wild", 'W', "matching-booster", 5, 1, true, true));
            BoosterRecipeRegistry recipes = new BoosterRecipeRegistry();
            recipes.Register(new FirstCellRocketRecipe());
            GameSession session = Make("WWGW\nUGUG\nGUGU", "collect red 99", 5, 2, null, recipes, 6);

            MoveResult result = session.TrySwap(WinA, WinB);

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(3, result.Events.OfType<MatchEvent>().First().Group.Cells.Count, "üç W eşleşti");
            Assert.AreEqual(0, result.Events.OfType<BoosterCreatedEvent>().Count(), "hücre booster tutuyor: yeni booster doğmaz");
            Assert.AreEqual(3, result.Events.OfType<BoosterActivatedEvent>().Count(e => e.Piece.Type == wild), "üç W booster etkinleşir");
            Assert.AreEqual(3, result.Events.OfType<PieceDestroyedEvent>().Count(e => e.Piece.Type == wild));
            Assert.IsFalse(session.IsFaulted);
        }

        [Test]
        public void ARecipeCell_ThatIsEmptyAfterTheMatch_SpawnsTheBooster()
        {
            BoosterRecipeRegistry recipes = new BoosterRecipeRegistry();
            recipes.Register(new FirstCellRocketRecipe());
            GameSession session = Make(WinBoard, "collect red 99", 5, 2, null, recipes);
            MoveResult result = session.TrySwap(WinA, WinB);
            BoosterCreatedEvent created = result.Events.OfType<BoosterCreatedEvent>().Single();
            Assert.AreEqual(new GridPos(0, 0), created.At, "grubun ilk hücresi");
            Assert.AreEqual(Fixtures.TypeOf(reg, 'H'), created.Piece.Type);
        }

        // ---- dolum sırası ----

        private GameSession MakeWithRefill(string grid, IRefillSource refill)
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("refill", 5, 2, 3, "collect red 99", grid));
            return Fixtures.NewSession(reg, level, 1, null, refill);
        }

        [Test]
        public void AColumnIsRefilledFromTheBottomUp_TheFirstQueuedPieceLandsOnTheLowestEmptyCell()
        {
            int purple = Fixtures.TypeOf(reg, 'P');
            int yellow = Fixtures.TypeOf(reg, 'Y');
            int green = Fixtures.TypeOf(reg, 'G');
            // Sütun 0 üç kırmızıyla tamamen boşalır; sütunun kuyruğu [mor, sarı, yeşil].
            GameSession session = MakeWithRefill("RUGU\nRGUG\nGRUG",
                new ScriptedRefill(new[] { purple, yellow, green }, new[] { yellow }, new[] { purple }, new[] { yellow }));

            MoveResult result = session.TrySwap(new GridPos(2, 0), new GridPos(2, 1));

            Assert.IsTrue(result.Accepted);
            SpawnEvent[] spawns = result.Events.OfType<SpawnEvent>().ToArray();
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, spawns.Select(e => e.Row).ToArray(), "satırlar alttan yukarı");
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, spawns.Select(e => e.QueueIndex).ToArray(), "kuyruk sırası 0, 1, 2");
            CollectionAssert.AreEqual(new[] { purple, yellow, green }, spawns.Select(e => e.PieceType).ToArray());
            Assert.AreEqual(purple, session.PieceAt(new GridPos(2, 0)).Type, "kuyruğun ilk taşı en alt boş hücreye");
            Assert.AreEqual(yellow, session.PieceAt(new GridPos(1, 0)).Type);
            Assert.AreEqual(green, session.PieceAt(new GridPos(0, 0)).Type, "kuyruğun son taşı en üst hücreye");
        }

        [Test]
        public void ColumnsAreRefilledLeftToRight_EachFromItsOwnQueue()
        {
            int purple = Fixtures.TypeOf(reg, 'P');
            int yellow = Fixtures.TypeOf(reg, 'Y');
            // Satır 2'de (2,2) <-> (2,3) takası R R R üretir; sütun 0, 1, 2 birer hücre boşalır.
            GameSession session = MakeWithRefill("GUGU\nUGUG\nRRGR",
                new ScriptedRefill(new[] { purple }, new[] { yellow }, new[] { purple }, new[] { yellow }));

            MoveResult result = session.TrySwap(new GridPos(2, 2), new GridPos(2, 3));

            Assert.IsTrue(result.Accepted);
            SpawnEvent[] spawns = result.Events.OfType<SpawnEvent>().ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, spawns.Select(e => e.Column).ToArray(), "sütunlar soldan sağa");
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, spawns.Select(e => e.Row).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, spawns.Select(e => e.QueueIndex).ToArray(), "her sütun kendi kuyruğunu 0'dan tüketir");
        }
    }
}
