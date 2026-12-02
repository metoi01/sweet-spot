using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// PolicyReplay elle kurulmuş kayıtlarla, Core'daki GERÇEK politikalarla. Kayıtlarda N = 5 (E_max = 10) ve
    /// choices: p_ad = 0,5; r_ad = 0,1; b_near = 0,5; b_far = 0,05. "Kabul" sayısı 0,1 (kabul eder), 0,99 (reddeder).
    /// </summary>
    public sealed class PolicyReplayTests
    {
        private static readonly ReplayChoices Choices = new ReplayChoices(0.5, 0.1, 0.5, 0.05);

        // 2 ardışık kayıp + pencere boş: LossStreakSignals puanı 50 = eşik; FrustrationGated ücretsiz telafi verir.
        private static readonly AttemptHistory Frustrated = new AttemptHistory(0, 2, 2, 0, 0, 0);
        private static readonly AttemptHistory Fresh = AttemptHistory.First;

        private static PolicyReplay Replay(IRescuePolicy p)
        {
            return new PolicyReplay(p, new LossStreakSignals());
        }

        [Test]
        public void FreeRescue_WinsWhenMinExtraWithinRescueMoves()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0));
            Assert.AreEqual(3, rec.MinExtraMovesToWin);
            ReplayOutcome o = Replay(new FrustrationGatedPolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.99);
            Assert.AreEqual(RescueKind.Free, o.OfferedKind);
            Assert.AreEqual(3, o.OfferedMoves);
            Assert.IsTrue(o.RescueGranted, "ücretsiz telafi p_ad'ye bakmadan kabul edilir");
            Assert.AreEqual(3, o.RescueMoves);
            Assert.IsTrue(o.Won);
            Assert.IsTrue(o.WonByRescue);
            Assert.IsFalse(o.ContinueOffered, "telafiyle kazanılınca devam sunulmaz");
            Assert.AreEqual(3, o.ExtraMoves);
            Assert.AreEqual(0.0, o.Revenue, 0.0);
        }

        [Test]
        public void PaidContinue_WinsWhenMinExtraWithinN()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0));
            ReplayOutcome o = Replay(new NoRescuePolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.1);
            Assert.AreEqual(RescueKind.None, o.OfferedKind);
            Assert.IsTrue(o.ContinueOffered);
            Assert.IsTrue(o.ContinueTaken, "kıl payı (kalan 2 <= 3): 0,1 < b_near 0,5");
            Assert.IsTrue(o.WonByContinue);
            Assert.AreEqual(5, o.ExtraMoves);
            Assert.AreEqual(1.0, o.Revenue, 0.0, "ücretli devam = 1 birim");
        }

        [Test]
        public void PaidContinue_DeclinedWhenUnitAtOrAboveProbability()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0));
            ReplayOutcome o = Replay(new NoRescuePolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.5);
            Assert.IsTrue(o.ContinueOffered);
            Assert.IsFalse(o.ContinueTaken, "0,5 < 0,5 değil: alınmaz");
            Assert.IsFalse(o.Won);
            Assert.AreEqual(0.0, o.Revenue, 0.0);
            Assert.AreEqual(0, o.ExtraMoves);
        }

        [Test]
        public void RescuePlusContinue_AreSummed_RescueThenContinueWinsAtExactlyEight()
        {
            // Kazanmak için 8 ek hamle gerek: telafi (3) + devam (5) = 8 yeter; tek başına devam (5) yetmez.
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 3, 3, 3, 3, 2, 2, 2, 2, 0));
            Assert.AreEqual(8, rec.MinExtraMovesToWin);

            ReplayOutcome gated = Replay(new FrustrationGatedPolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.1);
            Assert.IsTrue(gated.RescueGranted);
            Assert.IsFalse(gated.WonByRescue, "8 > 3");
            Assert.IsTrue(gated.ContinueTaken);
            Assert.AreEqual(8, gated.ExtraMoves, "e = R + N = 3 + 5");
            Assert.IsTrue(gated.Won);
            Assert.IsTrue(gated.WonByContinue);
            Assert.AreEqual(1.0, gated.Revenue, 0.0);

            ReplayOutcome none = Replay(new NoRescuePolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.1);
            Assert.IsTrue(none.ContinueTaken);
            Assert.AreEqual(5, none.ExtraMoves);
            Assert.IsFalse(none.Won, "yalnız devam (5) 8 hamleye yetmez");
            Assert.AreEqual(1.0, none.Revenue, 0.0, "devam alındı ve yine de kaybedildi: gelir 1");
        }

        [Test]
        public void RescuePlusContinue_StillLostWhenSumBelowRequirement()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 3, 3, 3, 3, 3, 3, 3, 3, 3, 0));
            Assert.AreEqual(9, rec.MinExtraMovesToWin);
            ReplayOutcome o = Replay(new FrustrationGatedPolicy()).Replay(rec, Frustrated, Choices, 0.99, 0.1);
            Assert.AreEqual(8, o.ExtraMoves);
            Assert.IsFalse(o.Won);
        }

        [Test]
        public void SecondOfferState_IsReadFromRemainingByExtraAtR()
        {
            // Telafisiz durumda kalan 6 (uzak: b_far 0,05); 3 ek hamleden sonra kalan 3 (kıl payı: b_near 0,5).
            // Kazanılamayan kayıt (min -1). Sabit Free(3) veren politika: ikinci teklif remainingByExtra[3] = 3'ten okunmalı.
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 6, 5, 4, 3, 3, 3, 3, 3, 3, 3, 3), total: 10);
            Assert.AreEqual(-1, rec.MinExtraMovesToWin);
            StubPolicy giveThree = new StubPolicy("Give3", c => RescueOffer.Free(3, "test"));

            ReplayOutcome withRescue = Replay(giveThree).Replay(rec, Fresh, Choices, 0.99, 0.1);
            Assert.IsTrue(withRescue.RescueGranted);
            Assert.IsTrue(withRescue.ContinueTaken, "telafi sonrası kalan 3 <= 3: b_near = 0,5 > 0,1");

            ReplayOutcome withoutRescue = Replay(new NoRescuePolicy()).Replay(rec, Fresh, Choices, 0.99, 0.1);
            Assert.IsFalse(withoutRescue.ContinueTaken, "telafisiz kalan 6 > 3: b_far = 0,05 < 0,1");
        }

        [Test]
        public void FarState_UsesFarProbability()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 8), total: 10);
            Assert.IsFalse(Replay(new NoRescuePolicy()).Replay(rec, Fresh, Choices, 0.99, 0.1).ContinueTaken);
            Assert.IsTrue(Replay(new NoRescuePolicy()).Replay(rec, Fresh, Choices, 0.99, 0.01).ContinueTaken);
        }

        [Test]
        public void RewardedAd_AcceptedWithProbability_PaysAdValue_AndCanWin()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 0));
            ReplayOutcome accepted = Replay(new RewardedAdRescuePolicy()).Replay(rec, Fresh, Choices, 0.1, 0.99);
            Assert.AreEqual(RescueKind.RewardedAd, accepted.OfferedKind);
            Assert.IsTrue(accepted.RescueGranted);
            Assert.IsTrue(accepted.WonByRescue);
            Assert.AreEqual(0.1, accepted.Revenue, 1e-12, "reklam geliri = r_ad");
            Assert.IsFalse(accepted.ContinueOffered);

            ReplayOutcome refused = Replay(new RewardedAdRescuePolicy()).Replay(rec, Fresh, Choices, 0.9, 0.1);
            Assert.AreEqual(RescueKind.RewardedAd, refused.OfferedKind, "teklif yapıldı");
            Assert.IsFalse(refused.RescueGranted, "0,9 >= p_ad: reddedildi");
            Assert.IsTrue(refused.ContinueTaken, "reddedilen reklamdan sonra ücretli devam yine sunulur");
            Assert.IsTrue(refused.WonByContinue);
            Assert.AreEqual(1.0, refused.Revenue, 0.0);
        }

        [Test]
        public void ContinueZero_ContinueIsNeverOffered_ButRescueStillWorks()
        {
            SimRecord stuck = TestRecords.Lost("04", "Greedy", 1, TestRecords.Pad(0, 4));
            Assert.AreEqual(0, stuck.ContinueMoves);
            ReplayOutcome none = Replay(new NoRescuePolicy()).Replay(stuck, Frustrated, Choices, 0.0, 0.0);
            Assert.IsFalse(none.ContinueOffered, "continue: 0 seviyede devam sunulmaz");
            Assert.IsFalse(none.ContinueTaken);
            Assert.IsFalse(none.Won);
            Assert.AreEqual(0.0, none.Revenue, 0.0);

            SimRecord winnable = TestRecords.Lost("04", "Greedy", 2, TestRecords.Pad(0, 2, 1, 0));
            ReplayOutcome rescued = Replay(new FrustrationGatedPolicy()).Replay(winnable, Frustrated, Choices, 0.0, 0.0);
            Assert.IsTrue(rescued.WonByRescue);
            Assert.IsFalse(rescued.ContinueOffered);
        }

        [Test]
        public void ContinueZero_WithoutRescue_RecordStaysLostWithoutRevenue()
        {
            SimRecord rec = TestRecords.Lost("04", "Greedy", 1, TestRecords.Pad(0, 2, 1, 0));
            ReplayOutcome o = Replay(new NoRescuePolicy()).Replay(rec, Fresh, Choices, 0.0, 0.0);
            Assert.IsFalse(o.Won, "N = 0: ek hamle yok, politikasız kayıp kayıptır");
            Assert.AreEqual(0, o.ExtraMoves);
        }

        [Test]
        public void WonRecord_NeverCallsPolicy()
        {
            SimRecord rec = TestRecords.Won("03", "Greedy", 1);
            ReplayOutcome o = Replay(new ThrowingPolicy()).Replay(rec, Frustrated, Choices, 0.0, 0.0);
            Assert.IsTrue(o.Won);
            Assert.IsTrue(o.BaseWon);
            Assert.AreEqual(RescueKind.None, o.OfferedKind);
            Assert.IsFalse(o.ContinueOffered);
            Assert.AreEqual(0.0, o.Revenue, 0.0);
        }

        [Test]
        public void PolicyDeclined_FrustrationBelowThreshold_FallsBackToContinue()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0));
            ReplayOutcome o = Replay(new FrustrationGatedPolicy()).Replay(rec, Fresh, Choices, 0.0, 0.1);
            Assert.AreEqual(RescueKind.None, o.OfferedKind);
            Assert.IsFalse(o.RescueGranted);
            Assert.IsTrue(o.ContinueTaken);
        }

        [Test]
        public void PolicyDeclined_WindowFull_FrustratedButNoFreeRescue()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0));
            AttemptHistory full = new AttemptHistory(0, 2, 2, RescueLimits.MaxFreeRescuesPerWindow, 0, 0);
            ReplayOutcome o = Replay(new FrustrationGatedPolicy()).Replay(rec, full, Choices, 0.0, 0.99);
            Assert.AreEqual(RescueKind.None, o.OfferedKind);
        }

        [Test]
        public void PolicySeesTheSameContextAPlayerWouldSee()
        {
            SimRecord rec = TestRecords.Lost("07", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0), total: 12, moves: 18);
            SpyPolicy spy = new SpyPolicy(new FrustrationGatedPolicy());
            AttemptHistory history = new AttemptHistory(4, 3, 5, 1, 2, 1);
            Replay(spy).Replay(rec, history, Choices, 0.0, 0.99);
            Assert.AreEqual(1, spy.Calls);
            RescueContext c = spy.Last;
            Assert.AreEqual("07", c.LevelId);
            Assert.AreEqual(18, c.TotalMoves);
            Assert.AreEqual(0, c.MovesLeft);
            Assert.AreEqual(12, c.TotalGoalUnits);
            Assert.AreEqual(2, c.RemainingGoalUnits);
            Assert.AreEqual(4, c.AttemptIndex);
            Assert.AreEqual(3, c.ConsecutiveLossesOnLevel);
            Assert.AreEqual(5, c.ConsecutiveLossesOverall);
            Assert.AreEqual(0, c.RescuesGrantedThisAttempt);
            Assert.AreEqual(1, c.FreeRescuesInWindow);
            Assert.AreEqual(1, c.PaidContinuesOnLevel);
            Assert.AreEqual(new LossStreakSignals().FrustrationScore(5, 2), c.FrustrationScore);
        }

        [Test]
        public void OfferIsClampedToMaxExtraMoves_LikeTheSession()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0));
            StubPolicy greedy = new StubPolicy("Give99", c => RescueOffer.Free(99, "test"));
            ReplayOutcome o = Replay(greedy).Replay(rec, Fresh, Choices, 0.0, 0.99);
            Assert.AreEqual(RescueLimits.MaxExtraMoves, o.OfferedMoves);
            Assert.AreEqual(RescueLimits.MaxExtraMoves, o.RescueMoves);
        }

        [Test]
        public void CelebrationMoments_UseAsilPlusByExtra_AtTotalExtraMoves()
        {
            // Asıl: derinlik 2, 1 booster. e = 3: derinlik ByExtra[3] = 3 -> max(2,3) = 3 (eşik) ; booster 1 + 2 = 3 ; kazanma 1.
            int[] depthBy = TestRecords.Pad(5, 0, 0, 1, 3);
            int[] boostBy = TestRecords.Pad(5, 0, 0, 1, 2);
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 2, 1, 1, 0), depth: 2, boosters: 1, depthByExtra: depthBy, boostersByExtra: boostBy);
            ReplayOutcome o = Replay(new FrustrationGatedPolicy()).Replay(rec, Frustrated, Choices, 0.0, 0.99);
            Assert.AreEqual(3, o.ExtraMoves);
            Assert.AreEqual(5, o.CelebrationMoments, "1 (kaskad >= 3) + 3 booster + 1 kazanma");
        }

        [Test]
        public void CelebrationMoments_OnlyBaseValues_WhenNoExtraMoves()
        {
            int[] depthBy = TestRecords.Pad(5, 0, 0, 1, 3);
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 8), depth: 2, boosters: 1, depthByExtra: depthBy);
            ReplayOutcome o = Replay(new NoRescuePolicy()).Replay(rec, Fresh, Choices, 0.0, 0.99);
            Assert.AreEqual(0, o.ExtraMoves);
            Assert.AreEqual(1, o.CelebrationMoments, "yalnız 1 booster; derinlik 2 < 3; kayıp");
        }

        [Test]
        public void PaidContinue_IsOfferedAfterEveryReferencePolicy()
        {
            SimRecord rec = TestRecords.Lost("03", "Greedy", 1, TestRecords.Pad(5, 3));
            IRescuePolicy[] all =
            {
                new NoRescuePolicy(), new FixedExtraMovesPolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy(), new AdaptiveRescuePolicy()
            };
            for (int i = 0; i < all.Length; i++)
            {
                ReplayOutcome o = Replay(all[i]).Replay(rec, Frustrated, Choices, 0.99, 0.99);
                Assert.IsTrue(o.ContinueOffered, all[i].Name + ": ücretli devam hiçbir politikada kaldırılmaz");
            }
        }
    }
}
