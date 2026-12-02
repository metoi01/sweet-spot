using System;
using System.Collections.Generic;

namespace SweetSpot.Cohort
{
    public enum CriterionStatus
    {
        NotTriggered = 0,
        Triggered = 1,

        /// <summary>Gereken politika ya da matris hücresi bu çalışmada yok; ölçüt değerlendirilemedi.</summary>
        NotEvaluable = 2
    }

    /// <summary>Tek bir ölçütün sonucu ve dayanak hücreleri (her biri "kaynak, yer, ölçüt: fark ±yarı genişlik").</summary>
    public sealed class CriterionCheck
    {
        public CriterionCheck(string id, CriterionStatus status, List<string> evidence)
        {
            Id = id;
            Status = status;
            Evidence = evidence;
        }

        public string Id { get; }
        public CriterionStatus Status { get; }
        public List<string> Evidence { get; }
    }

    /// <summary>docs/owner-failure-criterion.md ölçütlerinin bir çalışmaya uygulanması.</summary>
    public sealed class OwnerCriterionResult
    {
        public OwnerCriterionResult(CriterionCheck a, CriterionCheck b, CriterionCheck c, CriterionCheck d, CriterionCheck success, string overall)
        {
            A = a;
            B = b;
            C = c;
            D = d;
            Success = success;
            Overall = overall;
        }

        public CriterionCheck A { get; }
        public CriterionCheck B { get; }
        public CriterionCheck C { get; }
        public CriterionCheck D { get; }

        /// <summary>Başarı koşulu: Triggered = sağlandı (orta senaryoda hayal kırıklığı sıklığı None'a göre anlamlı düşük).</summary>
        public CriterionCheck Success { get; }

        /// <summary>BAŞARISIZ, KISMİ BAŞARISIZ, BAŞARILI, SONUÇSUZ ya da DEĞERLENDİRİLEMEDİ.</summary>
        public string Overall { get; }
    }

    /// <summary>
    /// docs/owner-failure-criterion.md (koşudan önce commit edildi) ölçütlerini kohort çalışmasının KENDİ değerlerinden hesaplar:
    /// raporun CSV hücrelerinin yazıldığı aynı <see cref="RunSet"/>'ler ve aynı kurallar (yön yalnız %95 aralığı sıfırı dışlıyorsa;
    /// bilgi taşımayan eksen yön sayılmaz). Sonuç cümlesi sabit değildir; durum ve dayanak hücreler veriden çıkar.
    /// </summary>
    public static class OwnerCriterion
    {
        public const string PolicyName = "Adaptive";
        public const string AdBaselineName = "RewardedAd";
        public const string Failed = "BAŞARISIZ";
        public const string PartiallyFailed = "KISMİ BAŞARISIZ";
        public const string Succeeded = "BAŞARILI";
        public const string Inconclusive = "SONUÇSUZ";
        public const string NotEvaluated = "DEĞERLENDİRİLEMEDİ";

        /// <summary>Adaptive çalışmada yoksa null.</summary>
        public static OwnerCriterionResult Evaluate(CohortStudy s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            int adaptive = IndexOf(s.PolicyNames, PolicyName);
            if (adaptive < 0) return null;
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            int ad = IndexOf(s.PolicyNames, AdBaselineName);
            MatrixCell mid = MidCell(s);
            List<RunSet> matrixScope = new List<RunSet>(ComparisonMatrix.Scope(s.Matrix.Cells));
            List<RunSet> heatScope = new List<RunSet>();
            foreach (RunSet cell in s.HeatMap.Cells) heatScope.Add(cell);
            VerdictBasis heatBasis = VerdictBasis.From(heatScope, new[] { adaptive, baseline });
            VerdictBasis matrixBasis = s.Matrix.BasisFor(adaptive);

            CriterionCheck a = CheckA(s, adaptive, baseline, matrixBasis, heatBasis);
            CriterionCheck b = CheckB(mid, matrixScope, adaptive, baseline);
            CriterionCheck c = CheckC(s, adaptive, baseline, heatBasis);
            CriterionCheck d = CheckD(mid, matrixScope, adaptive, ad);
            CriterionCheck success = CheckSuccess(mid, matrixBasis, adaptive, baseline);
            return new OwnerCriterionResult(a, b, c, d, success, Overall(a, b, c, d, success));
        }

