using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rescue
{
    /// <summary>
    /// AdaptiveRescuePolicy sözleşme testleri (tasarım belgesi §4; politika x test tablosunda Adaptive satırı:
    /// T1-T11, O1, O2 ✓; O3 tabloda "—" çünkü özgül teklifi gövdeyi yazan belirler; gövde yazıldığı için aşağıda
    /// "Rule_" testleri gövdenin kendi kuralını her karar dalında tam teklifle sınar).
    ///
    /// Gövde yazıldı; sınıf düzeyindeki [Explicit] kaldırıldı. T1-T11, O1, O2 ve olumsuz testler değiştirilmedi.
    /// Tek başına koşmak için: tools\run-tests.ps1 -TestFilter "SweetSpot.Core.Tests.Rescue.AdaptiveRescuePolicyTests"
    ///
    /// "Hiçbir şey vermeyen politika başarısız olur": O1, hak edilen anda teklif üretmeyen gövdeyi kırmızıya çevirir.
    /// </summary>
    public sealed class AdaptiveRescuePolicyTests
    {
        private static IRescuePolicy Policy()
        {
            return new AdaptiveRescuePolicy();
        }

        [Test] public void T1_ExtraMovesWithinLimits() { RescuePolicyChecks.T1_ExtraMovesWithinLimits(Policy()); }

        [Test] public void T2_WonGetsNone() { RescuePolicyChecks.T2_WonGetsNone(Policy()); }

        [Test] public void T3_MovesLeftGetsNone() { RescuePolicyChecks.T3_MovesLeftGetsNone(Policy()); }

        [Test] public void T4_SecondRescueInTheSameAttemptGetsNone() { RescuePolicyChecks.T4_SecondRescueInTheSameAttemptGetsNone(Policy()); }

        [Test] public void T5_MoreThanHalfRemainingGetsNone() { RescuePolicyChecks.T5_MoreThanHalfRemainingGetsNone(Policy()); }

        [Test] public void T6_NoFreeRescueAboveTheNearMissThreshold() { RescuePolicyChecks.T6_NoFreeRescueAboveTheNearMissThreshold(Policy()); }

        [Test] public void T7_NoFreeRescueBelowTheFrustrationThreshold() { RescuePolicyChecks.T7_NoFreeRescueBelowTheFrustrationThreshold(Policy()); }

        [Test] public void T8_NoFreeRescueWhenTheWindowIsFull() { RescuePolicyChecks.T8_NoFreeRescueWhenTheWindowIsFull(Policy()); }

        [Test] public void T9_ReasonIsAlwaysFilled_AndMovesMatchKind() { RescuePolicyChecks.T9_ReasonIsAlwaysFilled_AndMovesMatchKind(Policy()); }

        [Test] public void T10_Purity_ThousandCallsGiveTheSameOffer() { RescuePolicyChecks.T10_Purity_ThousandCallsGiveTheSameOffer(Policy()); }

        [Test] public void T11_ExtremeTotalGoalUnitsDoNotThrow() { RescuePolicyChecks.T11_ExtremeTotalGoalUnitsDoNotThrow(Policy()); }

        /// <summary>O1 (olumlu): hak edilen anda bir şey verilmeli. İskelet burada kırmızıdır.</summary>
        [Test] public void O1_DeservedRescueIsOffered() { RescuePolicyChecks.O1_DeservedRescueIsOffered(Policy()); }

        [Test] public void O2_NotFrustratedGetsAdOrNone_WithAReason() { RescuePolicyChecks.O2_NotFrustratedGetsAdOrNone_WithAReason(Policy()); }

        // ---- olumsuz sözleşme maddeleri (verilmez): kural metnindeki "Verilmez" listesi, açık örneklerle ----

        [Test]
        public void Negative_WonIsNotRescued()
        {
            RescueContext c = new RescueContextBuilder().WithGoal(10, 0).Build();
            Assert.AreEqual(RescueKind.None, Policy().Decide(in c).Kind);
        }

        [Test]
        public void Negative_MovesLeftIsNotRescued()
        {
            RescueContext c = new RescueContextBuilder().WithMovesLeft(1).Build();
            Assert.AreEqual(RescueKind.None, Policy().Decide(in c).Kind);
        }

        [Test]
        public void Negative_MoreThanHalfRemainingIsNotRescued()
        {
            RescueContext c = new RescueContextBuilder().WithGoal(10, 6).Build();
            Assert.AreEqual(RescueKind.None, Policy().Decide(in c).Kind);
        }

        [Test]
        public void Negative_SecondRescueInTheSameAttemptIsNotGiven()
        {
            RescueContext c = new RescueContextBuilder().WithRescuesGrantedThisAttempt(1).Build();
            Assert.AreEqual(RescueKind.None, Policy().Decide(in c).Kind);
        }

        [Test]
        public void Negative_FreeIsNeverGivenWhenTheWindowIsFull()
        {
            RescueContext c = new RescueContextBuilder().WithFreeRescuesInWindow(RescueLimits.MaxFreeRescuesPerWindow).Build();
            Assert.AreNotEqual(RescueKind.Free, Policy().Decide(in c).Kind);
        }

        // ---- gövdenin kendi kuralı: her karar dalı tam teklifle (Kind, ExtraMoves, Reason) ----

        private static void AssertOffer(RescueContext c, RescueKind kind, int extraMoves, string reason)
        {
            RescueOffer offer = Policy().Decide(in c);
            Assert.AreEqual(kind, offer.Kind, offer.Reason);
            Assert.AreEqual(extraMoves, offer.ExtraMoves, offer.Reason);
            Assert.AreEqual(reason, offer.Reason);
        }

        /// <summary>O3 karşılığı: O1 bağlamı (kalan 2/10, eşikte, pencere boş, ücretli devam yok) → Free(2).</summary>
        [Test]
        public void Rule_Free_WhenFrustratedWindowOpenAndNoPaidContinueOnLevel()
        {
            AssertOffer(new RescueContextBuilder().Build(), RescueKind.Free, 2, "3 kayıp üst üste; hedefe 2 kaldı: ücretsiz +2 hamle");
        }

        [TestCase(1, 2)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        public void Rule_ExtraMovesFollowTheAbsoluteRemainingUnits(int remaining, int expectedMoves)
        {
            RescueContext c = new RescueContextBuilder().WithGoal(10, remaining).Build();
            RescueOffer offer = Policy().Decide(in c);
            Assert.AreEqual(RescueKind.Free, offer.Kind, offer.Reason);
            Assert.AreEqual(expectedMoves, offer.ExtraMoves);
        }

        [Test]
        public void Rule_PayerOnThisLevel_GetsRewardedAdInsteadOfFree()
        {
            AssertOffer(new RescueContextBuilder().WithPaidContinuesOnLevel(1).Build(), RescueKind.RewardedAd, 2, "Hedefe 2 kaldı: reklam izle, +2 hamle");
        }

        [Test]
        public void Rule_PayerNeverGetsFree_AcrossNearMissContexts()
        {
            foreach (int remaining in new[] { 1, 2, 3 })
            {
                foreach (int score in new[] { RescueLimits.FrustrationThreshold, 100 })
                {
                    RescueContext c = new RescueContextBuilder().WithGoal(10, remaining).WithFrustrationScore(score).WithPaidContinuesOnLevel(5).Build();
                    Assert.AreEqual(RescueKind.RewardedAd, Policy().Decide(in c).Kind, "kalan " + remaining + " puan " + score);
                }
            }
        }

        [Test]
        public void Rule_NotFrustrated_GetsRewardedAd()
        {
            AssertOffer(new RescueContextBuilder().WithFrustrationScore(RescueLimits.FrustrationThreshold - 1).Build(), RescueKind.RewardedAd, 2,
                "Hedefe 2 kaldı: reklam izle, +2 hamle");
        }

        [Test]
        public void Rule_WindowFull_GetsRewardedAd()
        {
            AssertOffer(new RescueContextBuilder().WithFreeRescuesInWindow(RescueLimits.MaxFreeRescuesPerWindow).Build(), RescueKind.RewardedAd, 2,
                "Hedefe 2 kaldı: reklam izle, +2 hamle");
        }

        [Test]
        public void Rule_WindowOneBelowTheLimit_StillGetsFree()
        {
            RescueContext c = new RescueContextBuilder().WithFreeRescuesInWindow(RescueLimits.MaxFreeRescuesPerWindow - 1).Build();
            Assert.AreEqual(RescueKind.Free, Policy().Decide(in c).Kind);
        }

        [Test]
        public void Rule_RemainingAtTheNearMissThreshold_IsStillANearMiss()
        {
            RescueContext c = new RescueContextBuilder().WithGoal(10, RescueLimits.NearMissUnits).WithPaidContinuesOnLevel(1).Build();
            AssertOffer(c, RescueKind.RewardedAd, 3, "Hedefe 3 kaldı: reklam izle, +3 hamle");
        }

        [Test]
        public void Rule_FarFromTheGoal_Declines()
        {
            AssertOffer(new RescueContextBuilder().WithGoal(100, RescueLimits.NearMissUnits + 1).Build(), RescueKind.None, 0, "hedefe 4 kaldı: kıl payı değil");
        }

        [Test]
        public void Rule_MoreThanHalfRemainingButNearMiss_Declines()
        {
            AssertOffer(new RescueContextBuilder().WithGoal(4, 3).Build(), RescueKind.None, 0, "hedefin yarısından fazlası kaldı");
        }

        [Test]
        public void Rule_Won_MovesLeft_SecondRescue_DeclineWithTheirReason()
        {
            AssertOffer(new RescueContextBuilder().WithGoal(10, 0).Build(), RescueKind.None, 0, "hedef tamamlandı");
            AssertOffer(new RescueContextBuilder().WithMovesLeft(1).Build(), RescueKind.None, 0, "hamle henüz bitmedi");
            AssertOffer(new RescueContextBuilder().WithRescuesGrantedThisAttempt(1).Build(), RescueKind.None, 0, "bu denemede telafi zaten verildi");
        }

        /// <summary>Tuzak (§4): deneme ya da kayıp sayısıyla artan telafi ücretli devamı yer. Telafi sayaçlarla büyümez.</summary>
        [Test]
        public void Rule_ExtraMovesDoNotGrowWithAttemptsOrLosses()
        {
            RescueContext c = new RescueContextBuilder().WithAttemptIndex(1000).WithConsecutiveLossesOnLevel(1000).WithConsecutiveLossesOverall(1000)
                .WithFrustrationScore(100).Build();
            RescueOffer offer = Policy().Decide(in c);
            Assert.AreEqual(RescueKind.Free, offer.Kind);
            Assert.AreEqual(2, offer.ExtraMoves);
        }

        /// <summary>Tuzak (§4): TotalGoalUnits ile bölme yok; dev hedefte kıl payı aynı biçimde okunur.</summary>
        [Test]
        public void Rule_HugeTotalGoal_NearMissIsAbsolute()
        {
            RescueContext c = new RescueContextBuilder().WithGoal(int.MaxValue, 2).Build();
            AssertOffer(c, RescueKind.Free, 2, "3 kayıp üst üste; hedefe 2 kaldı: ücretsiz +2 hamle");
        }
    }
}
