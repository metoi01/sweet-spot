using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rescue
{
    /// <summary>
    /// Tasarım belgesi §4 test tablosunun (T1-T11, O1-O3) denetimleri. Hem referans politikaların ortak parametreli testleri
    /// hem de Adaptive'in [Explicit] testleri aynı denetimleri çağırır; böylece Adaptive gövdesi yazılınca aynı ölçüt uygulanır.
    /// </summary>
    internal static class RescuePolicyChecks
    {
        /// <summary>Test ızgarası: toplam, kalan, hamle, telafi, pencere ve hayal kırıklığı uçlarını tarar.</summary>
        public static IEnumerable<RescueContext> Grid()
        {
            int[] totals = { 1, 2, 3, 4, 5, 10, 11, 100, 1000000, int.MaxValue };
            int[] movesLefts = { 0, 1, 5 };
            int[] granted = { 0, 1, 2 };
            int[] free = { 0, 1, 2, 3 };
            int[] frustration = { 0, 25, 49, 50, 51, 100 };
            int[] overall = { 0, 4 };
            foreach (int total in totals)
            {
                foreach (int remaining in Remainings(total))
                {
                    foreach (int movesLeft in movesLefts)
                    {
                        foreach (int g in granted)
                        {
                            foreach (int f in free)
                            {
                                foreach (int score in frustration)
                                {
                                    foreach (int o in overall)
                                    {
                                        yield return new RescueContextBuilder()
                                            .WithGoal(total, remaining)
                                            .WithMovesLeft(movesLeft)
                                            .WithRescuesGrantedThisAttempt(g)
                                            .WithFreeRescuesInWindow(f)
                                            .WithFrustrationScore(score)
                                            .WithConsecutiveLossesOverall(o)
                                            .Build();
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private static IEnumerable<int> Remainings(int total)
        {
            SortedSet<int> set = new SortedSet<int> { 0, 1, 2, 3, 4, total / 2, total / 2 + 1, total - 1, total };
            foreach (int v in set)
            {
                if (v >= 0 && v <= total) yield return v;
            }
        }

        private static void ForAll(IRescuePolicy policy, Func<RescueContext, bool> applies, Action<RescueContext, RescueOffer> check)
        {
            int visited = 0;
            foreach (RescueContext c in Grid())
            {
                if (!applies(c)) continue;
                visited++;
                check(c, policy.Decide(in c));
            }

            Assert.Greater(visited, 0, "ızgara bu koşulu hiç içermiyor; test bir şey ölçmüyor");
        }

        private static string Describe(RescueContext c)
        {
            return "[total=" + c.TotalGoalUnits + " remaining=" + c.RemainingGoalUnits + " movesLeft=" + c.MovesLeft
                + " granted=" + c.RescuesGrantedThisAttempt + " freeInWindow=" + c.FreeRescuesInWindow + " frustration=" + c.FrustrationScore + "]";
        }

        public static void T1_ExtraMovesWithinLimits(IRescuePolicy policy)
        {
            ForAll(policy, c => true, (c, o) =>
            {
                Assert.GreaterOrEqual(o.ExtraMoves, 0, Describe(c));
                Assert.LessOrEqual(o.ExtraMoves, RescueLimits.MaxExtraMoves, Describe(c));
            });
        }

        public static void T2_WonGetsNone(IRescuePolicy policy)
        {
            ForAll(policy, c => c.RemainingGoalUnits == 0, (c, o) => Assert.AreEqual(RescueKind.None, o.Kind, Describe(c)));
        }

        public static void T3_MovesLeftGetsNone(IRescuePolicy policy)
        {
            ForAll(policy, c => c.MovesLeft > 0, (c, o) => Assert.AreEqual(RescueKind.None, o.Kind, Describe(c)));
        }

        public static void T4_SecondRescueInTheSameAttemptGetsNone(IRescuePolicy policy)
        {
            ForAll(policy, c => c.RescuesGrantedThisAttempt >= 1, (c, o) => Assert.AreEqual(RescueKind.None, o.Kind, Describe(c)));
        }

        public static void T5_MoreThanHalfRemainingGetsNone(IRescuePolicy policy)
        {
            ForAll(policy, c => (long)c.RemainingGoalUnits * 2 > c.TotalGoalUnits, (c, o) => Assert.AreEqual(RescueKind.None, o.Kind, Describe(c)));
        }

        public static void T6_NoFreeRescueAboveTheNearMissThreshold(IRescuePolicy policy)
        {
            ForAll(policy, c => c.RemainingGoalUnits > RescueLimits.NearMissUnits, (c, o) => Assert.AreNotEqual(RescueKind.Free, o.Kind, Describe(c)));
        }

        public static void T7_NoFreeRescueBelowTheFrustrationThreshold(IRescuePolicy policy)
        {
            ForAll(policy, c => c.FrustrationScore < RescueLimits.FrustrationThreshold, (c, o) => Assert.AreNotEqual(RescueKind.Free, o.Kind, Describe(c)));
        }

        public static void T8_NoFreeRescueWhenTheWindowIsFull(IRescuePolicy policy)
        {
            ForAll(policy, c => c.FreeRescuesInWindow >= RescueLimits.MaxFreeRescuesPerWindow, (c, o) => Assert.AreNotEqual(RescueKind.Free, o.Kind, Describe(c)));
        }

        public static void T9_ReasonIsAlwaysFilled_AndMovesMatchKind(IRescuePolicy policy)
        {
            ForAll(policy, c => true, (c, o) =>
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(o.Reason), "Reason boş: " + Describe(c));
                if (o.Kind == RescueKind.None) Assert.AreEqual(0, o.ExtraMoves, Describe(c));
                else Assert.GreaterOrEqual(o.ExtraMoves, 1, Describe(c));
            });
        }

        public static void T10_Purity_ThousandCallsGiveTheSameOffer(IRescuePolicy policy)
        {
            RescueContext[] samples =
            {
                new RescueContextBuilder().Build(),
                new RescueContextBuilder().WithFrustrationScore(10).Build(),
                new RescueContextBuilder().WithGoal(10, 9).Build(),
                new RescueContextBuilder().WithMovesLeft(2).Build()
            };
            foreach (RescueContext c in samples)
            {
                RescueOffer first = policy.Decide(in c);
                for (int i = 0; i < 1000; i++) Assert.AreEqual(first, policy.Decide(in c), "çağrı " + i + " " + Describe(c));
            }
        }

        public static void T11_ExtremeTotalGoalUnitsDoNotThrow(IRescuePolicy policy)
        {
            foreach (int total in new[] { 1, 2, int.MaxValue - 1, int.MaxValue })
            {
                foreach (int remaining in new[] { 0, 1, total / 2, total - 1, total })
                {
                    RescueContext c = new RescueContextBuilder().WithGoal(total, remaining).Build();
                    Assert.DoesNotThrow(() => policy.Decide(in c), "toplam " + total + " kalan " + remaining);
                }
            }
        }

        /// <summary>O1: kıl payı + eşik + boş pencere + hamle bitti + telafi yok: bir şey verilmeli.</summary>
        public static void O1_DeservedRescueIsOffered(IRescuePolicy policy)
        {
            RescueContext c = new RescueContextBuilder()
                .WithGoal(10, 2)
                .WithFrustrationScore(RescueLimits.FrustrationThreshold)
                .WithFreeRescuesInWindow(0)
                .WithMovesLeft(0)
                .WithRescuesGrantedThisAttempt(0)
                .Build();
            RescueOffer offer = policy.Decide(in c);
            Assert.AreNotEqual(RescueKind.None, offer.Kind, "hak edilen anda teklif üretmeyen politika başarısızdır: " + offer.Reason);
            Assert.GreaterOrEqual(offer.ExtraMoves, 1);
        }

        /// <summary>O2: O1 ile aynı ama hayal kırıklığı eşiğin altında: ücretsiz verilemez; gerekçeli karar olmalı.</summary>
        public static void O2_NotFrustratedGetsAdOrNone_WithAReason(IRescuePolicy policy)
        {
            RescueContext c = new RescueContextBuilder()
                .WithGoal(10, 2)
                .WithFrustrationScore(RescueLimits.FrustrationThreshold - 1)
                .Build();
            RescueOffer offer = policy.Decide(in c);
            Assert.That(offer.Kind, Is.EqualTo(RescueKind.RewardedAd).Or.EqualTo(RescueKind.None), "Kind=" + offer.Kind);
            Assert.IsFalse(string.IsNullOrWhiteSpace(offer.Reason), "kararın gerekçesi olmalı");
        }

        /// <summary>O3: politikanın kendi kuralına göre tam teklif, O1 bağlamında.</summary>
        public static void O3_ExactOfferForTheO1Context(IRescuePolicy policy, RescueKind kind, int extraMoves)
        {
            RescueContext c = new RescueContextBuilder().Build();
            RescueOffer offer = policy.Decide(in c);
            Assert.AreEqual(kind, offer.Kind, offer.Reason);
            Assert.AreEqual(extraMoves, offer.ExtraMoves);
            Assert.IsFalse(string.IsNullOrWhiteSpace(offer.Reason));
        }
    }
}