        /// <summary>Öncelik: (b) ya da (d) → BAŞARISIZ; (a) ya da (c) → KISMİ BAŞARISIZ; başarı koşulu → BAŞARILI; aksi → SONUÇSUZ.</summary>
        public static string Overall(CriterionCheck a, CriterionCheck b, CriterionCheck c, CriterionCheck d, CriterionCheck success)
        {
            if (b.Status == CriterionStatus.Triggered || d.Status == CriterionStatus.Triggered) return Failed;
            if (a.Status == CriterionStatus.Triggered || c.Status == CriterionStatus.Triggered) return PartiallyFailed;
            if (b.Status == CriterionStatus.NotEvaluable || d.Status == CriterionStatus.NotEvaluable || success.Status == CriterionStatus.NotEvaluable)
                return NotEvaluated;
            return success.Status == CriterionStatus.Triggered ? Succeeded : Inconclusive;
        }

        /// <summary>Orta senaryo: matrisin (profil "Orta", senaryo "orta") hücresi; yoksa null.</summary>
        public static MatrixCell MidCell(CohortStudy s)
        {
            string profile = CohortParams.MidProfile.Name, scenario = CohortParams.MidScenario.Name;
            for (int i = 0; i < s.Matrix.Cells.Length; i++)
            {
                MatrixCell cell = s.Matrix.Cells[i];
                if (string.Equals(cell.Profile.Name, profile, StringComparison.Ordinal) && string.Equals(cell.Scenario.Name, scenario, StringComparison.Ordinal))
                    return cell;
            }

            return null;
        }

        // (a) ARPDAU proxy ya da D7, None'a göre anlamlı negatif: matris, ısı haritası, tek eksen noktaları.
        private static CriterionCheck CheckA(CohortStudy s, int p, int baseline, VerdictBasis matrixBasis, VerdictBasis heatBasis)
        {
            List<string> evidence = new List<string>();
            CohortMetric[] metrics = { CohortMetric.Arpdau, CohortMetric.D7 };
            foreach (CohortMetric metric in metrics)
            {
                if (Informs(matrixBasis, metric))
                {
                    foreach (MatrixCell cell in s.Matrix.Cells)
                    {
                        Interval d = cell.Runs.Diff(p, baseline, metric);
                        if (d.SignificantSign < 0) evidence.Add("matris, " + cell.Profile.Name + " / " + cell.Scenario.Name + ", " + CohortMetrics.Name(metric) + ": " + Show(d));
                    }
                }

                if (Informs(heatBasis, metric))
                {
                    HeatMap h = s.HeatMap;
                    for (int b = 0; b < h.BNearValues.Length; b++)
                    {
                        for (int g = 0; g < h.GValues.Length; g++)
                        {
                            Interval d = h.Cells[b, g].Diff(p, baseline, metric);
                            if (d.SignificantSign < 0)
                                evidence.Add("ısı haritası, b_near " + Num(h.BNearValues[b]) + ", g " + Num(h.GValues[g]) + ", " + CohortMetrics.Name(metric) + ": " + Show(d));
                        }
                    }
                }

                foreach (AxisSweep axis in s.Axes)
                {
                    if (!InformationRule.IsInformative(axis.Points, metric, new[] { p, baseline })) continue;
                    for (int i = 0; i < axis.Values.Length; i++)
                    {
                        Interval d = axis.Points[i].Diff(p, baseline, metric);
                        if (d.SignificantSign < 0)
                            evidence.Add("tek eksen " + CohortParams.Symbol(axis.Axis) + " = " + Num(axis.Values[i]) + ", " + CohortMetrics.Name(metric) + ": " + Show(d));
                    }
                }
            }

            return new CriterionCheck("a", evidence.Count > 0 ? CriterionStatus.Triggered : CriterionStatus.NotTriggered, evidence);
        }

        // (b) Orta senaryoda ARPDAU proxy, D7 ve D1'in hiçbiri None'a göre anlamlı pozitif değil.
        private static CriterionCheck CheckB(MatrixCell mid, List<RunSet> matrixScope, int p, int baseline)
        {
            List<string> evidence = new List<string>();
            if (mid == null) return new CriterionCheck("b", CriterionStatus.NotEvaluable, evidence);
            bool anyPositive = false;
            CohortMetric[] metrics = { CohortMetric.Arpdau, CohortMetric.D7, CohortMetric.D1 };
            foreach (CohortMetric metric in metrics)
            {
                bool informative = InformationRule.IsInformative(matrixScope, metric, new[] { p, baseline });
                Interval d = mid.Runs.Diff(p, baseline, metric);
                bool positive = informative && d.SignificantSign > 0;
                anyPositive |= positive;
                evidence.Add("matris, orta, " + CohortMetrics.Name(metric) + " (Adaptive - None): " + (informative ? Show(d) : "bilgi yok") + (positive ? " (anlamlı pozitif)" : " (anlamlı pozitif değil)"));
            }

            return new CriterionCheck("b", anyPositive ? CriterionStatus.NotTriggered : CriterionStatus.Triggered, evidence);
        }

