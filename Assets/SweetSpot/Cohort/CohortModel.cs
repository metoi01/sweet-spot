using System;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// Simüle oyuncu kohortu (§10.2). Her oyuncu seviyeleri kayıt tablosunun sırasıyla oynar; her denemede o seviye ve
    /// beceri profilindeki kayıtlardan tohumla bir kayıt çekilir. Kayıpta <see cref="PolicyReplay"/> gerçek politikayı
    /// çağırır; sonra §3 akışıyla ücretli devam, sonra ayrılma kararı:
    /// <c>P(ayrıl) = min(1, (q0 + δ·üstÜsteKayıp)·(1 − g·[telafi alındı]))</c>. Oyuncu günde A deneme yapar; günlük
    /// doğal ayrılma λ. Seviye kazanılınca sıradaki seviyeye geçilir (liste sonunda başa dönülür; VARSAYIM).
    /// Çıktı gerçek oyuncu verisi değildir: yalnız parametrik simülasyon.
    /// </summary>
    public sealed class CohortModel
    {
        private readonly RecordTable table;
        private readonly IPlayerSignals signals;
        private readonly string[] levels;
        private readonly int preview;

        /// <param name="preview">Kayıtlardan çekilecek önizleme ayarı (ör. 2).</param>
        public CohortModel(RecordTable table, int preview, IPlayerSignals signals)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            if (signals == null) throw new ArgumentNullException(nameof(signals));
            if (table.Levels.Count == 0) throw new ArgumentException("kayıt tablosunda seviye yok", nameof(table));
            this.table = table;
            this.preview = preview;
            this.signals = signals;
            levels = new string[table.Levels.Count];
            for (int i = 0; i < levels.Length; i++) levels[i] = table.Levels[i];
        }

        public CohortModel(RecordTable table, int preview) : this(table, preview, new LossStreakSignals())
        {
        }

        public int LevelCount => levels.Length;

        public RecordTable Table => table;

        /// <summary>
        /// Tek koşu. Aynı (parametreler, profil, politika, oyuncu, gün, tohum) her zaman aynı sonucu verir.
        /// Kayıtta profilin ağırlığı > 0 olan bir bot için bir seviyede kayıt yoksa açık hata (sessiz yedek yok).
        /// </summary>
        public CohortResult Run(CohortParams p, SkillProfile profile, IRescuePolicy policy, int players, int days, ulong seed)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (policy == null) throw new ArgumentNullException(nameof(policy));

            SimRecord[][][] pools = BuildPools(profile);
            PolicyReplay replay = new PolicyReplay(policy, signals);
            ReplayChoices choices = ReplayChoices.From(p);
            CohortResult r = new CohortResult(players, days);
            int attemptsPerDay = p.AttemptsPerDay;
            int windowMask = (1 << RescueLimits.Window) - 1;
            double q0 = p.QZero, delta = p.Delta, g = p.G, lambda = p.Lambda;

            for (int player = 0; player < players; player++)
            {
                ulong playerKey = CohortRng.PlayerKey(seed, player);
                long attemptNumber = 0;
                int level = 0;
                int attemptsOnLevel = 0, lossesOnLevel = 0, lossesOverall = 0, paidOnLevel = 0;
                int freeMask = 0, nearMask = 0;
                bool alive = true;

                for (int day = 0; day < days && alive; day++)
                {
                    r.ActiveAtDayStart[day]++;
                    for (int k = 0; k < attemptsPerDay; k++)
                    {
                        ulong attemptKey = CohortRng.AttemptKey(playerKey, attemptNumber);
                        attemptNumber++;

                        int bot = profile.PickBot(CohortRng.Unit(CohortRng.Draw(attemptKey, CohortRng.Purpose.Bot)));
                        SimRecord[] pool = pools[level][bot];
                        SimRecord record = pool[CohortRng.Index(CohortRng.Draw(attemptKey, CohortRng.Purpose.Record), pool.Length)];

                        AttemptHistory history = new AttemptHistory(attemptsOnLevel, lossesOnLevel, lossesOverall,
                            BitCount(freeMask), BitCount(nearMask), paidOnLevel);
                        ReplayOutcome o = replay.Replay(record, in history, in choices,
                            CohortRng.Unit(CohortRng.Draw(attemptKey, CohortRng.Purpose.AdAcceptance)),
                            CohortRng.Unit(CohortRng.Draw(attemptKey, CohortRng.Purpose.Continue)));

                        Accumulate(r, record, o, p.RAd);

                        bool nearMissLoss = false;
                        if (o.Won)
                        {
                            lossesOnLevel = 0;
                            lossesOverall = 0;
                            level = (level + 1) % levels.Length;
                            attemptsOnLevel = 0;
                            paidOnLevel = 0;
                        }
                        else
                        {
                            nearMissLoss = record.RemainingUnits <= RescueLimits.NearMissUnits;
                            lossesOnLevel++;
                            lossesOverall++;
                            attemptsOnLevel++;
                            if (o.ContinueTaken) paidOnLevel++;
                            if (SatisfactionMetrics.IsFrustrationEvent(lossesOverall)) r.FrustrationEvents++;
                        }

                        freeMask = ((freeMask << 1) | (o.RescueGranted && o.OfferedKind == RescueKind.Free ? 1 : 0)) & windowMask;
                        nearMask = ((nearMask << 1) | (nearMissLoss ? 1 : 0)) & windowMask;

                        if (!o.Won)
                        {
                            double leave = (q0 + delta * lossesOverall) * (1.0 - g * (o.RescueGranted ? 1.0 : 0.0));
                            if (leave > 1.0) leave = 1.0;
                            if (CohortRng.Unit(CohortRng.Draw(attemptKey, CohortRng.Purpose.Leave)) < leave)
                            {
                                alive = false;
                                r.LossLeaves++;
                                break;
                            }
                        }
                    }

                    if (alive && CohortRng.Unit(CohortRng.DayDraw(playerKey, day)) < lambda)
                    {
                        alive = false;
                        r.DailyLeaves++;
                    }
                }

                if (alive) r.ActiveAtDayStart[days]++;
            }

            return r;
        }

        private static void Accumulate(CohortResult r, SimRecord record, in ReplayOutcome o, double adValue)
        {
            r.Attempts++;
            if (o.BaseWon) r.BaseWins++;
            if (o.Won) r.Wins++;
            else r.Losses++;
            if (SatisfactionMetrics.IsFlowRecord(record)) r.FlowWins++;
            r.CelebrationMoments += o.CelebrationMoments;
            r.Revenue += o.Revenue;

            if (o.OfferedKind != RescueKind.None)
            {
                r.RescueOffers++;
                if (o.OfferedKind == RescueKind.Free)
                {
                    r.FreeRescueOffers++;
                }
                else
                {
                    r.AdRescueOffers++;
                    if (o.RescueGranted)
                    {
                        r.AdRescuesAccepted++;
                        r.RevenueAd += adValue;
                    }
                }
            }

            if (o.RescueGranted)
            {
                r.RescuesGranted++;
                if (o.WonByRescue) r.RescueWins++;
            }

            if (o.ContinueOffered) r.ContinuesOffered++;
            if (o.ContinueTaken)
            {
                r.ContinuesTaken++;
                r.RevenueContinue += CohortParams.PaidContinueValue;
                if (o.WonByContinue) r.ContinueWins++;
            }
        }

        private SimRecord[][][] BuildPools(SkillProfile profile)
        {
            SimRecord[][][] pools = new SimRecord[levels.Length][][];
            for (int l = 0; l < levels.Length; l++)
            {
                pools[l] = new SimRecord[profile.Bots.Length][];
                for (int b = 0; b < profile.Bots.Length; b++)
                {
                    SimRecord[] group = table.Records(levels[l], profile.Bots[b], preview);
                    if (group.Length == 0 && profile.Weights[b] > 0)
                        throw new InvalidOperationException("seviye " + levels[l] + ", bot " + profile.Bots[b] + ", önizleme "
                            + preview.ToString(System.Globalization.CultureInfo.InvariantCulture) + " için kayıt yok (profil " + profile.Name + ")");
                    pools[l][b] = group;
                }
            }

            return pools;
        }

        private static int BitCount(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                mask &= mask - 1;
                count++;
            }

            return count;
        }
    }
}
