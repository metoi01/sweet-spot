using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rescue
{
    /// <summary>Referans politikaların sınır değerleri ve gerekçe metinleri (ortak T/O testlerine ek).</summary>
    public sealed class ReferencePolicyTests
    {
        private static RescueContextBuilder Near() { return new RescueContextBuilder().WithGoal(20, 2); }

        [Test]
        public void NoRescue_AlwaysDeclines_WithAReason()
        {
            NoRescuePolicy policy = new NoRescuePolicy();
            RescueContext c = Near().Build();
            RescueOffer offer = policy.Decide(in c);
            Assert.AreEqual(RescueKind.None, offer.Kind);
            Assert.AreEqual("None", policy.Name);
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        public void Fixed_NearMissBoundary(int remaining, bool offered)
        {
            RescueContext c = new RescueContextBuilder().WithGoal(20, remaining).Build();
            Assert.AreEqual(offered, new FixedExtraMovesPolicy().Decide(in c).Kind == RescueKind.Free);
        }

        [Test]
        public void Fixed_IgnoresFrustrationAndWindow_ByDesign()
        {
            // Kar koruma kısıtı (2)'yi bilerek çiğner: tabandır, ürün adayı değildir.
            RescueContext c = Near().WithFrustrationScore(0).WithFreeRescuesInWindow(9).Build();
            RescueOffer offer = new FixedExtraMovesPolicy().Decide(in c);
            Assert.AreEqual(RescueKind.Free, offer.Kind);
            Assert.AreEqual(3, offer.ExtraMoves);
        }

        [Test]
        public void Fixed_SmallTotal_StillGivesFreeWhenTheNearMissRuleHolds()
        {
            // Tutarlılık notu: Total = 4, Remaining = 3 için Fixed Free(3) verir; bu onun tanımıdır.
            RescueContext c = new RescueContextBuilder().WithGoal(4, 3).Build();
            Assert.AreEqual(RescueKind.Free, new FixedExtraMovesPolicy().Decide(in c).Kind);
            Assert.AreEqual(RescueKind.RewardedAd, new RewardedAdRescuePolicy().Decide(in c).Kind);
        }

        [TestCase(48, false)]
        [TestCase(49, false)]
        [TestCase(50, true)]
        [TestCase(51, true)]
        public void Gated_FrustrationThresholdBoundary(int score, bool free)
        {
            RescueContext c = Near().WithFrustrationScore(score).Build();
            Assert.AreEqual(free, new FrustrationGatedPolicy().Decide(in c).Kind == RescueKind.Free);
        }

        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        public void Gated_WindowBoundary(int freeInWindow, bool free)
        {
            RescueContext c = Near().WithFreeRescuesInWindow(freeInWindow).Build();
            Assert.AreEqual(free, new FrustrationGatedPolicy().Decide(in c).Kind == RescueKind.Free);
        }

        [Test]
        public void Gated_RequiresTheNearMiss_EvenWhenFrustratedAndWindowIsEmpty()
        {
            RescueContext c = new RescueContextBuilder().WithGoal(20, 4).WithFrustrationScore(100).WithFreeRescuesInWindow(0).Build();
            Assert.AreEqual(RescueKind.None, new FrustrationGatedPolicy().Decide(in c).Kind);
        }

        [Test]
        public void RewardedAd_NeverGivesFree_AndRequiresTheNearMiss()
        {
            RescueContext near = Near().WithFrustrationScore(100).Build();
            Assert.AreEqual(RescueKind.RewardedAd, new RewardedAdRescuePolicy().Decide(in near).Kind);
            RescueContext far = new RescueContextBuilder().WithGoal(20, 4).Build();
            Assert.AreEqual(RescueKind.None, new RewardedAdRescuePolicy().Decide(in far).Kind);
        }

        [Test]
        public void AllReferencePolicies_NeverRescueTwiceInAnAttempt()
        {
            RescueContext c = Near().WithRescuesGrantedThisAttempt(1).Build();
            Assert.AreEqual(RescueKind.None, new FixedExtraMovesPolicy().Decide(in c).Kind);
            Assert.AreEqual(RescueKind.None, new FrustrationGatedPolicy().Decide(in c).Kind);
            Assert.AreEqual(RescueKind.None, new RewardedAdRescuePolicy().Decide(in c).Kind);
        }

        [Test]
        public void Reasons_SayTheRuleOutLoud_LikeTheDesignDocumentExamples()
        {
            RescueContext c = Near().WithConsecutiveLossesOverall(3).WithFrustrationScore(75).Build();
            Assert.AreEqual("3 kayıp üst üste; hedefe 2 kaldı: ücretsiz +3 hamle", new FrustrationGatedPolicy().Decide(in c).Reason);
            Assert.AreEqual("Hedefe 2 kaldı: reklam izle, +3 hamle", new RewardedAdRescuePolicy().Decide(in c).Reason);
            Assert.AreEqual("Hedefe 2 kaldı: ücretsiz +3 hamle", new FixedExtraMovesPolicy().Decide(in c).Reason);
        }

        [Test]
        public void DeclineReasons_ExplainWhyNothingWasGiven()
        {
            RescueContext won = new RescueContextBuilder().WithGoal(10, 0).Build();
            RescueContext moves = Near().WithMovesLeft(2).Build();
            RescueContext again = Near().WithRescuesGrantedThisAttempt(1).Build();
            RescueContext far = new RescueContextBuilder().WithGoal(20, 9).Build();
            RescueContext calm = Near().WithFrustrationScore(10).Build();
            RescueContext full = Near().WithFreeRescuesInWindow(2).Build();
            StringAssert.Contains("tamamlandı", new FixedExtraMovesPolicy().Decide(in won).Reason);
            StringAssert.Contains("bitmedi", new FixedExtraMovesPolicy().Decide(in moves).Reason);
            StringAssert.Contains("zaten verildi", new FixedExtraMovesPolicy().Decide(in again).Reason);
            StringAssert.Contains("kıl payı değil", new FixedExtraMovesPolicy().Decide(in far).Reason);
            StringAssert.Contains("hedefe 9 kaldı", new FixedExtraMovesPolicy().Decide(in far).Reason);
            StringAssert.Contains("eşiğinin altında", new FrustrationGatedPolicy().Decide(in calm).Reason);
            StringAssert.Contains("sınırına ulaşıldı", new FrustrationGatedPolicy().Decide(in full).Reason);
        }

        [Test]
        public void Reasons_AreCultureIndependent()
        {
            RescueContext c = Near().WithConsecutiveLossesOverall(1234).WithFrustrationScore(75).Build();
            string baseline = new FrustrationGatedPolicy().Decide(in c).Reason;
            using (new CultureScope("tr-TR"))
            {
                Assert.AreEqual(baseline, new FrustrationGatedPolicy().Decide(in c).Reason);
            }

            StringAssert.Contains("1234 kayıp", baseline, "binlik ayırıcı olmamalı");
        }

        [Test]
        public void PolicyNames_AreStable()
        {
            Assert.AreEqual("FixedExtraMoves", new FixedExtraMovesPolicy().Name);
            Assert.AreEqual("FrustrationGated", new FrustrationGatedPolicy().Name);
            Assert.AreEqual("RewardedAd", new RewardedAdRescuePolicy().Name);
            Assert.AreEqual("Adaptive", new AdaptiveRescuePolicy().Name);
        }
    }
}