        // (c) Isı haritası ya da matriste Adaptive için en az bir Çatışma hücresi.
        private static CriterionCheck CheckC(CohortStudy s, int p, int baseline, VerdictBasis heatBasis)
        {
            List<string> evidence = new List<string>();
            HeatMap h = s.HeatMap;
            for (int b = 0; b < h.BNearValues.Length; b++)
            {
                for (int g = 0; g < h.GValues.Length; g++)
                {
                    PolicyVerdict v = ConflictMarker.Evaluate(h.Cells[b, g], p, baseline, heatBasis);
                    if (v.IsConflict) evidence.Add("ısı haritası, b_near " + Num(h.BNearValues[b]) + ", g " + Num(h.GValues[g]) + ": " + ConflictText(v));
                }
            }

            foreach (MatrixCell cell in s.Matrix.Cells)
            {
                PolicyVerdict v = cell.Verdicts[p];
                if (v.IsConflict) evidence.Add("matris, " + cell.Profile.Name + " / " + cell.Scenario.Name + ": " + ConflictText(v));
            }

            return new CriterionCheck("c", evidence.Count > 0 ? CriterionStatus.Triggered : CriterionStatus.NotTriggered, evidence);
        }

        // (d) Orta senaryoda hem ARPDAU proxy hem D7, RewardedAd'e göre anlamlı negatif.
        private static CriterionCheck CheckD(MatrixCell mid, List<RunSet> matrixScope, int p, int ad)
        {
            List<string> evidence = new List<string>();
            if (mid == null || ad < 0) return new CriterionCheck("d", CriterionStatus.NotEvaluable, evidence);
            bool allNegative = true;
            CohortMetric[] metrics = { CohortMetric.Arpdau, CohortMetric.D7 };
            foreach (CohortMetric metric in metrics)
            {
                bool informative = InformationRule.IsInformative(matrixScope, metric, new[] { p, ad });
                Interval d = mid.Runs.Diff(p, ad, metric);
                bool negative = informative && d.SignificantSign < 0;
                allNegative &= negative;
                evidence.Add("matris, orta, " + CohortMetrics.Name(metric) + " (Adaptive - RewardedAd): " + (informative ? Show(d) : "bilgi yok") + (negative ? " (anlamlı negatif)" : " (anlamlı negatif değil)"));
            }

            return new CriterionCheck("d", allNegative ? CriterionStatus.Triggered : CriterionStatus.NotTriggered, evidence);
        }

        // Başarı koşulu: orta senaryoda hayal kırıklığı sıklığı None'a göre anlamlı negatif (düşük = önde).
        private static CriterionCheck CheckSuccess(MatrixCell mid, VerdictBasis matrixBasis, int p, int baseline)
        {
            List<string> evidence = new List<string>();
            if (mid == null) return new CriterionCheck("başarı", CriterionStatus.NotEvaluable, evidence);
            Interval d = mid.Runs.Diff(p, baseline, CohortMetric.FrustrationPer100);
            bool ahead = matrixBasis.Frustration && d.SignificantSign < 0;
            evidence.Add("matris, orta, " + CohortMetrics.Name(CohortMetric.FrustrationPer100) + " (Adaptive - None): "
                + (matrixBasis.Frustration ? Show(d) : "bilgi yok") + (ahead ? " (anlamlı negatif: tatmin önde)" : " (anlamlı negatif değil)"));
            return new CriterionCheck("başarı", ahead ? CriterionStatus.Triggered : CriterionStatus.NotTriggered, evidence);
        }

        private static string ConflictText(PolicyVerdict v)
        {
            return "gelir/tutma " + Word(v.Economic) + ", tatmin " + Word(v.Satisfaction) + "; D7 farkı " + Show(v.D7Diff) + ", ARPDAU farkı " + Show(v.ArpdauDiff)
                + ", hayal kırıklığı farkı " + Show(v.FrustrationDiff);
        }

        private static string Word(Verdict v)
        {
            switch (v)
            {
                case Verdict.Ahead: return "önde";
                case Verdict.Behind: return "geride";
                case Verdict.Mixed: return "karışık";
                case Verdict.NoInformation: return "hüküm yok";
                default: return "belirsiz";
            }
        }

        private static bool Informs(VerdictBasis basis, CohortMetric metric)
        {
            return metric == CohortMetric.D7 ? basis.D7 : metric == CohortMetric.Arpdau ? basis.Arpdau : basis.Frustration;
        }

        private static int IndexOf(string[] names, string name)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal)) return i;
            }

            return -1;
        }

        private static string Num(double value)
        {
            return CohortReportWriter.Number(value);
        }

        private static string Show(Interval d)
        {
            return CohortReportWriter.SignedDiff(d);
        }
    }
}
