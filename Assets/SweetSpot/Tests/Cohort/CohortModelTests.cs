using System;
using NUnit.Framework;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Kohort modeli: parametre uç durumları, tekrarlanabilirlik, ayrılma mekaniği, gerçek politikayla bütünleşme.</summary>
    public sealed class CohortModelTests
    {
        private const ulong Seed = 20261129UL;

        private static CohortParams NoLeaving()
        {
            return CohortParams.Default().With(CohortParam.QZero, 0).With(CohortParam.Delta, 0).With(CohortParam.Lambda, 0);
        }

        private static CohortResult Run(RecordTable table, CohortParams p, IRescuePolicy policy, int players = 200, int days = 10, ulong seed = Seed, SkillProfile profile = null)
        {
            CohortModel model = new CohortModel(table, 2);
            return model.Run(p, profile ?? CohortParams.MidProfile, policy, players, days, seed);
        }

        private static RecordTable Synthetic()
        {
            return RecordTable.Parse(TestRecords.SyntheticCsv(4, 30, 2));
        }

        [Test]
        public void ZeroLeaving_MeansRetentionOne_AtEveryDay()
        {
            CohortResult r = Run(Synthetic(), NoLeaving(), new NoRescuePolicy(), 200, 10);
            for (int d = 0; d <= 10; d++) Assert.AreEqual(200, r.ActiveAtDayStart[d], "gün " + d);
            Assert.AreEqual(1.0, r.Retention(1), 0.0);
            Assert.AreEqual(1.0, r.Retention(7), 0.0);
            Assert.AreEqual(0, r.LossLeaves);
            Assert.AreEqual(0, r.DailyLeaves);
        }

        [Test]
        public void ZeroPurchase_MeansRevenueOnlyFromAds()
        {
            CohortParams p = NoLeaving().With(CohortParam.BNear, 0).With(CohortParam.BFar, 0).With(CohortParam.PAd, 0.5).With(CohortParam.RAd, 0.2);
            CohortResult r = Run(TestRecords.AllLossNear("01", "02"), p, new RewardedAdRescuePolicy());
            Assert.AreEqual(0, r.ContinuesTaken);
            Assert.Greater(r.ContinuesOffered, 0, "devam sunuluyor ama kimse almıyor");
            Assert.AreEqual(0.0, r.RevenueContinue, 0.0);
            Assert.Greater(r.AdRescuesAccepted, 0);
            Assert.AreEqual(r.AdRescuesAccepted * 0.2, r.Revenue, 1e-9, "gelir yalnız reklamdan: kabul sayısı x r_ad");
            Assert.AreEqual(r.RevenueAd, r.Revenue, 1e-9);
        }

        [Test]
        public void ZeroPurchase_NoRescue_MeansZeroRevenue()
        {
            CohortParams p = NoLeaving().With(CohortParam.BNear, 0).With(CohortParam.BFar, 0);
            CohortResult r = Run(TestRecords.AllLossNear("01", "02"), p, new NoRescuePolicy());
            Assert.AreEqual(0.0, r.Revenue, 0.0);
            Assert.AreEqual(0.0, CohortMetrics.Value(CohortMetric.Arpdau, r), 0.0);
        }

        [Test]
        public void FullPurchase_EveryLossBuysContinue_RevenueIsOnePerAttempt()
        {
            CohortParams p = NoLeaving().With(CohortParam.BNear, 1).With(CohortParam.BFar, 1);
            CohortResult r = Run(TestRecords.AllLossNear("01", "02"), p, new NoRescuePolicy());
            Assert.AreEqual(r.Attempts, r.ContinuesTaken);
            Assert.AreEqual(r.Attempts * CohortParams.PaidContinueValue, r.Revenue, 1e-9);
            Assert.AreEqual(1.0, CohortMetrics.Value(CohortMetric.ContinueConversion, r), 0.0);
        }

        [Test]
        public void RevenueIsSumOfAdAndContinue_OnSyntheticRecords()
        {
            CohortResult r = Run(Synthetic(), CohortParams.Default(), new RewardedAdRescuePolicy(), 300, 10);
            Assert.Greater(r.Revenue, 0.0);
            Assert.AreEqual(r.RevenueAd + r.RevenueContinue, r.Revenue, 1e-9);
            Assert.AreEqual(r.Attempts, r.Wins + r.Losses);
        }

        [Test]
        public void SameSeed_GivesIdenticalResult_DifferentSeed_DoesNot()
        {
            RecordTable t = Synthetic();
            CohortResult a = Run(t, CohortParams.Default(), new FrustrationGatedPolicy(), 300, 12, 77UL);
            CohortResult b = Run(t, CohortParams.Default(), new FrustrationGatedPolicy(), 300, 12, 77UL);
            AssertSame(a, b);
            CohortResult c = Run(t, CohortParams.Default(), new FrustrationGatedPolicy(), 300, 12, 78UL);
            Assert.IsFalse(a.Attempts == c.Attempts && a.Revenue == c.Revenue && a.Wins == c.Wins, "farklı tohum farklı sonuç vermeli");
        }

        [Test]
        public void Run_UnderTurkishCulture_GivesIdenticalResult()
        {
            RecordTable t = Synthetic();
            CohortResult invariant = Run(t, CohortParams.Default(), new RewardedAdRescuePolicy(), 200, 10, 5UL);
            using (new CultureScope("tr-TR"))
            {
                CohortResult turkish = Run(RecordTable.Parse(TestRecords.SyntheticCsv(4, 30, 2)), CohortParams.Default(), new RewardedAdRescuePolicy(), 200, 10, 5UL);
                AssertSame(invariant, turkish);
            }
        }

        [Test]
        public void ConsecutiveLossIncrease_RaisesLeaving()
        {
            // Hep kayıp, telafi yok: P(ayrıl) = q0 + δ·üstÜsteKayıp. δ = 0 iken kimse ayrılmaz; δ = 0,1 iken seri uzadıkça ayrılma ~1'e gider.
            RecordTable losing = TestRecords.AllLossNear("01", "02");
            CohortParams flat = NoLeaving();
            CohortParams rising = NoLeaving().With(CohortParam.Delta, 0.1);
            CohortResult withoutDelta = Run(losing, flat, new NoRescuePolicy(), 400, 5);
            CohortResult withDelta = Run(losing, rising, new NoRescuePolicy(), 400, 5);
            Assert.AreEqual(1.0, withoutDelta.Retention(1), 0.0);
            Assert.Less(withDelta.Retention(1), 0.05, "9 ardışık kayıpta hayatta kalma olasılığı ~3e-4");
            Assert.Greater(withDelta.LossLeaves, 380);
        }

        [Test]
        public void BaseLeaveProbability_UsesQ0()
        {
            RecordTable losing = TestRecords.AllLossNear("01");
            CohortParams p = NoLeaving().With(CohortParam.QZero, 1.0);
            CohortResult r = Run(losing, p, new NoRescuePolicy(), 100, 5);
            Assert.AreEqual(0, r.ActiveAtDayStart[1], "q0 = 1: ilk kayıpta herkes ayrılır");
            Assert.AreEqual(100, r.Attempts, "herkes tam bir deneme yapıp gider");
        }

        [Test]
        public void RescueReducesLeaving_ByFactorOneMinusG()
        {
            // Telafiyle de kazanılamayan hep-kayıp tablo; RewardedAd her zaman kabul (p_ad = 1), devam alınmaz (b = 0).
            // Telafi alındı: P(ayrıl) = q0·(1 - g). q0 = 0,5, A = 3: gün sonu hayatta kalma (1 - 0,25)^3 ~ 0,42 (g = 0,5) ya da 0,5^3 = 0,125 (g = 0).
            RecordTable losing = TestRecords.AllLossNear("01", "02");
            CohortParams baseP = NoLeaving().With(CohortParam.QZero, 0.5).With(CohortParam.PAd, 1.0).With(CohortParam.BNear, 0).With(CohortParam.BFar, 0).With(CohortParam.A, 3);
            CohortResult noG = Run(losing, baseP.With(CohortParam.G, 0.0), new RewardedAdRescuePolicy(), 1000, 3);
            CohortResult withG = Run(losing, baseP.With(CohortParam.G, 0.5), new RewardedAdRescuePolicy(), 1000, 3);
            Assert.AreEqual(0.125, noG.Retention(1), 0.04);
            Assert.AreEqual(0.4219, withG.Retention(1), 0.05);
            Assert.Greater(withG.Retention(1), noG.Retention(1) + 0.2, "telafi sonrası ayrılma azalması etkili olmalı");
        }

        [Test]
        public void GOnlyAppliesWhenRescueWasTaken()
        {
            RecordTable losing = TestRecords.AllLossNear("01", "02");
            CohortParams baseP = NoLeaving().With(CohortParam.QZero, 0.5).With(CohortParam.A, 3);
            CohortResult a = Run(losing, baseP.With(CohortParam.G, 0.0), new NoRescuePolicy(), 300, 3);
            CohortResult b = Run(losing, baseP.With(CohortParam.G, 0.5), new NoRescuePolicy(), 300, 3);
            AssertSame(a, b);
        }

        [Test]
        public void ContinueZeroLevels_NeverOfferContinue()
        {
            RecordTable t = TestRecords.Uniform(new[] { "01" }, (lv, bot, seed) => TestRecords.Lost(lv, bot, seed, TestRecords.Pad(0, 2)));
            CohortResult r = Run(t, NoLeaving().With(CohortParam.BNear, 1), new NoRescuePolicy(), 100, 3);
            Assert.AreEqual(0, r.ContinuesOffered);
            Assert.AreEqual(0.0, r.Revenue, 0.0);
        }

        [Test]
        public void FrustrationEvent_IsCountedOncePerStreak()
        {
            // Hiç ayrılma yok, hep kayıp, telafi yok: her oyuncunun ardışık kaybı tam bir kez 3'e ulaşır.
            CohortResult r = Run(TestRecords.AllLossNear("01"), NoLeaving(), new NoRescuePolicy(), 120, 2);
            Assert.AreEqual(120, r.FrustrationEvents);
            Assert.AreEqual(120 * 100.0 / r.Attempts, SatisfactionMetrics.FrustrationPer100(r), 1e-9);
        }

        [Test]
        public void LevelAdvancesOnWin_StaysOnLoss_AndWrapsAround()
        {
            RecordTable t = TestRecords.TableOf(
                TestRecords.Won("01", "Greedy", 1),
                TestRecords.Lost("02", "Greedy", 1, TestRecords.Pad(5, 8)));
            SkillProfile greedy = new SkillProfile("G", new[] { "Greedy" }, new[] { 1.0 });
            CohortResult r = Run(t, NoLeaving(), new NoRescuePolicy(), 50, 2, Seed, greedy);
            Assert.AreEqual(50, r.Wins, "01 kazanılır, 02'de takılıp kalınır: oyuncu başına tek kazanma");
            Assert.AreEqual(50 * 17, r.Losses);

            RecordTable allWin = TestRecords.TableOf(
                TestRecords.Won("01", "Greedy", 1, 5, 2),
                TestRecords.Won("02", "Greedy", 1, 5, 6));
            CohortResult w = Run(allWin, NoLeaving(), new NoRescuePolicy(), 50, 2, Seed, greedy);
            Assert.AreEqual(50 * 18, w.Wins);
            Assert.AreEqual(50 * 9, w.FlowWins, "seviye 01 (kalan 2: akış) ve 02 (kalan 6) sırayla; liste sonunda başa dönülür");
        }

        [Test]
        public void FreeRescues_RespectWindowLimit_WithRealGatedPolicy()
        {
            // Hep kıl payı kayıp ve telafiyle de kazanılamaz; ayrılma yok. 18 denemede (A = 9, 2 gün) Gated yalnız
            // 2., 3., 13. ve 14. denemelerde (0 tabanlı) ücretsiz telafi verebilir: ilk ikisi puan eşiğine ulaşınca,
            // sonra pencere (10 deneme, en çok 2) boşalınca. Sabit değerler RescueLimits VARSAYIM'larına bağlıdır.
            RecordTable losing = TestRecords.AllLossNear("01");
            CohortResult r = Run(losing, NoLeaving(), new FrustrationGatedPolicy(), 100, 2);
            Assert.AreEqual(100 * 18, r.Attempts);
            Assert.AreEqual(100 * 4, r.FreeRescueOffers);
            Assert.AreEqual(100 * 4, r.RescuesGranted);
            Assert.AreEqual(0, r.RescueWins);
        }

        [Test]
        public void NoRescue_NeverGrantsRescue()
        {
            CohortResult r = Run(Synthetic(), CohortParams.Default(), new NoRescuePolicy(), 200, 10);
            Assert.AreEqual(0, r.RescueOffers);
            Assert.AreEqual(0, r.RescuesGranted);
            Assert.IsTrue(double.IsNaN(CohortMetrics.Value(CohortMetric.RescueMomentRatio, r)), "telafi yoksa kurtarma anı oranı tanımsız");
        }

        [Test]
        public void ProfileWithMissingBot_ThrowsNamedError()
        {
            RecordTable t = TestRecords.TableOf(TestRecords.Won("01", "Greedy", 1));
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => Run(t, CohortParams.Default(), new NoRescuePolicy()));
            StringAssert.Contains("Random", ex.Message);
        }

        [Test]
        public void ZeroWeightBot_WithoutRecords_IsAllowed()
        {
            RecordTable t = TestRecords.TableOf(TestRecords.Won("01", "Greedy", 1));
            SkillProfile greedyOnly = new SkillProfile("G", new[] { "Random", "Greedy" }, new[] { 0.0, 1.0 });
            CohortResult r = Run(t, NoLeaving(), new NoRescuePolicy(), 20, 2, Seed, greedyOnly);
            Assert.AreEqual(r.Attempts, r.Wins);
        }

        [Test]
        public void ProfileMix_ChangesWinRate_WhenBotsDiffer()
        {
            RecordTable t = TestRecords.Uniform(new[] { "01" }, (lv, bot, seed) => bot == "Greedy" ? TestRecords.Won(lv, bot, seed) : TestRecords.Lost(lv, bot, seed, TestRecords.Pad(5, 8)));
            SkillProfile low = new SkillProfile("Düşük", new[] { "Random", "Greedy" }, new[] { 0.9, 0.1 });
            SkillProfile high = new SkillProfile("Yüksek", new[] { "Random", "Greedy" }, new[] { 0.1, 0.9 });
            double lowWin = CohortMetrics.Value(CohortMetric.AttemptWinRate, Run(t, NoLeaving(), new NoRescuePolicy(), 200, 5, Seed, low));
            double highWin = CohortMetrics.Value(CohortMetric.AttemptWinRate, Run(t, NoLeaving(), new NoRescuePolicy(), 200, 5, Seed, high));
            Assert.Greater(highWin, lowWin + 0.3);
        }

        [Test]
        public void ArpdauDividesByActivePlayerDays()
        {
            CohortParams p = NoLeaving().With(CohortParam.BNear, 1).With(CohortParam.BFar, 1);
            CohortResult r = Run(TestRecords.AllLossNear("01"), p, new NoRescuePolicy(), 100, 4);
            Assert.AreEqual(100 * 4, r.ActivePlayerDays);
            Assert.AreEqual(r.Revenue / (100 * 4), CohortMetrics.Value(CohortMetric.Arpdau, r), 1e-12);
            Assert.AreEqual(9.0, CohortMetrics.Value(CohortMetric.Arpdau, r), 1e-12, "günde 9 deneme x 1 birim");
        }

        [Test]
        public void AttemptsPerDay_RoundsHalfUp()
        {
            Assert.AreEqual(9, CohortParams.Default().AttemptsPerDay);
            Assert.AreEqual(4, CohortParams.Default().With(CohortParam.A, 3.5).AttemptsPerDay);
            Assert.AreEqual(3, CohortParams.Default().With(CohortParam.A, 3.4).AttemptsPerDay);
        }

        [Test]
        public void Run_ArgumentChecks()
        {
            CohortModel model = new CohortModel(Synthetic(), 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Run(CohortParams.Default(), CohortParams.MidProfile, new NoRescuePolicy(), 0, 5, 1UL));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Run(CohortParams.Default(), CohortParams.MidProfile, new NoRescuePolicy(), 5, 0, 1UL));
            Assert.Throws<ArgumentNullException>(() => model.Run(CohortParams.Default(), CohortParams.MidProfile, null, 5, 5, 1UL));
        }

        // ---------------------------------------------------------------- E3: kazanınca ardışık kayıp sayacı sıfırlanır

        /// <summary>Tek seviye (kazanınca listenin başına, yani kendine döner); havuz: 1 kazanılmış + 1 kurtarılamaz kayıp kaydı.</summary>
        private static RecordTable HalfWinSingleLevel()
        {
            return TestRecords.TableOf(TestRecords.Won("01", "Greedy", 1), TestRecords.Lost("01", "Greedy", 2, TestRecords.Pad(5, 2)));
        }

        private static readonly SkillProfile GreedyOnly = new SkillProfile("G", new[] { "Greedy" }, new[] { 1.0 });

        /// <summary>
        /// Elle hesap (dinamik programlama): her deneme 1/2 kazanma; kayıpta P(ayrıl) = min(1, δ·seri). reset = true ise
        /// kazanınca seri 0'a döner; false ise seri toplam kayıp sayısıdır (hatalı model).
        /// </summary>
        private static double SurvivalProbability(int attempts, double delta, bool reset)
        {
            double[] alive = new double[attempts + 2];
            alive[0] = 1.0;
            for (int a = 0; a < attempts; a++)
            {
                double[] next = new double[attempts + 2];
                for (int s = 0; s <= attempts; s++)
                {
                    if (alive[s] == 0) continue;
                    next[reset ? 0 : s] += alive[s] * 0.5;
                    double leave = Math.Min(1.0, delta * (s + 1));
                    next[s + 1] += alive[s] * 0.5 * (1.0 - leave);
                }

                alive = next;
            }

            double sum = 0;
            for (int s = 0; s < alive.Length; s++) sum += alive[s];
            return sum;
        }

        [Test]
        public void WinResetsLossStreak_LeaveProbabilityFollowsResetModel()
        {
            // q0 = 0, λ = 0, devam yok: ayrılma yalnız δ·seri'den. 3 gün x 9 deneme = 27 deneme.
            // Elle hesap: seri sıfırlanırsa hayatta kalma 0,601; sıfırlanmazsa 0,143.
            CohortParams p = NoLeaving().With(CohortParam.Delta, 0.02).With(CohortParam.BNear, 0).With(CohortParam.BFar, 0);
            CohortResult r = Run(HalfWinSingleLevel(), p, new NoRescuePolicy(), 4000, 3, Seed, GreedyOnly);
            double reset = SurvivalProbability(27, 0.02, true);
            double noReset = SurvivalProbability(27, 0.02, false);
            Assert.AreEqual(0.6014, reset, 1e-3, "elle hesap kendi içinde tutarlı");
            Assert.AreEqual(0.1429, noReset, 1e-3);
            Assert.AreEqual(reset, r.Retention(3), 0.03, "kazanınca seri sıfırlanmalı: hayatta kalma sıfırlanan modele uymalı");
            Assert.Greater(r.Wins, r.Attempts / 3, "havuzun yarısı kazanma");
        }

        /// <summary>Hayal kırıklığı puanı yalnız ardışık kayıptan: 25·seri (en çok 100). Kıl payı penceresi bilerek yok sayılır.</summary>
        private sealed class StreakOnlySignals : IPlayerSignals
        {
            public int FrustrationScore(int consecutiveLossesOverall, int nearMissLossesInWindow)
            {
                return Math.Min(100, 25 * consecutiveLossesOverall);
            }
        }

        /// <summary>Gerçek politikayı sarar; her çağrının bağlamını ve teklifini kaydeder.</summary>
        private sealed class RecordingPolicy : IRescuePolicy
        {
            private readonly IRescuePolicy inner;
            public readonly System.Collections.Generic.List<RescueContext> Contexts = new System.Collections.Generic.List<RescueContext>();
            public readonly System.Collections.Generic.List<RescueOffer> Offers = new System.Collections.Generic.List<RescueOffer>();

            public RecordingPolicy(IRescuePolicy inner)
            {
                this.inner = inner;
            }

            public string Name => inner.Name;

            public RescueOffer Decide(in RescueContext context)
            {
                RescueOffer offer = inner.Decide(in context);
                Contexts.Add(context);
                Offers.Add(offer);
                return offer;
            }
        }

        [Test]
        public void WinResetsLossStreak_GatedFrustrationScoreCountsOnlyLossesSinceLastWin()
        {
            // Tek seviyede deneme sırası (AttemptIndex) = son kazanmadan beri kayıp sayısı. Doğru modelde politikanın gördüğü
            // ardışık kayıp ve hayal kırıklığı puanı buna eşittir; Gated (eşik 50) seri 2'ye ulaşmadan teklif vermez.
            RecordingPolicy spy = new RecordingPolicy(new FrustrationGatedPolicy());
            CohortModel model = new CohortModel(HalfWinSingleLevel(), 2, new StreakOnlySignals());
            CohortResult r = model.Run(NoLeaving().With(CohortParam.BNear, 0).With(CohortParam.BFar, 0), GreedyOnly, spy, 200, 3, Seed);
            Assert.Greater(r.Wins, 500);
            int earlyCalls = 0, offers = 0;
            for (int i = 0; i < spy.Contexts.Count; i++)
            {
                RescueContext c = spy.Contexts[i];
                Assert.AreEqual(c.AttemptIndex, c.ConsecutiveLossesOverall, "kazanınca ardışık kayıp (genel) sıfırlanmalı");
                Assert.AreEqual(Math.Min(100, 25 * c.AttemptIndex), c.FrustrationScore);
                if (c.AttemptIndex < 2)
                {
                    earlyCalls++;
                    Assert.AreEqual(RescueKind.None, spy.Offers[i].Kind, "seri < 2 iken Gated tetiklenmemeli");
                }

                if (spy.Offers[i].Kind != RescueKind.None) offers++;
            }

            Assert.Greater(earlyCalls, 1000, "kazanmadan hemen sonraki kayıplar sınandı");
            Assert.Greater(offers, 0, "seri 2'ye ulaşınca Gated tetikleniyor");
        }

        [Test]
        public void RetentionMetrics_ReadTheirOwnDay()
        {
            CohortResult r = new CohortResult(1000, 30);
            for (int d = 0; d <= 30; d++) r.ActiveAtDayStart[d] = 1000 - 10 * d;
            Assert.AreEqual(0.99, CohortMetrics.Value(CohortMetric.D1, r), 1e-12);
            Assert.AreEqual(0.97, CohortMetrics.Value(CohortMetric.D3, r), 1e-12);
            Assert.AreEqual(0.93, CohortMetrics.Value(CohortMetric.D7, r), 1e-12);
            Assert.AreEqual("D3", CohortMetrics.Name(CohortMetric.D3));
        }

        private static void AssertSame(CohortResult a, CohortResult b)
        {
            Assert.AreEqual(a.Attempts, b.Attempts);
            Assert.AreEqual(a.Wins, b.Wins);
            Assert.AreEqual(a.Revenue, b.Revenue);
            Assert.AreEqual(a.RescuesGranted, b.RescuesGranted);
            Assert.AreEqual(a.ContinuesTaken, b.ContinuesTaken);
            Assert.AreEqual(a.FrustrationEvents, b.FrustrationEvents);
            Assert.AreEqual(a.CelebrationMoments, b.CelebrationMoments);
            CollectionAssert.AreEqual(a.ActiveAtDayStart, b.ActiveAtDayStart);
        }
    }
}
