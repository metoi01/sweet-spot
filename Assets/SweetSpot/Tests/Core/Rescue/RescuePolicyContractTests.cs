using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Core.Tests.Rescue
{
    /// <summary>
    /// Referans politikaların ortak, parametreli testleri (tasarım belgesi §4 "Politika x test tablosu").
    /// Her test yalnız tabloda ✓ olan politikalar için üretilir; "—" olanlar hiç üretilmez (atlanmış test sayılmaz).
    /// Adaptive'in testleri <see cref="AdaptiveRescuePolicyTests"/> içinde, [Explicit].
    /// </summary>
    public sealed class RescuePolicyContractTests
    {
        private sealed class Row
        {
            public Row(string name, Func<IRescuePolicy> create, bool t5, bool t78, bool o1, bool o2, RescueKind o3Kind, int o3Extra)
            {
                Name = name;
                Create = create;
                T5 = t5;
                T78 = t78;
                O1 = o1;
                O2 = o2;
                O3Kind = o3Kind;
                O3Extra = o3Extra;
            }

            public string Name { get; }

            public Func<IRescuePolicy> Create { get; }

            public bool T5 { get; }

            public bool T78 { get; }

            public bool O1 { get; }

            public bool O2 { get; }

            public RescueKind O3Kind { get; }

            public int O3Extra { get; }
        }

        // Tablo: T1-T4, T6, T9-T11 hepsinde; T5 yalnız None; T7-T8 Fixed'de yok; O1 None'da yok; O2 Fixed'de yok; O3 hepsinde.
        private static readonly Row[] Rows =
        {
            new Row("None", () => new NoRescuePolicy(), true, true, false, true, RescueKind.None, 0),
            new Row("FixedExtraMoves", () => new FixedExtraMovesPolicy(), false, false, true, false, RescueKind.Free, 3),
            new Row("FrustrationGated", () => new FrustrationGatedPolicy(), false, true, true, true, RescueKind.Free, 3),
            new Row("RewardedAd", () => new RewardedAdRescuePolicy(), false, true, true, true, RescueKind.RewardedAd, 3)
        };

        private static IEnumerable<TestCaseData> Cases(Func<Row, bool> applies)
        {
            foreach (Row row in Rows)
            {
                if (applies(row)) yield return new TestCaseData(row.Create).SetName(row.Name);
            }
        }

        private static IEnumerable<TestCaseData> All() { return Cases(r => true); }

        private static IEnumerable<TestCaseData> T5Cases() { return Cases(r => r.T5); }

        private static IEnumerable<TestCaseData> T78Cases() { return Cases(r => r.T78); }

        private static IEnumerable<TestCaseData> O1Cases() { return Cases(r => r.O1); }

        private static IEnumerable<TestCaseData> O2Cases() { return Cases(r => r.O2); }

        private static IEnumerable<TestCaseData> O3Cases()
        {
            foreach (Row row in Rows) yield return new TestCaseData(row.Create, row.O3Kind, row.O3Extra).SetName(row.Name);
        }

        [TestCaseSource(nameof(All))]
        public void T1_ExtraMovesWithinLimits(Func<IRescuePolicy> create) { RescuePolicyChecks.T1_ExtraMovesWithinLimits(create()); }

        [TestCaseSource(nameof(All))]
        public void T2_WonGetsNone(Func<IRescuePolicy> create) { RescuePolicyChecks.T2_WonGetsNone(create()); }

        [TestCaseSource(nameof(All))]
        public void T3_MovesLeftGetsNone(Func<IRescuePolicy> create) { RescuePolicyChecks.T3_MovesLeftGetsNone(create()); }

        [TestCaseSource(nameof(All))]
        public void T4_SecondRescueInTheSameAttemptGetsNone(Func<IRescuePolicy> create) { RescuePolicyChecks.T4_SecondRescueInTheSameAttemptGetsNone(create()); }

        [TestCaseSource(nameof(T5Cases))]
        public void T5_MoreThanHalfRemainingGetsNone(Func<IRescuePolicy> create) { RescuePolicyChecks.T5_MoreThanHalfRemainingGetsNone(create()); }

        [TestCaseSource(nameof(All))]
        public void T6_NoFreeRescueAboveTheNearMissThreshold(Func<IRescuePolicy> create) { RescuePolicyChecks.T6_NoFreeRescueAboveTheNearMissThreshold(create()); }

        [TestCaseSource(nameof(T78Cases))]
        public void T7_NoFreeRescueBelowTheFrustrationThreshold(Func<IRescuePolicy> create) { RescuePolicyChecks.T7_NoFreeRescueBelowTheFrustrationThreshold(create()); }

        [TestCaseSource(nameof(T78Cases))]
        public void T8_NoFreeRescueWhenTheWindowIsFull(Func<IRescuePolicy> create) { RescuePolicyChecks.T8_NoFreeRescueWhenTheWindowIsFull(create()); }

        [TestCaseSource(nameof(All))]
        public void T9_ReasonIsAlwaysFilled_AndMovesMatchKind(Func<IRescuePolicy> create) { RescuePolicyChecks.T9_ReasonIsAlwaysFilled_AndMovesMatchKind(create()); }

        [TestCaseSource(nameof(All))]
        public void T10_Purity_ThousandCallsGiveTheSameOffer(Func<IRescuePolicy> create) { RescuePolicyChecks.T10_Purity_ThousandCallsGiveTheSameOffer(create()); }

        [TestCaseSource(nameof(All))]
        public void T11_ExtremeTotalGoalUnitsDoNotThrow(Func<IRescuePolicy> create) { RescuePolicyChecks.T11_ExtremeTotalGoalUnitsDoNotThrow(create()); }

        [TestCaseSource(nameof(O1Cases))]
        public void O1_DeservedRescueIsOffered(Func<IRescuePolicy> create) { RescuePolicyChecks.O1_DeservedRescueIsOffered(create()); }

        [TestCaseSource(nameof(O2Cases))]
        public void O2_NotFrustratedGetsAdOrNone_WithAReason(Func<IRescuePolicy> create) { RescuePolicyChecks.O2_NotFrustratedGetsAdOrNone_WithAReason(create()); }

        [TestCaseSource(nameof(O3Cases))]
        public void O3_ExactOfferForTheO1Context(Func<IRescuePolicy> create, RescueKind kind, int extraMoves)
        {
            RescuePolicyChecks.O3_ExactOfferForTheO1Context(create(), kind, extraMoves);
        }

        [Test]
        public void TheGridContainsTheInterestingCorners()
        {
            // Izgara uç değerleri içermezse T testleri boş geçer; sayım ve uç kontrolü.
            int count = 0;
            bool hasMaxTotal = false, hasNearMissEdge = false, hasThresholdEdge = false, hasWindowEdge = false;
            foreach (RescueContext c in RescuePolicyChecks.Grid())
            {
                count++;
                hasMaxTotal |= c.TotalGoalUnits == int.MaxValue;
                hasNearMissEdge |= c.RemainingGoalUnits == RescueLimits.NearMissUnits || c.RemainingGoalUnits == RescueLimits.NearMissUnits + 1;
                hasThresholdEdge |= c.FrustrationScore == RescueLimits.FrustrationThreshold - 1 || c.FrustrationScore == RescueLimits.FrustrationThreshold;
                hasWindowEdge |= c.FreeRescuesInWindow == RescueLimits.MaxFreeRescuesPerWindow;
            }

            Assert.Greater(count, 10000);
            Assert.IsTrue(hasMaxTotal && hasNearMissEdge && hasThresholdEdge && hasWindowEdge);
        }
    }
}
