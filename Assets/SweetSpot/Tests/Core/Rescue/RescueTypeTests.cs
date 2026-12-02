using System;
using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rescue
{
    public sealed class RescueOfferTests
    {
        [Test]
        public void Decline_HasNoMoves_AndAReason()
        {
            RescueOffer offer = RescueOffer.Decline("hedefin yarısından fazlası kaldı");
            Assert.AreEqual(RescueKind.None, offer.Kind);
            Assert.AreEqual(0, offer.ExtraMoves);
            Assert.AreEqual("hedefin yarısından fazlası kaldı", offer.Reason);
        }

        [Test]
        public void FreeAndAd_CarryKindMovesAndReason()
        {
            RescueOffer free = RescueOffer.Free(3, "ücretsiz");
            RescueOffer ad = RescueOffer.RewardedAd(2, "reklam");
            Assert.AreEqual(RescueKind.Free, free.Kind);
            Assert.AreEqual(3, free.ExtraMoves);
            Assert.AreEqual(RescueKind.RewardedAd, ad.Kind);
            Assert.AreEqual(2, ad.ExtraMoves);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void EmptyReason_IsRejectedByEveryFactory(string reason)
        {
            Assert.Throws<ArgumentException>(() => RescueOffer.Decline(reason));
            Assert.Throws<ArgumentException>(() => RescueOffer.Free(3, reason));
            Assert.Throws<ArgumentException>(() => RescueOffer.RewardedAd(3, reason));
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void NonPositiveMoves_AreRejected(int moves)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RescueOffer.Free(moves, "x"));
            Assert.Throws<ArgumentOutOfRangeException>(() => RescueOffer.RewardedAd(moves, "x"));
        }

        [Test]
        public void WithExtraMoves_ChangesOnlyTheMoves_AndLeavesDeclineAlone()
        {
            RescueOffer clamped = RescueOffer.Free(99, "neden").WithExtraMoves(5);
            Assert.AreEqual(RescueKind.Free, clamped.Kind);
            Assert.AreEqual(5, clamped.ExtraMoves);
            Assert.AreEqual("neden", clamped.Reason);
            RescueOffer decline = RescueOffer.Decline("hayır");
            Assert.AreEqual(decline, decline.WithExtraMoves(7));
        }

        [Test]
        public void Equality_UsesKindMovesAndReason()
        {
            Assert.AreEqual(RescueOffer.Free(3, "a"), RescueOffer.Free(3, "a"));
            Assert.AreNotEqual(RescueOffer.Free(3, "a"), RescueOffer.Free(3, "b"));
            Assert.AreNotEqual(RescueOffer.Free(3, "a"), RescueOffer.RewardedAd(3, "a"));
            Assert.AreEqual(RescueOffer.Free(3, "a").GetHashCode(), RescueOffer.Free(3, "a").GetHashCode());
        }
    }

    public sealed class RescueContextTests
    {
        private static RescueContext Make(int totalMoves = 20, int movesLeft = 0, int total = 10, int remaining = 2, int attempt = 0,
            int lossLevel = 0, int lossOverall = 0, int granted = 0, int free = 0, int paid = 0, int frustration = 0)
        {
            return new RescueContext("lvl", totalMoves, movesLeft, total, remaining, attempt, lossLevel, lossOverall, granted, free, paid, frustration);
        }

        [Test]
        public void ValidArguments_AreStored()
        {
            RescueContext c = new RescueContext("lvl", 20, 0, 10, 2, 3, 2, 4, 0, 1, 2, 55);
            Assert.AreEqual("lvl", c.LevelId);
            Assert.AreEqual(20, c.TotalMoves);
            Assert.AreEqual(0, c.MovesLeft);
            Assert.AreEqual(10, c.TotalGoalUnits);
            Assert.AreEqual(2, c.RemainingGoalUnits);
            Assert.AreEqual(3, c.AttemptIndex);
            Assert.AreEqual(2, c.ConsecutiveLossesOnLevel);
            Assert.AreEqual(4, c.ConsecutiveLossesOverall);
            Assert.AreEqual(0, c.RescuesGrantedThisAttempt);
            Assert.AreEqual(1, c.FreeRescuesInWindow);
            Assert.AreEqual(2, c.PaidContinuesOnLevel);
            Assert.AreEqual(55, c.FrustrationScore);
        }

        [Test]
        public void InvalidArguments_ThrowArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(totalMoves: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(movesLeft: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(total: 0, remaining: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(remaining: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(total: 10, remaining: 11));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(attempt: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(lossLevel: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(lossOverall: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(granted: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(free: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(paid: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(frustration: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Make(frustration: 101));
            Assert.Throws<ArgumentNullException>(() => new RescueContext(null, 20, 0, 10, 2, 0, 0, 0, 0, 0, 0, 0));
        }

        [Test]
        public void BoundaryValues_AreAccepted()
        {
            Assert.DoesNotThrow(() => Make(remaining: 0));
            Assert.DoesNotThrow(() => Make(remaining: 10));
            Assert.DoesNotThrow(() => Make(frustration: 0));
            Assert.DoesNotThrow(() => Make(frustration: 100));
            Assert.DoesNotThrow(() => Make(total: int.MaxValue, remaining: int.MaxValue));
        }

        [Test]
        public void Builder_DefaultsToTheNearMissContext()
        {
            RescueContext c = new RescueContextBuilder().Build();
            Assert.AreEqual(10, c.TotalGoalUnits);
            Assert.AreEqual(2, c.RemainingGoalUnits);
            Assert.AreEqual(0, c.MovesLeft);
            Assert.AreEqual(0, c.RescuesGrantedThisAttempt);
            Assert.AreEqual(0, c.FreeRescuesInWindow);
            Assert.GreaterOrEqual(c.FrustrationScore, RescueLimits.FrustrationThreshold);
        }
    }

    public sealed class LossStreakSignalsTests
    {
        private readonly LossStreakSignals signals = new LossStreakSignals();

        [TestCase(0, 0, 0)]
        [TestCase(1, 0, 25)]
        [TestCase(0, 1, 10)]
        [TestCase(2, 1, 60)]
        [TestCase(3, 1, 85)]
        [TestCase(4, 0, 100)]
        [TestCase(3, 3, 100)]
        [TestCase(1000, 1000, 100)]
        [TestCase(int.MaxValue, int.MaxValue, 100)]
        public void Score_IsMin100Of25PerLossPlus10PerNearMiss(int losses, int nearMisses, int expected)
        {
            Assert.AreEqual(expected, signals.FrustrationScore(losses, nearMisses));
        }

        [Test]
        public void NegativeInputs_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => signals.FrustrationScore(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => signals.FrustrationScore(0, -1));
        }

        [Test]
        public void RescueLimits_AreTheDocumentedAssumptions()
        {
            Assert.AreEqual(5, RescueLimits.MaxExtraMoves);
            Assert.AreEqual(1, RescueLimits.MaxRescuesPerAttempt);
            Assert.AreEqual(10, RescueLimits.Window);
            Assert.AreEqual(2, RescueLimits.MaxFreeRescuesPerWindow);
            Assert.AreEqual(3, RescueLimits.NearMissUnits);
            Assert.AreEqual(50, RescueLimits.FrustrationThreshold);
        }
    }
}
