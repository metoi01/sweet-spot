using System;
using System.Collections.Generic;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort
{
    /// <summary>Bir parametre noktasındaki tüm politikaların tüm tekrar koşuları ([politika][tekrar]).</summary>
    public sealed class RunSet
    {
        public RunSet(string[] policyNames, CohortResult[][] results)
        {
            if (policyNames == null || results == null || policyNames.Length != results.Length || policyNames.Length == 0)
                throw new ArgumentException("politika adları ve sonuçlar aynı uzunlukta ve dolu olmalı");
            int repeats = results[0].Length;
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Length != repeats || repeats == 0) throw new ArgumentException("her politika aynı sayıda (>= 1) tekrar içermeli");
            }

            PolicyNames = policyNames;
            Results = results;
            Repeats = repeats;
        }

        public string[] PolicyNames { get; }
        public CohortResult[][] Results { get; }
        public int Repeats { get; }
        public int PolicyCount => PolicyNames.Length;

        public long TotalAttempts
        {
            get
            {
                long sum = 0;
                for (int p = 0; p < Results.Length; p++)
                {
                    for (int r = 0; r < Results[p].Length; r++) sum += Results[p][r].Attempts;
                }

                return sum;
            }
        }

        /// <summary>Politika adının sırası; yoksa -1 (Ordinal).</summary>
        public int IndexOf(string name)
        {
            for (int i = 0; i < PolicyNames.Length; i++)
            {
                if (string.Equals(PolicyNames[i], name, StringComparison.Ordinal)) return i;
            }

            return -1;
        }

        public double[] Samples(int policy, CohortMetric metric)
        {
            double[] values = new double[Repeats];
            for (int r = 0; r < Repeats; r++) values[r] = CohortMetrics.Value(metric, Results[policy][r]);
            return values;
        }

        public Interval Absolute(int policy, CohortMetric metric)
        {
            return Stats.Of(Samples(policy, metric));
        }

        /// <summary>Politika a eksi politika b; tekrar başına eşli fark (aynı tohumlar).</summary>
        public Interval Diff(int a, int b, CohortMetric metric)
        {
            return Stats.OfDifference(Samples(a, metric), Samples(b, metric));
        }
    }

    /// <summary>Tek eksen taraması: eksen değerleri x politikalar x tekrarlar.</summary>
    public sealed class AxisSweep
    {
        public AxisSweep(CohortParam axis, double[] values, RunSet[] points)
        {
            Axis = axis;
            Values = values;
            Points = points;
        }

        public CohortParam Axis { get; }
        public double[] Values { get; }
        public RunSet[] Points { get; }

        /// <summary>Politika a - b farkının her noktadaki aralığı.</summary>
        public Interval[] Diffs(int a, int b, CohortMetric metric)
        {
            Interval[] result = new Interval[Points.Length];
            for (int i = 0; i < Points.Length; i++) result[i] = Points[i].Diff(a, b, metric);
            return result;
        }

        public BreakpointAnalysis Breakpoints(int a, int b, CohortMetric metric)
        {
            return BreakpointFinder.Analyze(Values, Diffs(a, b, metric));
        }
    }

    /// <summary>b_near x g ısı haritası (§10.2 MVP): ücretsiz telafi ödeme anını yer mi gerilimi.</summary>
    public sealed class HeatMap
    {
        public HeatMap(double[] bNearValues, double[] gValues, RunSet[,] cells)
        {
            BNearValues = bNearValues;
            GValues = gValues;
            Cells = cells;
        }

        public double[] BNearValues { get; }
        public double[] GValues { get; }

        /// <summary>[b_near sırası, g sırası].</summary>
        public RunSet[,] Cells { get; }
    }

    public enum Verdict
    {
        Unclear = 0,
        Ahead = 1,
        Behind = 2,
        Mixed = 3,

        /// <summary>Hükmün dayanacağı eksenlerin hiçbiri bu kapsamda bilgi taşımıyor (hepsi tüm hücrelerde sabit).</summary>
        NoInformation = 4
    }

    /// <summary>
    /// "Bilgi yok" kuralı: bir ölçüt bir kapsamdaki TÜM koşularda (tüm hücreler x politikalar x tekrarlar) aynı değeri
    /// alıyorsa (varyans 0) o kapsamda bilgi taşımaz; Çatışma ve önde/geride hükümlerine katılmaz. Hüküm bir karşılaştırma
    /// (politika - None) için verildiğinden kural o iki politikanın tüm hücrelerdeki koşularına da uygulanır: başka bir
    /// politikanın değişmesi, sabit kalan bir karşılaştırmaya bilgi kazandırmaz. NaN değerler birbirine eşit sayılır.
    /// </summary>
    public static class InformationRule
    {
        /// <summary>Kapsamdaki tüm değerler aynıysa true ve o değer; kapsam boşsa false.</summary>
        public static bool IsConstant(IEnumerable<RunSet> scope, CohortMetric metric, out double value)
        {
            return IsConstant(scope, metric, null, out value);
        }

        /// <param name="policies">Yalnız bu politika sıraları (null = hepsi).</param>
        public static bool IsConstant(IEnumerable<RunSet> scope, CohortMetric metric, int[] policies, out double value)
        {
            value = double.NaN;
            bool any = false;
            foreach (RunSet runs in scope)
            {
                int count = policies == null ? runs.PolicyCount : policies.Length;
                for (int i = 0; i < count; i++)
                {
                    int p = policies == null ? i : policies[i];
                    for (int r = 0; r < runs.Repeats; r++)
                    {
                        double v = CohortMetrics.Value(metric, runs.Results[p][r]);
                        if (!any)
                        {
                            value = v;
                            any = true;
                        }
                        else if (!(v == value || (double.IsNaN(v) && double.IsNaN(value))))
                        {
                            value = double.NaN;
                            return false;
                        }
                    }
                }
            }

            return any;
        }

        public static bool IsInformative(IEnumerable<RunSet> scope, CohortMetric metric, int[] policies = null)
        {
            double ignored;
            return !IsConstant(scope, metric, policies, out ignored);
        }
    }

    /// <summary>Hüküm eksenlerinden (D7, ARPDAU, hayal kırıklığı) hangilerinin bu kapsamda bilgi taşıdığı.</summary>
    public readonly struct VerdictBasis
    {
        public VerdictBasis(bool d7, bool arpdau, bool frustration)
        {
            D7 = d7;
            Arpdau = arpdau;
            Frustration = frustration;
        }

        public readonly bool D7, Arpdau, Frustration;

        /// <summary>Tüm eksenler bilgi taşıyor sayılır (elle kurulmuş tek hücreli denetimler için).</summary>
        public static VerdictBasis All => new VerdictBasis(true, true, true);

        /// <param name="policies">Yalnız bu politika sıraları (null = hepsi).</param>
        public static VerdictBasis From(IEnumerable<RunSet> scope, int[] policies = null)
        {
            List<RunSet> list = new List<RunSet>(scope);
            return new VerdictBasis(InformationRule.IsInformative(list, CohortMetric.D7, policies),
                InformationRule.IsInformative(list, CohortMetric.Arpdau, policies),
                InformationRule.IsInformative(list, CohortMetric.FrustrationPer100, policies));
        }

        /// <summary>Her politika için (politika, taban) çiftinin dayanağı; tabanın girdisi tüm politikalar üzerindendir.</summary>
        public static VerdictBasis[] ForPairs(IEnumerable<RunSet> scope, int policyCount, int baseline)
        {
            List<RunSet> list = new List<RunSet>(scope);
            VerdictBasis[] result = new VerdictBasis[policyCount];
            for (int p = 0; p < policyCount; p++) result[p] = From(list, p == baseline ? null : new[] { p, baseline });
            return result;
        }
    }

    /// <summary>Bir politikanın None'a göre durumu: gelir/tutma ile tatmin AYRI ayrı; bileşik skor yok.</summary>
    public readonly struct PolicyVerdict
    {
        public PolicyVerdict(int policyIndex, bool isBaseline, Verdict economic, Verdict satisfaction, bool isConflict,
            Interval d7Diff, Interval arpdauDiff, Interval frustrationDiff)
        {
            PolicyIndex = policyIndex;
            IsBaseline = isBaseline;
            Economic = economic;
            Satisfaction = satisfaction;
            IsConflict = isConflict;
            D7Diff = d7Diff;
            ArpdauDiff = arpdauDiff;
            FrustrationDiff = frustrationDiff;
        }

        public readonly int PolicyIndex;
        public readonly bool IsBaseline;
        public readonly Verdict Economic, Satisfaction;
        public readonly bool IsConflict;
        public readonly Interval D7Diff, ArpdauDiff, FrustrationDiff;
    }

    /// <summary>
    /// Çatışma işaretleme (§10.4). Karşılaştırma tabanı None'dır. Gelir/tutma: D7 ve ARPDAU farkı; yalnız %95 aralığı sıfırı
    /// dışlayan fark yön sayılır. Tatmin: hayal kırıklığı sıklığı farkı (düşük iyi). Gelir/tutma "önde" iken tatmin "geride"
    /// (ya da tersi) ise hücre-politika "Çatışma"dır. Kutlama sıklığı sıralamada kullanılmaz (tek başına iyi sayılmaz).
    /// Yalnız <see cref="VerdictBasis"/>'te bilgi taşıyan eksenler hükme katılır; bir tarafın hiçbir ekseni bilgi taşımıyorsa
    /// o taraf <see cref="Verdict.NoInformation"/> ("hüküm yok") olur ve Çatışma işaretlenemez. D1 ve D3 hükme katılmaz.
    /// </summary>
    public static class ConflictMarker
    {
        public static Verdict Economic(Interval d7Diff, Interval arpdauDiff)
        {
            return Economic(d7Diff, arpdauDiff, VerdictBasis.All);
        }

        public static Verdict Economic(Interval d7Diff, Interval arpdauDiff, VerdictBasis basis)
        {
            if (!basis.D7 && !basis.Arpdau) return Verdict.NoInformation;
            int s1 = basis.D7 ? d7Diff.SignificantSign : 0;
            int s2 = basis.Arpdau ? arpdauDiff.SignificantSign : 0;
            if (s1 == 0 && s2 == 0) return Verdict.Unclear;
            if (s1 >= 0 && s2 >= 0) return Verdict.Ahead;
            if (s1 <= 0 && s2 <= 0) return Verdict.Behind;
            return Verdict.Mixed;
        }

        /// <summary>Hayal kırıklığı sıklığı farkı (politika - None); negatif = tatmin önde.</summary>
        public static Verdict Satisfaction(Interval frustrationDiff)
        {
            return Satisfaction(frustrationDiff, true);
        }

        public static Verdict Satisfaction(Interval frustrationDiff, bool informative)
        {
            if (!informative) return Verdict.NoInformation;
            int s = frustrationDiff.SignificantSign;
            if (s == 0) return Verdict.Unclear;
            return s < 0 ? Verdict.Ahead : Verdict.Behind;
        }

        public static bool IsConflict(Verdict economic, Verdict satisfaction)
        {
            return (economic == Verdict.Ahead && satisfaction == Verdict.Behind)
                || (economic == Verdict.Behind && satisfaction == Verdict.Ahead);
        }

        public static PolicyVerdict Evaluate(RunSet runs, int policy, int baseline)
        {
            return Evaluate(runs, policy, baseline, VerdictBasis.All);
        }

        public static PolicyVerdict Evaluate(RunSet runs, int policy, int baseline, VerdictBasis basis)
        {
            if (policy == baseline) return new PolicyVerdict(policy, true, Verdict.Unclear, Verdict.Unclear, false, default(Interval), default(Interval), default(Interval));
            Interval d7 = runs.Diff(policy, baseline, CohortMetric.D7);
            Interval ar = runs.Diff(policy, baseline, CohortMetric.Arpdau);
            Interval fr = runs.Diff(policy, baseline, CohortMetric.FrustrationPer100);
            Verdict econ = Economic(d7, ar, basis);
            Verdict sat = Satisfaction(fr, basis.Frustration);
            return new PolicyVerdict(policy, false, econ, sat, IsConflict(econ, sat), d7, ar, fr);
        }
    }

    /// <summary>Matrisin bir sütunu: beceri profili x senaryo.</summary>
    public sealed class MatrixCell
    {
        public MatrixCell(SkillProfile profile, ScenarioDef scenario, CohortParams parameters, RunSet runs, PolicyVerdict[] verdicts)
        {
            Profile = profile;
            Scenario = scenario;
            Parameters = parameters;
            Runs = runs;
            Verdicts = verdicts;
        }

        public SkillProfile Profile { get; }
        public ScenarioDef Scenario { get; }
        public CohortParams Parameters { get; }
        public RunSet Runs { get; }
        public PolicyVerdict[] Verdicts { get; }
    }

    /// <summary>§10.4: satır = politika, sütun = beceri profili x senaryo (profil-major sıra).</summary>
    public sealed class ComparisonMatrix
    {
        public ComparisonMatrix(string[] policyNames, MatrixCell[] cells)
        {
            PolicyNames = policyNames;
            Cells = cells;
            bases = VerdictBasis.ForPairs(Scope(cells), policyNames.Length, SensitivitySweep.BaselineIndex(policyNames));
        }

        private readonly VerdictBasis[] bases;

        public string[] PolicyNames { get; }
        public MatrixCell[] Cells { get; }

        /// <summary>Matris kapsamında (tüm hücreler) politika - None karşılaştırmasında hangi hüküm eksenlerinin bilgi taşıdığı.</summary>
        public VerdictBasis BasisFor(int policy)
        {
            return bases[policy];
        }

        public static IEnumerable<RunSet> Scope(MatrixCell[] cells)
        {
            for (int i = 0; i < cells.Length; i++) yield return cells[i].Runs;
        }

        /// <summary>Çatışma işaretli (hücre, politika) çiftleri.</summary>
        public List<KeyValuePair<MatrixCell, PolicyVerdict>> Conflicts()
        {
            List<KeyValuePair<MatrixCell, PolicyVerdict>> list = new List<KeyValuePair<MatrixCell, PolicyVerdict>>();
            for (int c = 0; c < Cells.Length; c++)
            {
                for (int p = 0; p < Cells[c].Verdicts.Length; p++)
                {
                    if (Cells[c].Verdicts[p].IsConflict) list.Add(new KeyValuePair<MatrixCell, PolicyVerdict>(Cells[c], Cells[c].Verdicts[p]));
                }
            }

            return list;
        }
    }

    /// <summary>Tüm MVP çalışmasının çıktısı (rapor yazıcılarının girdisi).</summary>
    public sealed class CohortStudy
    {
        public CohortStudy(CohortParams baseParams, CohortScale scale, SkillProfile profile, string[] policyNames, AxisSweep[] axes,
            HeatMap heatMap, ComparisonMatrix matrix, RhythmReport rhythm, int recordCount, int levelCount, long totalAttempts, long totalRuns)
        {
            BaseParams = baseParams;
            Scale = scale;
            Profile = profile;
            PolicyNames = policyNames;
            Axes = axes;
            HeatMap = heatMap;
            Matrix = matrix;
            Rhythm = rhythm;
            RecordCount = recordCount;
            LevelCount = levelCount;
            TotalAttempts = totalAttempts;
            TotalRuns = totalRuns;
        }

        public CohortParams BaseParams { get; }
        public CohortScale Scale { get; }
        public SkillProfile Profile { get; }
        public string[] PolicyNames { get; }
        public AxisSweep[] Axes { get; }
        public HeatMap HeatMap { get; }
        public ComparisonMatrix Matrix { get; }
        public RhythmReport Rhythm { get; }
        public int RecordCount { get; }
        public int LevelCount { get; }

        /// <summary>Çalışmadaki tüm koşuların toplam deneme çekimi (hız ölçümü için).</summary>
        public long TotalAttempts { get; }

        public long TotalRuns { get; }

        /// <summary>
        /// Kayıtların kaynağı (ör. sentetik fikstür ya da paket (b) çıktısı); rapora yazılır. İçinde "sentet" geçiyorsa
        /// (büyük-küçük harf duyarsız; "SENTETİK" dahil) rapor en başta "SENTETİK KAYIT" şeridi çıkarır.
        /// </summary>
        public string RecordSource { get; set; } = "belirtilmedi";

        /// <summary>Çağıranın beyanı: docs/owner-failure-criterion.md bu koşuda var mıydı (yazıcı dosya okumaz).</summary>
        public bool OwnerCriterionPresent { get; set; }

        public bool IsSyntheticSource => RecordSource != null && RecordSource.IndexOf("sentet", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>Duyarlılık analizi: tek eksen taraması, b_near x g ısı haritası, karşılaştırma matrisi ve MVP çalışması.</summary>
    public static class SensitivitySweep
    {
        /// <summary>
        /// MVP politikaları (§10.2): None, FrustrationGated, RewardedAd, Adaptive (Adaptive henüz iskelet olabilir) ve
        /// FixedExtraMoves (naif cömertlik tabanı, ürün adayı değil; §10.4 izleme listesinin 7.1 satırı için).
        /// </summary>
        public static IRescuePolicy[] MvpPolicies()
        {
            return new IRescuePolicy[]
            {
                new NoRescuePolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy(), new AdaptiveRescuePolicy(), new FixedExtraMovesPolicy()
            };
        }

        /// <summary>Tek parametre noktası: her politika, her tekrar (tohum BaseSeed + r; tüm politikalarda aynı).</summary>
        public static RunSet RunPoint(CohortModel model, CohortParams p, SkillProfile profile, IReadOnlyList<IRescuePolicy> policies, CohortScale scale)
        {
            string[] names = new string[policies.Count];
            CohortResult[][] results = new CohortResult[policies.Count][];
            for (int i = 0; i < policies.Count; i++)
            {
                names[i] = policies[i].Name;
                results[i] = new CohortResult[scale.Repeats];
                for (int r = 0; r < scale.Repeats; r++)
                    results[i][r] = model.Run(p, profile, policies[i], scale.Players, scale.Days, scale.BaseSeed + (ulong)r);
            }

            return new RunSet(names, results);
        }

        /// <summary>Tek eksen taraması: diğer parametreler <paramref name="baseParams"/>'ta kalır.</summary>
        public static AxisSweep SweepAxis(CohortModel model, CohortParams baseParams, SkillProfile profile, CohortParam axis,
            double[] values, IReadOnlyList<IRescuePolicy> policies, CohortScale scale)
        {
            RunSet[] points = new RunSet[values.Length];
            for (int i = 0; i < values.Length; i++)
                points[i] = RunPoint(model, baseParams.With(axis, values[i]), profile, policies, scale);
            return new AxisSweep(axis, (double[])values.Clone(), points);
        }

        public static HeatMap SweepHeatMap(CohortModel model, CohortParams baseParams, SkillProfile profile,
            double[] bNearValues, double[] gValues, IReadOnlyList<IRescuePolicy> policies, CohortScale scale)
        {
            RunSet[,] cells = new RunSet[bNearValues.Length, gValues.Length];
            for (int b = 0; b < bNearValues.Length; b++)
            {
                for (int g = 0; g < gValues.Length; g++)
                {
                    CohortParams p = baseParams.With(CohortParam.BNear, bNearValues[b]).With(CohortParam.G, gValues[g]);
                    cells[b, g] = RunPoint(model, p, profile, policies, scale);
                }
            }

            return new HeatMap((double[])bNearValues.Clone(), (double[])gValues.Clone(), cells);
        }

        public static ComparisonMatrix BuildMatrix(CohortModel model, CohortParams baseParams, IReadOnlyList<SkillProfile> profiles,
            IReadOnlyList<ScenarioDef> scenarios, IReadOnlyList<IRescuePolicy> policies, CohortScale scale)
        {
            string[] names = new string[policies.Count];
            for (int i = 0; i < names.Length; i++) names[i] = policies[i].Name;
            int baseline = BaselineIndex(names);
            List<RunSet> runSets = new List<RunSet>();
            List<CohortParams> parameters = new List<CohortParams>();
            for (int pr = 0; pr < profiles.Count; pr++)
            {
                for (int s = 0; s < scenarios.Count; s++)
                {
                    CohortParams p = baseParams.WithScenario(scenarios[s]);
                    parameters.Add(p);
                    runSets.Add(RunPoint(model, p, profiles[pr], policies, scale));
                }
            }

            // Hüküm, tüm matris hücreleri koşulduktan sonra verilir: "bilgi yok" kuralı matrisin tamamına bakar.
            VerdictBasis[] bases = VerdictBasis.ForPairs(runSets, names.Length, baseline);
            List<MatrixCell> cells = new List<MatrixCell>();
            int k = 0;
            for (int pr = 0; pr < profiles.Count; pr++)
            {
                for (int s = 0; s < scenarios.Count; s++, k++)
                {
                    PolicyVerdict[] verdicts = new PolicyVerdict[names.Length];
                    for (int i = 0; i < names.Length; i++) verdicts[i] = ConflictMarker.Evaluate(runSets[k], i, baseline, bases[i]);
                    cells.Add(new MatrixCell(profiles[pr], scenarios[s], parameters[k], runSets[k], verdicts));
                }
            }

            return new ComparisonMatrix(names, cells.ToArray());
        }

        /// <summary>
        /// MVP çalışması (§10.2): tek "orta" profil; ısı haritası b_near x g; tek eksen taraması b_near, g, q0;
        /// üç senaryo matrisi. Diğer parametreler aralık ortasında.
        /// </summary>
        public static CohortStudy RunMvp(RecordTable table, CohortScale scale, IReadOnlyList<IRescuePolicy> policies)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            string[] names = new string[policies.Count];
            for (int i = 0; i < names.Length; i++) names[i] = policies[i].Name;
            BaselineIndex(names);

            CohortModel model = new CohortModel(table, scale.Preview);
            CohortParams baseParams = CohortParams.Default();
            SkillProfile profile = CohortParams.MidProfile;
            long attempts = 0, runs = 0;

            CohortParam[] axisParams = { CohortParam.BNear, CohortParam.G, CohortParam.QZero };
            AxisSweep[] axes = new AxisSweep[axisParams.Length];
            for (int a = 0; a < axes.Length; a++)
            {
                axes[a] = SweepAxis(model, baseParams, profile, axisParams[a], CohortParams.Range(axisParams[a]).Points(scale.GridPoints), policies, scale);
                for (int i = 0; i < axes[a].Points.Length; i++)
                {
                    attempts += axes[a].Points[i].TotalAttempts;
                    runs += policies.Count * scale.Repeats;
                }
            }

            HeatMap heat = SweepHeatMap(model, baseParams, profile, CohortParams.Range(CohortParam.BNear).Points(scale.GridPoints),
                CohortParams.Range(CohortParam.G).Points(scale.GridPoints), policies, scale);
            foreach (RunSet cell in heat.Cells)
            {
                attempts += cell.TotalAttempts;
                runs += policies.Count * scale.Repeats;
            }

            ComparisonMatrix matrix = BuildMatrix(model, baseParams, new[] { profile }, CohortParams.Scenarios, policies, scale);
            for (int c = 0; c < matrix.Cells.Length; c++)
            {
                attempts += matrix.Cells[c].Runs.TotalAttempts;
                runs += policies.Count * scale.Repeats;
            }

            RhythmReport rhythm = SatisfactionMetrics.Rhythm(table, scale.Preview);
            return new CohortStudy(baseParams, scale, profile, names, axes, heat, matrix, rhythm, table.Count, table.Levels.Count, attempts, runs);
        }

        /// <summary>Karşılaştırma tabanı olan "None" politikasının sırası; yoksa açık hata.</summary>
        public static int BaselineIndex(IReadOnlyList<string> policyNames)
        {
            for (int i = 0; i < policyNames.Count; i++)
            {
                if (string.Equals(policyNames[i], "None", StringComparison.Ordinal)) return i;
            }

            throw new ArgumentException("politika listesinde karşılaştırma tabanı 'None' (NoRescuePolicy) yok");
        }
    }
}
