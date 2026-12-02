using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// Kohort çalışmasının Markdown ve CSV çıktıları (§10.3, §10.4, §11.3). Tüm sayı yazımı
    /// <see cref="CultureInfo.InvariantCulture"/>; satır sonu her zaman '\n'; UTF-8 BOM'suz. Aynı çalışma aynı baytları verir.
    /// Dil kuralı: her tablo başlığında "Simüle; gerçek oyuncu verisi değildir."; tek sayılık gelir iddiası yok; sonuç
    /// yönü yorumlanmaz, yalnız aralıklar ve kırılma noktaları sunulur.
    /// </summary>
    public static class CohortReportWriter
    {
        public const string Disclaimer = "Simüle edilmiştir; gerçek oyuncu verisi değildir.";
        public const string TableNote = "Simüle; gerçek oyuncu verisi değildir.";

        /// <summary>Her CSV çıktısının ilk satırı (RecordTable '#' satırlarını yorum sayar).</summary>
        public const string CsvComment = "# " + TableNote;

        /// <summary>Kayıt kaynağı sentetikse raporun ilk satırı.</summary>
        public const string SyntheticBanner = "> **SENTETİK KAYIT: sonuç değildir, yalnız düzenek denemesi.**";

        /// <summary>FixedExtraMoves politikasının rapordaki notu.</summary>
        public const string NaiveBaselineNote = "naif cömertlik tabanı (ürün adayı değil)";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly CohortMetric[] MatrixMetrics =
        {
            CohortMetric.D1, CohortMetric.D3, CohortMetric.D7, CohortMetric.Arpdau, CohortMetric.FrustrationPer100, CohortMetric.RescueMomentRatio,
            CohortMetric.CelebrationPerAttempt, CohortMetric.FlowRatio
        };

        private static readonly CohortMetric[] HeatMetrics = { CohortMetric.D7, CohortMetric.Arpdau, CohortMetric.FrustrationPer100, CohortMetric.ContinueConversion };

        /// <summary>UTF-8, BOM'suz bayt dizisi (dosyaya yazılacak biçim).</summary>
        public static byte[] Utf8(string text)
        {
            return new UTF8Encoding(false).GetBytes(text);
        }

        // ------------------------------------------------------------------ Markdown

        public static string Markdown(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(TableNote).Append("\n\n");
            if (s.IsSyntheticSource)
            {
                sb.Append(SyntheticBanner).Append(" Kayıt kaynağı: ").Append(s.RecordSource)
                  .Append(". Bu dosyadaki sayıların hiçbiri sonuç olarak sunulamaz.\n\n");
            }

            sb.Append("# Sweet Spot: kohort, duyarlılık ve tatmin raporu\n\n");
            sb.Append('*').Append(Disclaimer).Append("*\n\n");
            sb.Append("Bu rapor parametrik simülasyondur: oyuncu davranışı §10.2'deki VARSAYIM parametreleriyle üretilir ve bu parametrelerin hiçbiri ")
              .Append("gerçek veriye dayanmaz. Tek sayılık bir gelir ya da tutma iddiası yoktur; yalnız hangi varsayım aralığında hangi politikanın ")
              .Append("önde/geride olduğu ve farkın belirsiz kaldığı bölgeler gösterilir. Gerçek karar için gerçek oyuncularla A/B testi gerekir.\n\n");

            InformationBox(sb, s);
            Summary(sb, s);
            Assumptions(sb, s);
            MatrixSection(sb, s);
            SatisfactionSection(sb, s);
            HeatMapSection(sb, s);
            BreakpointSection(sb, s);
            WatchlistSection(sb, s);
            LimitsSection(sb, s);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ "bilgi yok" kuralı

        private static List<RunSet> MatrixScope(CohortStudy s)
        {
            return new List<RunSet>(ComparisonMatrix.Scope(s.Matrix.Cells));
        }

        private static List<RunSet> HeatScope(CohortStudy s)
        {
            List<RunSet> list = new List<RunSet>();
            foreach (RunSet cell in s.HeatMap.Cells) list.Add(cell);
            return list;
        }

        private static VerdictBasis[] HeatBases(CohortStudy s)
        {
            return VerdictBasis.ForPairs(HeatScope(s), s.PolicyNames.Length, SensitivitySweep.BaselineIndex(s.PolicyNames));
        }

        private static string NoInfoText(double constant, string where)
        {
            return "bilgi yok (tüm " + where + " sabit: " + Fixed(constant, 3) + ")";
        }

        /// <summary>
        /// Bir ölçütün kapsamdaki bilgi durumu: tüm koşularda sabitse "bilgi yok (tüm hücrelerde sabit: X)"; değilse ama bazı
        /// politika - None karşılaştırmalarında iki politika da sabitse o karşılaştırmalar adıyla yazılır; aksi halde "bilgi var".
        /// </summary>
        private static string InformationText(CohortStudy s, List<RunSet> scope, CohortMetric metric)
        {
            double constant;
            if (InformationRule.IsConstant(scope, metric, out constant)) return NoInfoText(constant, "hücrelerde");
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            StringBuilder pairs = new StringBuilder();
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                double c;
                if (!InformationRule.IsConstant(scope, metric, new[] { p, baseline }, out c)) continue;
                if (pairs.Length > 0) pairs.Append(", ");
                pairs.Append(s.PolicyNames[p]).Append(" - None (sabit ").Append(Fixed(c, 3)).Append(')');
            }

            if (pairs.Length == 0) return "bilgi var";
            return "şu karşılaştırmalarda bilgi yok (iki politika da tüm hücrelerde sabit; değer çift başına parantez içinde): " + pairs
                + "; diğer karşılaştırmalarda bilgi var";
        }

        private static string EconomicBasisText(VerdictBasis basis)
        {
            if (basis.D7 && basis.Arpdau) return "D7 ve ARPDAU proxy";
            if (basis.D7) return "yalnız D7";
            if (basis.Arpdau) return "yalnız ARPDAU proxy";
            return "hüküm yok (D7 ve ARPDAU proxy bilgi taşımıyor)";
        }

        private static string SatisfactionBasisText(VerdictBasis basis)
        {
            return basis.Frustration ? CohortMetrics.Name(CohortMetric.FrustrationPer100) : "hüküm yok (hayal kırıklığı sıklığı bilgi taşımıyor)";
        }

        /// <summary>Gelir/tutma hükmü; dayanak eksik (bir eksen bilgi taşımıyor) ise parantez içinde dayanak yazılır.</summary>
        /// <remarks>
        /// İki eksen de bilgi taşırken yön yalnız birinden geliyorsa (öteki %95 aralığı sıfırı kapsıyor) dayanak
        /// "ARPDAU proxy; D7 belirsiz" biçiminde yazılır: yön anlamlı eksenden okunur, belirsiz eksen yön sayılmaz (§4 kural 3).
        /// </remarks>
        private static string EconomicVerdictText(PolicyVerdict v, VerdictBasis basis)
        {
            if (v.Economic == Verdict.NoInformation) return VerdictText(v.Economic);
            if (!(basis.D7 && basis.Arpdau)) return VerdictText(v.Economic) + " (" + EconomicBasisText(basis) + ")";
            if (v.Economic == Verdict.Ahead || v.Economic == Verdict.Behind)
            {
                bool d7 = v.D7Diff.SignificantSign != 0;
                bool arpdau = v.ArpdauDiff.SignificantSign != 0;
                if (arpdau && !d7) return VerdictText(v.Economic) + " (ARPDAU proxy; D7 belirsiz)";
                if (d7 && !arpdau) return VerdictText(v.Economic) + " (D7; ARPDAU proxy belirsiz)";
            }

            return VerdictText(v.Economic);
        }

        /// <summary>Fark hücresi: ± yarı genişlikle; %95 aralığı sıfırı kapsıyorsa sonunda `~` (belirsiz).</summary>
        private static string ShowDiff(Interval d)
        {
            return ShowSigned(d) + (d.IsDefined && d.ContainsZero ? "~" : string.Empty);
        }

        private static void InformationBox(StringBuilder sb, CohortStudy s)
        {
            List<string> lines = new List<string>();
            List<RunSet> matrix = MatrixScope(s);
            List<RunSet> heat = HeatScope(s);
            for (int m = 0; m < MatrixMetrics.Length; m++)
            {
                string text = InformationText(s, matrix, MatrixMetrics[m]);
                if (text != "bilgi var") lines.Add("matris: " + CohortMetrics.Name(MatrixMetrics[m]) + ": " + text);
            }

            for (int m = 0; m < HeatMetrics.Length; m++)
            {
                string text = InformationText(s, heat, HeatMetrics[m]);
                if (text != "bilgi var") lines.Add("ısı haritası: " + CohortMetrics.Name(HeatMetrics[m]) + ": " + text);
            }

            sb.Append("> **Bilgi taşımayan eksenler (bu koşu).** ");
            if (lines.Count == 0)
            {
                sb.Append("Bu koşuda matris ve ısı haritası ölçütlerinin her biri, her karşılaştırmada en az bir koşuda farklı değer aldı.\n");
            }
            else
            {
                sb.Append("Şu ölçütler kapsamlarındaki TÜM koşularda (tüm hücreler ve tekrarlar; belirtilen politikalar) aynı değeri aldı; ")
                  .Append("orada fark taşımazlar ve Çatışma ile önde/geride hükümlerine katılmaz:\n");
                for (int i = 0; i < lines.Count; i++) sb.Append("> - ").Append(lines[i]).Append('\n');
            }

            sb.Append(">\n> Hüküm yalnız bilgi taşıyan eksenlere dayanır. Karşılaştırma başına dayanak:\n");
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            VerdictBasis[] heatBases = HeatBases(s);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int p = 0; p < s.PolicyNames.Length; p++)
                {
                    if (p == baseline) continue;
                    VerdictBasis b = pass == 0 ? s.Matrix.BasisFor(p) : heatBases[p];
                    sb.Append("> - ").Append(pass == 0 ? "matris, " : "ısı haritası, ").Append(s.PolicyNames[p]).Append(" - None: gelir/tutma = ")
                      .Append(EconomicBasisText(b)).Append("; tatmin = ").Append(SatisfactionBasisText(b)).Append('\n');
                }
            }

            sb.Append(">\n> D1 ve D3 koşudan sonra eklendi; yalnız bilgi verir, hükme katılmaz (önceden yazılmış karar kuralları D7 ve ARPDAU proxy ile sınırlıdır).\n");
            sb.Append(">\n> ").Append(CohortParams.PerLossNote).Append("\n\n");
        }

        private static string PolicyLabel(string name)
        {
            return string.Equals(name, "FixedExtraMoves", StringComparison.Ordinal) ? name + ": " + NaiveBaselineNote : name;
        }

        private static PolicyVerdict ZoneVerdict(CohortStudy s, VerdictBasis[] heatBases, int p, int b, int g)
        {
            return ConflictMarker.Evaluate(s.HeatMap.Cells[b, g], p, SensitivitySweep.BaselineIndex(s.PolicyNames), heatBases[p]);
        }

        private static string ZoneLetters(PolicyVerdict v)
        {
            return VerdictLetter(v.Economic) + "/" + VerdictLetter(v.Satisfaction) + (v.IsConflict ? "!" : string.Empty);
        }

        private static readonly int[][] Neighbours = { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } };

        /// <summary>Isı haritası Çatışma hücresi: politika, b_near, g, ayrışan eksenler, farklar, komşu hücrelerin durumu (yalnız gözlem).</summary>
        private static int HeatConflictLines(StringBuilder sb, CohortStudy s, VerdictBasis[] heatBases, bool write)
        {
            HeatMap h = s.HeatMap;
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            int count = 0;
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                for (int b = 0; b < h.BNearValues.Length; b++)
                {
                    for (int g = 0; g < h.GValues.Length; g++)
                    {
                        PolicyVerdict v = ZoneVerdict(s, heatBases, p, b, g);
                        if (!v.IsConflict) continue;
                        count++;
                        if (!write) continue;
                        sb.Append("- **Çatışma (ısı haritası)**: ").Append(s.PolicyNames[p]).Append(", b_near = ").Append(Num(h.BNearValues[b]))
                          .Append(", g = ").Append(Num(h.GValues[g])).Append(": gelir/tutma ").Append(EconomicVerdictText(v, heatBases[p]))
                          .Append(", tatmin ").Append(VerdictText(v.Satisfaction)).Append("; D7 farkı ").Append(heatBases[p].D7 ? ShowDiff(v.D7Diff) : "bilgi yok")
                          .Append(", ARPDAU farkı ").Append(heatBases[p].Arpdau ? ShowDiff(v.ArpdauDiff) : "bilgi yok")
                          .Append(", hayal kırıklığı farkı ").Append(heatBases[p].Frustration ? ShowDiff(v.FrustrationDiff) : "bilgi yok")
                          .Append("; komşu hücreler: ");
                        int neighbourConflicts = 0, shown = 0;
                        for (int n = 0; n < Neighbours.Length; n++)
                        {
                            int nb = b + Neighbours[n][0], ng = g + Neighbours[n][1];
                            if (nb < 0 || ng < 0 || nb >= h.BNearValues.Length || ng >= h.GValues.Length) continue;
                            PolicyVerdict w = ZoneVerdict(s, heatBases, p, nb, ng);
                            if (w.IsConflict) neighbourConflicts++;
                            if (shown++ > 0) sb.Append(", ");
                            sb.Append("(").Append(Num(h.BNearValues[nb])).Append("; ").Append(Num(h.GValues[ng])).Append(") ").Append(ZoneLetters(w));
                        }

                        if (neighbourConflicts == 0) sb.Append("; kırılgan (§5): komşu hücrelerin hiçbirinde Çatışma yok");
                        else sb.Append("; komşu Çatışma hücresi: ").Append(I(neighbourConflicts));
                        sb.Append('\n');
                    }
                }
            }

            return count;
        }

        private static string NoneOrCount(string where, int count)
        {
            return count == 0 ? "Bu koşuda " + where + " Çatışma hücresi yok." : where + " Çatışma hücresi: " + I(count) + ".";
        }

        private static void Summary(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 1. Özet\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            List<KeyValuePair<MatrixCell, PolicyVerdict>> conflicts = s.Matrix.Conflicts();
            int baseline = SensitivitySweep.BaselineIndex(s.Matrix.PolicyNames);
            VerdictBasis[] heatBases = HeatBases(s);
            bool anyJudgeable = false;
            for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
            {
                VerdictBasis b = s.Matrix.BasisFor(p);
                if (p != baseline && (b.D7 || b.Arpdau) && b.Frustration) anyJudgeable = true;
            }

            int heatConflicts = HeatConflictLines(sb, s, heatBases, false);
            sb.Append("### 1.1 Çatışmalar\n\n");
            sb.Append("Çatışma = gelir/tutma sıralaması ile tatmin sıralaması çelişen (hücre, politika) çifti; ısı haritası ve matris hücreleri birlikte ")
              .Append("sayılır. Karşılaştırma tabanı None; yalnız %95 aralığı sıfırı dışlayan fark yön sayılır (aralıklar çoklu karşılaştırma için ")
              .Append("düzeltilmemiştir). Yalnız bilgi taşıyan eksenler kullanılır; dayanak eksikse gelir/tutma hükmünün yanında parantez içinde yazılır.\n\n");
            sb.Append("Toplam: ısı haritasında ").Append(I(heatConflicts)).Append(", matriste ").Append(I(conflicts.Count)).Append(" Çatışma hücresi.\n\n");

            sb.Append(NoneOrCount("ısı haritasında", heatConflicts)).Append('\n');
            if (heatConflicts > 0)
            {
                sb.Append('\n');
                HeatConflictLines(sb, s, heatBases, true);
            }

            sb.Append('\n');
            if (!anyJudgeable)
            {
                sb.Append("Matriste Çatışma için hüküm yok: hiçbir karşılaştırmada iki tarafın da bilgi taşıyan ekseni yok.\n\n");
            }
            else
            {
                sb.Append(NoneOrCount("matriste", conflicts.Count)).Append('\n');
                if (conflicts.Count > 0)
                {
                    sb.Append('\n');
                    for (int i = 0; i < conflicts.Count; i++)
                    {
                        MatrixCell cell = conflicts[i].Key;
                        PolicyVerdict v = conflicts[i].Value;
                        sb.Append("- **Çatışma**: ").Append(CellName(cell)).Append(" / ").Append(s.Matrix.PolicyNames[v.PolicyIndex])
                          .Append(": gelir/tutma ").Append(EconomicVerdictText(v, s.Matrix.BasisFor(v.PolicyIndex)))
                          .Append(", tatmin ").Append(VerdictText(v.Satisfaction)).Append('\n');
                    }
                }

                sb.Append('\n');
            }

            ProtectionSection(sb, s, heatBases);

            sb.Append("### 1.3 Politikaların None'a göre durumu\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Gelir/tutma ve tatmin ayrı ayrı yazılır; bileşik skor yoktur. Gelir/tutma hükmü D7 ile ARPDAU proxy'den birinin bilgi ")
              .Append("taşımadığı karşılaştırmada parantez içinde dayanağını yazar.\n\n");
            Table t = new Table("hücre (profil / senaryo)", "politika", "gelir/tutma", "tatmin", "Çatışma");
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                for (int p = 0; p < cell.Verdicts.Length; p++)
                {
                    PolicyVerdict v = cell.Verdicts[p];
                    if (v.IsBaseline) continue;
                    t.Add(CellName(cell), PolicyLabel(s.Matrix.PolicyNames[p]), EconomicVerdictText(v, s.Matrix.BasisFor(p)),
                        VerdictText(v.Satisfaction), v.IsConflict ? "Çatışma" : "-");
                }
            }

            t.Write(sb);
            AdaptiveNote(sb, s);
            InformationTable(sb, s);
            SurvivalSection(sb, s);
            CriterionSection(sb, s);
        }

        /// <summary>
        /// Hipotez §5: politika D7 ya da ARPDAU proxy bakımından None'un sıfırı dışlayan biçimde gerisinde ölçülen bölgeler adıyla
        /// yazılır ve "bu varsayım aralığında koruma sağlanmıyor" denir. Yalnız bilgi taşıyan eksen ve yön sayılan fark kullanılır.
        /// Değer yargısı ya da yorum yazılmaz.
        /// </summary>
        private static void ProtectionSection(StringBuilder sb, CohortStudy s, VerdictBasis[] heatBases)
        {
            sb.Append("### 1.2 Koruma sağlanmayan bölgeler (hipotez §5)\n\n");
            sb.Append("Hipotez §5 kuralı: bir politika D7 ya da ARPDAU proxy bakımından None'un gerisinde (fark < 0, %95 aralığı sıfırı dışlıyor) ")
              .Append("ölçüldüğü bölgede \"bu varsayım aralığında koruma sağlanmıyor\" diye yazılır. Belirsiz fark ve bilgi taşımayan eksen sayılmaz. ")
              .Append("Komşu hücrelerinde aynı eksende aynı yönde ölçülmeyen ısı haritası hücresi \"kırılgan\" diye not edilir (§5). Ardışık tarama ")
              .Append("değerleri \"a - b\" aralığı olarak yazılır. Çatışma hücreleri §1.1'dedir.\n\n");
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            CohortMetric[] axes = { CohortMetric.Arpdau, CohortMetric.D7 };
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                List<string> lines = new List<string>();
                for (int m = 0; m < axes.Length; m++) RegionLines(lines, s, heatBases, p, baseline, axes[m], -1, CohortMetrics.Name(axes[m]));

                int conflicts = 0;
                HeatMap h = s.HeatMap;
                for (int b = 0; b < h.BNearValues.Length; b++)
                {
                    for (int g = 0; g < h.GValues.Length; g++)
                    {
                        if (ZoneVerdict(s, heatBases, p, b, g).IsConflict) conflicts++;
                    }
                }

                for (int c = 0; c < s.Matrix.Cells.Length; c++)
                {
                    if (s.Matrix.Cells[c].Verdicts[p].IsConflict) conflicts++;
                }

                if (lines.Count == 0 && conflicts == 0)
                {
                    sb.Append("- **").Append(PolicyLabel(s.PolicyNames[p])).Append("**: D7 ve ARPDAU proxy bakımından None'un gerisinde ölçülen bölge ve Çatışma hücresi yok.\n");
                    continue;
                }

                sb.Append("- **").Append(PolicyLabel(s.PolicyNames[p])).Append("**: None'un gerisinde ölçülen bölgeler");
                if (conflicts > 0) sb.Append(" ve ").Append(I(conflicts)).Append(" Çatışma hücresi (§1.1)");
                sb.Append("; bu varsayım aralığında koruma sağlanmıyor (hipotez §5).\n");
                for (int i = 0; i < lines.Count; i++) sb.Append("  - ").Append(lines[i]).Append('\n');
            }

            sb.Append('\n');
            sb.Append("#### Önde ölçülen bölgeler (hipotez §5: önde kalma da aynı kesinlikle raporlanır)\n\n");
            sb.Append("Aynı yöntem: yalnız %95 aralığı sıfırı dışlayan farklar. ARPDAU proxy ve D7 için fark > 0; hayal kırıklığı sıklığı için fark < 0 ")
              .Append("(düşük hayal kırıklığı tatmin bakımından önde sayılır, §4 kural 4).\n\n");
            string frustration = CohortMetrics.Name(CohortMetric.FrustrationPer100) + ", düşük = önde";
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                List<string> lines = new List<string>();
                RegionLines(lines, s, heatBases, p, baseline, CohortMetric.Arpdau, 1, CohortMetrics.Name(CohortMetric.Arpdau));
                RegionLines(lines, s, heatBases, p, baseline, CohortMetric.D7, 1, CohortMetrics.Name(CohortMetric.D7));
                RegionLines(lines, s, heatBases, p, baseline, CohortMetric.FrustrationPer100, -1, frustration);
                if (lines.Count == 0)
                {
                    sb.Append("- **").Append(PolicyLabel(s.PolicyNames[p])).Append("**: ARPDAU proxy, D7 ve hayal kırıklığı sıklığı bakımından None'un önünde ölçülen bölge yok.\n");
                    continue;
                }

                sb.Append("- **").Append(PolicyLabel(s.PolicyNames[p])).Append("**: None'un önünde ölçülen bölgeler:\n");
                for (int i = 0; i < lines.Count; i++) sb.Append("  - ").Append(lines[i]).Append('\n');
            }

            sb.Append('\n');
        }

        private static bool Informs(VerdictBasis basis, CohortMetric metric)
        {
            if (metric == CohortMetric.D7) return basis.D7;
            if (metric == CohortMetric.Arpdau) return basis.Arpdau;
            return basis.Frustration;
        }

        /// <summary>Ardışık işaretli değerleri "a - b" aralıklarına sıkıştırır.</summary>
        private static string Ranges(double[] values, bool[] mask)
        {
            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < values.Length)
            {
                if (!mask[i])
                {
                    i++;
                    continue;
                }

                int j = i;
                while (j + 1 < values.Length && mask[j + 1]) j++;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(Num(values[i]));
                if (j > i) sb.Append(" - ").Append(Num(values[j]));
                i = j + 1;
            }

            return sb.ToString();
        }

        /// <summary>
        /// Bir politika ve ölçüt için farkın anlamlı işareti <paramref name="wantSign"/> olan bölgeler: matris hücreleri, ısı haritası
        /// (b_near satırı başına g aralıkları; kırılgan tek hücreler) ve tek eksen noktaları. Yalnız bilgi taşıyan kapsam; yalnız
        /// %95 aralığı sıfırı dışlayan fark (SignificantSign).
        /// </summary>
        private static void RegionLines(List<string> lines, CohortStudy s, VerdictBasis[] heatBases, int p, int baseline, CohortMetric metric,
            int wantSign, string label)
        {
            if (Informs(s.Matrix.BasisFor(p), metric))
            {
                StringBuilder cells = new StringBuilder();
                for (int c = 0; c < s.Matrix.Cells.Length; c++)
                {
                    Interval d = s.Matrix.Cells[c].Runs.Diff(p, baseline, metric);
                    if (d.SignificantSign != wantSign) continue;
                    if (cells.Length > 0) cells.Append("; ");
                    cells.Append(CellName(s.Matrix.Cells[c])).Append(" (").Append(ShowDiff(d)).Append(')');
                }

                if (cells.Length > 0) lines.Add("matris, " + label + ": " + cells);
            }

            if (Informs(heatBases[p], metric))
            {
                HeatMap h = s.HeatMap;
                bool[,] hit = new bool[h.BNearValues.Length, h.GValues.Length];
                for (int b = 0; b < h.BNearValues.Length; b++)
                {
                    for (int g = 0; g < h.GValues.Length; g++) hit[b, g] = h.Cells[b, g].Diff(p, baseline, metric).SignificantSign == wantSign;
                }

                StringBuilder rows = new StringBuilder();
                StringBuilder fragile = new StringBuilder();
                for (int b = 0; b < h.BNearValues.Length; b++)
                {
                    bool[] row = new bool[h.GValues.Length];
                    int n = 0;
                    for (int g = 0; g < h.GValues.Length; g++)
                    {
                        row[g] = hit[b, g];
                        if (!row[g]) continue;
                        n++;
                        bool alone = true;
                        for (int k = 0; k < Neighbours.Length; k++)
                        {
                            int nb = b + Neighbours[k][0], ng = g + Neighbours[k][1];
                            if (nb >= 0 && ng >= 0 && nb < h.BNearValues.Length && ng < h.GValues.Length && hit[nb, ng]) alone = false;
                        }

                        if (alone)
                        {
                            if (fragile.Length > 0) fragile.Append("; ");
                            fragile.Append("b_near ").Append(Num(h.BNearValues[b])).Append(", g ").Append(Num(h.GValues[g]));
                        }
                    }

                    if (n == 0) continue;
                    if (rows.Length > 0) rows.Append("; ");
                    rows.Append("b_near ").Append(Num(h.BNearValues[b])).Append(": g ").Append(n == h.GValues.Length ? "tüm değerler" : Ranges(h.GValues, row));
                }

                if (rows.Length > 0)
                {
                    string line = "ısı haritası, " + label + ": " + rows;
                    if (fragile.Length > 0) line += " (kırılgan, komşusunda aynı eksende aynı yönde ölçülmeyen tek hücre: " + fragile + ")";
                    lines.Add(line);
                }
            }

            for (int a = 0; a < s.Axes.Length; a++)
            {
                AxisSweep axis = s.Axes[a];
                if (!InformationRule.IsInformative(axis.Points, metric, new[] { p, baseline })) continue;
                bool[] mask = new bool[axis.Values.Length];
                bool any = false;
                for (int i = 0; i < axis.Values.Length; i++)
                {
                    mask[i] = axis.Points[i].Diff(p, baseline, metric).SignificantSign == wantSign;
                    any |= mask[i];
                }

                if (any) lines.Add("tek eksen taraması " + CohortParams.Symbol(axis.Axis) + ", " + label + ": " + Ranges(axis.Values, mask));
            }
        }

        private static void InformationTable(StringBuilder sb, CohortStudy s)
        {
            sb.Append("### 1.4 Ölçütlerin bilgi durumu\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Bir ölçüt kapsamındaki tüm koşularda (tüm hücreler, politikalar ve tekrarlar) aynı değeri alıyorsa bilgi taşımaz; ")
              .Append("bir karşılaştırmanın iki politikası tüm hücrelerde aynı sabit değerdeyse o karşılaştırmada bilgi taşımaz. ")
              .Append("Bilgi taşımayan eksen Çatışma ve önde/geride hükümlerine katılmaz. `-` = o kapsamda ölçülmedi.\n\n");
            List<RunSet> matrix = MatrixScope(s);
            List<RunSet> heat = HeatScope(s);
            List<CohortMetric> metrics = new List<CohortMetric>(MatrixMetrics);
            for (int i = 0; i < HeatMetrics.Length; i++)
            {
                if (!metrics.Contains(HeatMetrics[i])) metrics.Add(HeatMetrics[i]);
            }

            Table t = new Table("ölçüt", "matris", "ısı haritası");
            for (int i = 0; i < metrics.Count; i++)
            {
                string m = Array.IndexOf(MatrixMetrics, metrics[i]) >= 0 ? InformationText(s, matrix, metrics[i]) : "-";
                string h = Array.IndexOf(HeatMetrics, metrics[i]) >= 0 ? InformationText(s, heat, metrics[i]) : "-";
                t.Add(CohortMetrics.Name(metrics[i]), m, h);
            }

            t.Write(sb);
        }

        private const string Spark = "▁▂▃▄▅▆▇█";

        private static char SparkChar(double value)
        {
            if (double.IsNaN(value) || value <= 0.0) return '·';
            int level = (int)(value * (Spark.Length - 1) + 0.5);
            if (level > Spark.Length - 1) level = Spark.Length - 1;
            return Spark[level];
        }

        private static double[] RetentionSamples(RunSet runs, int policy, int day)
        {
            double[] values = new double[runs.Repeats];
            for (int r = 0; r < runs.Repeats; r++) values[r] = runs.Results[policy][r].Retention(day);
            return values;
        }

        private static double Mean(double[] values)
        {
            double sum = 0;
            for (int i = 0; i < values.Length; i++) sum += values[i];
            return sum / values.Length;
        }

        private static void SurvivalSection(StringBuilder sb, CohortStudy s)
        {
            int days = s.Matrix.Cells[0].Runs.Results[0][0].Days;
            sb.Append("### 1.5 Günlük hayatta kalma eğrisi (matris hücreleri)\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Eğri = n. günün başında hâlâ oynayan oran, gün 1..").Append(I(days))
              .Append(", tekrar ortalaması; mutlak ölçek: `·` = 0, ▁ sıfırdan büyük en düşük basamak, █ = 1. Bileşik skor değildir; ")
              .Append("tam eğri cohort-survival.csv dosyasındadır.\n\n");
            Table t = new Table("hücre (profil / senaryo)", "politika", "eğri (gün 1.." + I(days) + ")", "gün 1", "gün 2", "gün 3", "gün 7",
                "herkesin ayrıldığı ilk gün");
            int[] shown = { 1, 2, 3, 7 };
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
                {
                    StringBuilder curve = new StringBuilder();
                    string firstEmpty = "yok";
                    for (int d = 1; d <= days; d++)
                    {
                        double mean = Mean(RetentionSamples(cell.Runs, p, d));
                        curve.Append(SparkChar(mean));
                        if (mean <= 0.0 && firstEmpty == "yok") firstEmpty = I(d);
                    }

                    string[] row = new string[8];
                    row[0] = CellName(cell);
                    row[1] = PolicyLabel(s.Matrix.PolicyNames[p]);
                    row[2] = curve.ToString();
                    for (int k = 0; k < shown.Length; k++)
                        row[3 + k] = shown[k] <= days ? Show(Stats.Of(RetentionSamples(cell.Runs, p, shown[k]))) : "n/a";
                    row[7] = firstEmpty;
                    t.Add(row);
                }
            }

            t.Write(sb);
        }

        /// <summary>
        /// Adaptive ile None'un tüm koşularda (matris, ısı haritası, tek eksen; tüm tekrarlar) aynı sayaçları verip vermediği.
        /// Veriden saptanır; politikanın kaynağı hakkında varsayım yapılmaz.
        /// </summary>
        private static bool AdaptiveSameAsNone(CohortStudy s, int adaptive, int baseline)
        {
            List<RunSet> scope = MatrixScope(s);
            scope.AddRange(HeatScope(s));
            for (int a = 0; a < s.Axes.Length; a++) scope.AddRange(s.Axes[a].Points);
            for (int i = 0; i < scope.Count; i++)
            {
                for (int r = 0; r < scope[i].Repeats; r++)
                {
                    if (!Equivalent(scope[i].Results[adaptive][r], scope[i].Results[baseline][r])) return false;
                }
            }

            return true;
        }

        private static void AdaptiveNote(StringBuilder sb, CohortStudy s)
        {
            int adaptive = IndexOf(s.Matrix.PolicyNames, "Adaptive");
            int baseline = SensitivitySweep.BaselineIndex(s.Matrix.PolicyNames);
            if (adaptive < 0) return;
            if (AdaptiveSameAsNone(s, adaptive, baseline))
                sb.Append("Not: Adaptive politikası bu koşuda None ile aynı sayaçları verdi (tüm matris, ısı haritası ve tek eksen koşularında; veriden saptandı); ")
                  .Append("Adaptive satırları None'dan farksızdır ve bir sonuç sayılmaz.\n\n");
            sb.Append("Adaptive için önceden yazılmış başarısızlık ölçütünün (docs/owner-failure-criterion.md) kod tarafından yapılan kontrolü §1.6'dadır.\n\n");
        }

        private static string StatusText(CriterionStatus status)
        {
            switch (status)
            {
                case CriterionStatus.Triggered: return "tetiklendi";
                case CriterionStatus.NotTriggered: return "tetiklenmedi";
                default: return "değerlendirilemedi";
            }
        }

        private static string SuccessText(CriterionStatus status)
        {
            switch (status)
            {
                case CriterionStatus.Triggered: return "sağlandı";
                case CriterionStatus.NotTriggered: return "sağlanmadı";
                default: return "değerlendirilemedi";
            }
        }

        /// <summary>
        /// §1.6: docs/owner-failure-criterion.md ölçütlerinin <see cref="OwnerCriterion"/> ile hesaplanmış durumu ve dayanak hücreleri.
        /// Sonuç cümlesi sabit değildir; durum, dayanak ve genel sonuç veriden üretilir. Dosya bu koşuda yoksa değerlendirme yapılmaz.
        /// </summary>
        private static void CriterionSection(StringBuilder sb, CohortStudy s)
        {
            OwnerCriterionResult result = OwnerCriterion.Evaluate(s);
            if (result == null) return;
            sb.Append("### 1.6 Adaptive: ölçüt kontrolü (docs/owner-failure-criterion.md)\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            if (!s.OwnerCriterionPresent)
            {
                sb.Append("Adaptive ölçüt kontrolü docs/owner-failure-criterion.md dosyasını bekler; bu dosya bu koşuda yoktu, ölçütler değerlendirilmedi (doğrulanamadı).\n\n");
                return;
            }

            sb.Append("Ölçütler docs/owner-failure-criterion.md dosyasındadır (koşudan önce commit edildi). Bu bölüm kod tarafından üretilir (OwnerCriterion): ")
              .Append("aşağıdaki durumlar ve dayanak hücreler bu raporun matris, ısı haritası ve tek eksen değerlerinden (cohort-matrix.csv, cohort-heatmap.csv, ")
              .Append("cohort-sweep.csv satırlarının yazıldığı aynı koşular) hesaplanır; elle yazılmış sonuç cümlesi yoktur. Yön yalnız %95 aralığı sıfırı ")
              .Append("dışlıyorsa sayılır; bilgi taşımayan eksen yön sayılmaz. Orta senaryo = matrisin \"").Append(CohortParams.MidProfile.Name).Append(" / ")
              .Append(CohortParams.MidScenario.Name).Append("\" hücresi.\n\n");
            Table t = new Table("ölçüt", "tanım", "durum", "dayanak hücre sayısı");
            t.Add("(a)", "ARPDAU proxy ya da D7, None'a göre anlamlı negatif (matris, ısı haritası, tek eksen); tetiklenirse KISMİ BAŞARISIZ",
                StatusText(result.A.Status), I(result.A.Evidence.Count));
            t.Add("(b)", "orta senaryoda ARPDAU proxy, D7 ve D1'in hiçbiri None'a göre anlamlı pozitif değil; tetiklenirse BAŞARISIZ",
                StatusText(result.B.Status), I(result.B.Evidence.Count));
            t.Add("(c)", "ısı haritası ya da matriste en az bir Çatışma hücresi; tetiklenirse KISMİ BAŞARISIZ",
                StatusText(result.C.Status), I(result.C.Evidence.Count));
            t.Add("(d)", "orta senaryoda hem ARPDAU proxy hem D7, RewardedAd'e göre anlamlı negatif; tetiklenirse BAŞARISIZ",
                StatusText(result.D.Status), I(result.D.Evidence.Count));
            t.Add("başarı koşulu", "orta senaryoda hayal kırıklığı sıklığı None'a göre anlamlı negatif (tatmin önde)",
                SuccessText(result.Success.Status), I(result.Success.Evidence.Count));
            t.Write(sb);

            CriterionCheck[] checks = { result.A, result.B, result.C, result.D, result.Success };
            for (int i = 0; i < checks.Length; i++)
            {
                CriterionCheck c = checks[i];
                bool success = ReferenceEquals(c, result.Success);
                sb.Append("- **").Append(success ? "başarı koşulu" : "(" + c.Id + ")").Append("** ")
                  .Append(success ? SuccessText(c.Status) : StatusText(c.Status)).Append(": ");
                if (c.Evidence.Count == 0)
                {
                    sb.Append(c.Status == CriterionStatus.NotEvaluable ? "gereken politika ya da matris hücresi bu koşuda yok.\n" : "dayanak hücre yok.\n");
                    continue;
                }

                sb.Append("dayanak:\n");
                for (int k = 0; k < c.Evidence.Count; k++) sb.Append("  - ").Append(c.Evidence[k]).Append('\n');
            }

            sb.Append('\n');
            sb.Append("Genel sonuç (öncelik: (b) ya da (d) → BAŞARISIZ; (a) ya da (c) → KISMİ BAŞARISIZ; başarı koşulu → BAŞARILI; aksi → SONUÇSUZ): **")
              .Append(result.Overall).Append("**.\n\n");
            sb.Append("Bu, simülasyonda önceden yazılmış ölçütlerin mekanik uygulamasıdır; gelir, tutma ya da oyuncu memnuniyeti hakkında bir iddia değildir. ")
              .Append("Politika bu sonuçtan sonra ayarlanmaz; ayarlama yeni bir deney sayılır.\n\n");
        }

        /// <summary>Okunur sayı (rapor biçimi; <see cref="OwnerCriterion"/> dayanak metinleri için).</summary>
        internal static string Number(double value)
        {
            return Num(value);
        }

        /// <summary>İşaretli fark ± yarı genişlik; aralık sıfırı kapsıyorsa sonunda `~`.</summary>
        internal static string SignedDiff(Interval d)
        {
            return ShowDiff(d);
        }

        private static void Assumptions(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 2. Varsayımlar ve yük\n\n");
            sb.Append("### 2.1 Parametreler (CohortParams; hepsi VARSAYIM)\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            Table t = new Table("sembol", "anlam", "tarama aralığı", "taban değer (aralık ortası)", "bu koşuda kullanılan");
            for (int i = 0; i < CohortParams.Ranges.Length; i++)
            {
                ParamRange r = CohortParams.Ranges[i];
                t.Add(r.Symbol, r.Meaning, Num(r.Low) + " - " + Num(r.High), Num(r.Mid), Num(s.BaseParams.Get(r.Param)));
            }

            t.Write(sb);
            sb.Append("Gelir göreli birimdir: ücretli devam = ").Append(Num(CohortParams.PaidContinueValue))
              .Append(" birim, reklam izlenmesi = r_ad birim. Gerçek fiyat ya da gelir iddia edilmez. Ücretsiz telafi her zaman kabul edilir (VARSAYIM).\n\n");

            sb.Append("### 2.2 Eşikler, yük ve kayıtlar\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            Table l = new Table("öğe", "değer", "kaynak");
            l.Add("oyuncu / koşu", I(s.Scale.Players), "CohortScale");
            l.Add("gün", I(s.Scale.Days), "CohortScale");
            l.Add("tekrar (tohum BaseSeed + r)", I(s.Scale.Repeats), "CohortScale");
            l.Add("ızgara noktası", I(s.Scale.GridPoints), "CohortScale");
            l.Add("BaseSeed", s.Scale.BaseSeed.ToString(Inv), "CohortScale");
            l.Add("kayıt önizleme ayarı", I(s.Scale.Preview), "CohortScale");
            l.Add("beceri profili", s.Profile.Name + " (" + ProfileText(s.Profile) + ")", "CohortParams");
            l.Add("hayal kırıklığı olayı: ardışık kayıp", I(CohortParams.FrustrationStreak), "CohortParams");
            l.Add("kutlama: kaskad derinliği >=", I(CohortParams.CelebrationCascadeDepth), "CohortParams");
            l.Add("akış seviyesi: kalan hamle", I(CohortParams.FlowMinMovesLeft) + " - " + I(CohortParams.FlowMaxMovesLeft), "CohortParams");
            l.Add("ritim eşiği (Greedy kazanma oranı <)", Num(CohortParams.RhythmWinRate), "CohortParams");
            l.Add("kayıt kaynağı", s.RecordSource, "çağıranın beyanı");
            l.Add("kayıt sayısı (CSV satırı)", I(s.RecordCount), "girdi CSV'si");
            l.Add("seviye sayısı", I(s.LevelCount), "girdi CSV'si");
            l.Add("toplam koşu / deneme çekimi", I64(s.TotalRuns) + " / " + I64(s.TotalAttempts), "bu çalışma");
            l.Write(sb);

            sb.Append("### 2.3 Senaryolar\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            Table sc = new Table("senaryo", "b_near", "g");
            ScenarioDef[] scenarios = CohortParams.Scenarios;
            for (int i = 0; i < scenarios.Length; i++) sc.Add(scenarios[i].Name, Num(scenarios[i].BNear), Num(scenarios[i].G));
            sc.Write(sb);
            sb.Append("Diğer parametreler aralık ortasındadır.\n\n");

            sb.Append("Politikalar: ");
            for (int i = 0; i < s.PolicyNames.Length; i++)
            {
                if (i > 0) sb.Append("; ");
                string name = s.PolicyNames[i];
                if (string.Equals(name, "None", StringComparison.Ordinal)) sb.Append("None (karşılaştırma tabanı)");
                else if (string.Equals(name, "Adaptive", StringComparison.Ordinal))
                    sb.Append(AdaptiveSameAsNone(s, i, SensitivitySweep.BaselineIndex(s.PolicyNames))
                        ? "Adaptive (bu koşuda None ile aynı sayaçları verdi)" : "Adaptive (asıl öneri; ölçüt kontrolü §1.6)");
                else if (string.Equals(name, "FixedExtraMoves", StringComparison.Ordinal)) sb.Append("FixedExtraMoves (").Append(NaiveBaselineNote).Append(')');
                else sb.Append(name);
            }

            sb.Append(".\n\n");
            sb.Append(CohortParams.PerLossNote).Append("\n\n");
            RetentionByAxisPoint(sb, s);
        }

        private static void RetentionByAxisPoint(StringBuilder sb, CohortStudy s)
        {
            sb.Append("### 2.4 Tutma ölçütleri tek eksen noktalarında: bilgi taşıyor mu?\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Hücre = politikaların tekrar ortalamalarının en düşüğü - en yükseği. \"D7 bilgi\" = o noktada D7 tüm politika ve ")
              .Append("tekrarlarda aynı değilse \"var\". Diğer parametreler aralık ortasında.\n\n");
            CohortMetric[] retention = { CohortMetric.D1, CohortMetric.D3, CohortMetric.D7 };
            Table t = new Table("eksen", "değer", "D1", "D3", "D7", "D7 bilgi");
            bool deltaSwept = false;
            for (int a = 0; a < s.Axes.Length; a++)
            {
                AxisSweep axis = s.Axes[a];
                if (axis.Axis == CohortParam.Delta) deltaSwept = true;
                for (int i = 0; i < axis.Values.Length; i++)
                {
                    RunSet runs = axis.Points[i];
                    string[] row = new string[6];
                    row[0] = CohortParams.Symbol(axis.Axis);
                    row[1] = Num(axis.Values[i]);
                    for (int m = 0; m < retention.Length; m++) row[2 + m] = MeanRange(runs, retention[m]);
                    double constant;
                    row[5] = InformationRule.IsConstant(new[] { runs }, CohortMetric.D7, out constant) ? "yok (sabit " + Fixed(constant, 3) + ")" : "var";
                    t.Add(row);
                }
            }

            t.Write(sb);
            if (!deltaSwept)
                sb.Append("δ bu koşuda taranmadı (MVP tek eksen listesi: b_near, g, q0); δ'nın düşük ucunda tutmanın bilgi taşıyıp taşımadığı bu koşuda doğrulanamadı.\n\n");
        }

        private static string MeanRange(RunSet runs, CohortMetric metric)
        {
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            for (int p = 0; p < runs.PolicyCount; p++)
            {
                double mean = runs.Absolute(p, metric).Mean;
                if (double.IsNaN(mean)) continue;
                if (mean < low) low = mean;
                if (mean > high) high = mean;
            }

            if (double.IsInfinity(low)) return "n/a";
            return Fixed(low, 3) + " - " + Fixed(high, 3);
        }

        private static void MatrixSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 3. Karşılaştırma matrisi (politika x beceri profili x senaryo)\n\n");
            sb.Append("Değerler tekrarların ortalaması ve %95 yarı genişliğidir (±). Fark sütunları politika - None (eşli tohumlar). Gelir/tutma ")
              .Append("(D1, D3, D7, ARPDAU proxy) ve tatmin proxy'leri ayrı ayrı yazılır; bileşik skor yoktur. Matrisin tüm hücrelerinde sabit ")
              .Append("kalan ölçütün hücreleri; fark sütunlarında ise iki politikası tüm hücrelerde aynı sabit değerde kalan karşılaştırma ")
              .Append("\"bilgi yok\" yazar (değer §1.4'te).\n\n");
            List<RunSet> scope = MatrixScope(s);
            bool[] informative = new bool[MatrixMetrics.Length];
            for (int m = 0; m < MatrixMetrics.Length; m++) informative[m] = InformationRule.IsInformative(scope, MatrixMetrics[m]);
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                sb.Append("### 3.").Append(I(c + 1)).Append(' ').Append(CellName(cell)).Append(" (b_near = ").Append(Num(cell.Parameters.BNear))
                  .Append(", g = ").Append(Num(cell.Parameters.G)).Append(")\n\n");
                sb.Append('*').Append(TableNote).Append("*\n\n");
                string[] header = new string[1 + MatrixMetrics.Length + 5];
                header[0] = "politika";
                for (int m = 0; m < MatrixMetrics.Length; m++) header[1 + m] = CohortMetrics.Name(MatrixMetrics[m]);
                int k = 1 + MatrixMetrics.Length;
                header[k] = "fark D7";
                header[k + 1] = "fark ARPDAU";
                header[k + 2] = "gelir/tutma";
                header[k + 3] = "tatmin";
                header[k + 4] = "Çatışma";
                Table t = new Table(header);
                for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
                {
                    string[] row = new string[header.Length];
                    row[0] = s.Matrix.PolicyNames[p];
                    for (int m = 0; m < MatrixMetrics.Length; m++)
                        row[1 + m] = informative[m] ? Show(cell.Runs.Absolute(p, MatrixMetrics[m])) : "bilgi yok";
                    PolicyVerdict v = cell.Verdicts[p];
                    if (v.IsBaseline)
                    {
                        row[k] = "(taban)";
                        row[k + 1] = "(taban)";
                        row[k + 2] = "-";
                        row[k + 3] = "-";
                        row[k + 4] = "-";
                    }
                    else
                    {
                        VerdictBasis basis = s.Matrix.BasisFor(p);
                        row[k] = basis.D7 ? ShowDiff(v.D7Diff) : "bilgi yok";
                        row[k + 1] = basis.Arpdau ? ShowDiff(v.ArpdauDiff) : "bilgi yok";
                        row[k + 2] = EconomicVerdictText(v, basis);
                        row[k + 3] = VerdictText(v.Satisfaction);
                        row[k + 4] = v.IsConflict ? "Çatışma" : "-";
                    }

                    t.Add(row);
                }

                t.Write(sb);
            }
        }

        private static void SatisfactionSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 4. Tatmin proxy'leri (§11.1)\n\n");
            sb.Append("Bunlar tatmin proxy'sidir; duygu ölçümü değildir. Kutlama sıklığının yüksek olması tek başına iyi sayılmaz ve sıralamada kullanılmaz.\n\n");
            sb.Append("### 4.1 Seviye ritmi (kayıtlardan; politikadan bağımsız)\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Ardışık iki seviyenin Greedy telafisiz kazanma oranı ikisi de ").Append(Num(CohortParams.RhythmWinRate))
              .Append(" altındaysa çift 1 ceza puanı. Doğrulanabilen çift: ").Append(I(s.Rhythm.PairCount)).Append("; ceza puanı: ").Append(I(s.Rhythm.Penalty));
            if (s.Rhythm.PenaltyPairs.Count > 0)
            {
                sb.Append(" (");
                for (int i = 0; i < s.Rhythm.PenaltyPairs.Count; i++)
                {
                    if (i > 0) sb.Append("; ");
                    sb.Append(s.Rhythm.PenaltyPairs[i]);
                }

                sb.Append(')');
            }

            sb.Append('.');
            if (s.Rhythm.UnverifiedLevels.Count > 0)
            {
                sb.Append(" Greedy kaydı olmadığı için doğrulanamayan seviye: ");
                for (int i = 0; i < s.Rhythm.UnverifiedLevels.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(s.Rhythm.UnverifiedLevels[i]);
                }

                sb.Append('.');
            }

            sb.Append("\n\n");
            sb.Append("Hayal kırıklığı sıklığı, kurtarma anı oranı, kutlama anı ve akış oranı §3'teki matris tablolarındadır.\n\n");
        }

        private static void HeatMapSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 5. Isı haritası: b_near x g\n\n");
            sb.Append("Soru: ücretsiz telafi ödeme anını yer mi? Hücre = politika - None farkının tekrar ortalaması; sonundaki `~` ")
              .Append("%95 aralığının sıfırı kapsadığı (belirsiz) hücredir. Satır b_near, sütun g. Diğer parametreler aralık ortasında.\n\n");
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            HeatMap h = s.HeatMap;
            List<RunSet> scope = HeatScope(s);
            VerdictBasis[] bases = HeatBases(s);
            sb.Append("Bölge haritalarında hüküm yalnız bilgi taşıyan eksenlere dayanır (karşılaştırma başına dayanak rapor başındaki kutuda).\n\n");
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                for (int m = 0; m < HeatMetrics.Length; m++)
                {
                    sb.Append("### 5.").Append(I(p)).Append('.').Append(I(m + 1)).Append(' ').Append(s.PolicyNames[p]).Append(" - None: ")
                      .Append(CohortMetrics.Name(HeatMetrics[m])).Append('\n').Append('\n');
                    sb.Append('*').Append(TableNote).Append("*\n\n");
                    double constant;
                    if (InformationRule.IsConstant(scope, HeatMetrics[m], new[] { p, baseline }, out constant))
                    {
                        sb.Append(NoInfoText(constant, "hücrelerde")).Append("; fark her hücrede sıfırdır, tablo verilmedi.\n\n");
                        continue;
                    }

                    string[] header = new string[1 + h.GValues.Length];
                    header[0] = "b_near \\ g";
                    for (int g = 0; g < h.GValues.Length; g++) header[1 + g] = Num(h.GValues[g]);
                    Table t = new Table(header);
                    for (int b = 0; b < h.BNearValues.Length; b++)
                    {
                        string[] row = new string[header.Length];
                        row[0] = Num(h.BNearValues[b]);
                        for (int g = 0; g < h.GValues.Length; g++)
                        {
                            Interval d = h.Cells[b, g].Diff(p, baseline, HeatMetrics[m]);
                            row[1 + g] = ShowSigned(d, 3) + (d.ContainsZero ? "~" : string.Empty);
                        }

                        t.Add(row);
                    }

                    t.Write(sb);
                }

                sb.Append("### 5.").Append(I(p)).Append(".").Append(I(HeatMetrics.Length + 1)).Append(' ').Append(s.PolicyNames[p]).Append(" - None: bölge haritası\n\n");
                sb.Append('*').Append(TableNote).Append("*\n\n");
                sb.Append("Hücre = gelir-tutma / tatmin: Ö = önde, G = geride, K = karışık, B = belirsiz, - = hüküm yok (eksen bilgi taşımıyor); `!` Çatışma.\n\n");
                string[] zoneHeader = new string[1 + h.GValues.Length];
                zoneHeader[0] = "b_near \\ g";
                for (int g = 0; g < h.GValues.Length; g++) zoneHeader[1 + g] = Num(h.GValues[g]);
                Table z = new Table(zoneHeader);
                for (int b = 0; b < h.BNearValues.Length; b++)
                {
                    string[] row = new string[zoneHeader.Length];
                    row[0] = Num(h.BNearValues[b]);
                    for (int g = 0; g < h.GValues.Length; g++)
                    {
                        PolicyVerdict v = ConflictMarker.Evaluate(h.Cells[b, g], p, baseline, bases[p]);
                        row[1 + g] = VerdictLetter(v.Economic) + "/" + VerdictLetter(v.Satisfaction) + (v.IsConflict ? "!" : string.Empty);
                    }

                    z.Add(row);
                }

                z.Write(sb);
            }
        }

        private static void BreakpointSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 6. Kırılma noktaları (tek eksen taraması)\n\n");
            sb.Append("Kırılma noktası = fark (ilk politika - ikinci politika) ortalamasının işaret değiştirdiği değer (noktalar arası doğrusal ara değer). ")
              .Append("Belirsiz bölge = %95 aralığının sıfırı kapsadığı tarama noktaları. Diğer parametreler aralık ortasında. ")
              .Append("Bir yanın (komşu kırılmaya kadar) tüm noktaları belirsizse o yan \"belirsiz\" yazar; bir yan tamamen belirsizse ya da kırılma ")
              .Append("iki belirsiz nokta arasına düşüyorsa kırılma değeri yaklaşıktır ve `~` ile yazılır (CSV'de de).\n\n");
            Table t = new Table("parametre", "kırılma değeri", "altında önde", "üstünde önde", "belirsiz bölge");
            sb.Append("*").Append(TableNote).Append("*\n\n");
            for (int a = 0; a < s.Axes.Length; a++)
            {
                AxisSweep axis = s.Axes[a];
                foreach (BreakpointRow row in BreakpointRows(s, axis))
                {
                    t.Add(row.Label, row.Breakpoint, row.Below, row.Above, row.Uncertain);
                }
            }

            t.Write(sb);
        }

        private static void WatchlistSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 7. Çatışma izleme listesi\n\n");
            sb.Append("Önceden bilinen gerilimler; sonuç ne çıkarsa çıksın raporlanır. Değerler politika - None farkıdır (tekrar ortalaması ve %95 yarı genişliği).\n\n");
            string[] policyOfInterest = { "FrustrationGated", "FixedExtraMoves" };
            sb.Append("### 7.1 Ücretsiz telafi x ücretli devam dönüşümü\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            if (IndexOf(s.Matrix.PolicyNames, "FixedExtraMoves") < 0)
                sb.Append("FixedExtraMoves (").Append(NaiveBaselineNote).Append(") bu koşunun politika listesinde yok; satırı ölçülmedi.\n\n");
            Table a = new Table("hücre", "politika", "fark: ücretli devam dönüşümü", "fark: ARPDAU proxy", "Çatışma");
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                int baseline = SensitivitySweep.BaselineIndex(s.Matrix.PolicyNames);
                for (int i = 0; i < policyOfInterest.Length; i++)
                {
                    int p = IndexOf(s.Matrix.PolicyNames, policyOfInterest[i]);
                    if (p < 0) continue;
                    a.Add(CellName(cell), PolicyLabel(policyOfInterest[i]), ShowSigned(cell.Runs.Diff(p, baseline, CohortMetric.ContinueConversion)),
                        ShowSigned(cell.Runs.Diff(p, baseline, CohortMetric.Arpdau)), cell.Verdicts[p].IsConflict ? "Çatışma" : "-");
                }
            }

            a.Write(sb);

            sb.Append("### 7.2 Reklam telafisi x hayal kırıklığı sıklığı\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            Table b = new Table("hücre", "politika", "fark: hayal kırıklığı sıklığı (100 denemede)", "reklam telafisi kabulü", "Çatışma");
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                int baseline = SensitivitySweep.BaselineIndex(s.Matrix.PolicyNames);
                int p = IndexOf(s.Matrix.PolicyNames, "RewardedAd");
                if (p < 0) continue;
                b.Add(CellName(cell), "RewardedAd", ShowSigned(cell.Runs.Diff(p, baseline, CohortMetric.FrustrationPer100)),
                    Show(cell.Runs.Absolute(p, CohortMetric.AdAcceptance)), cell.Verdicts[p].IsConflict ? "Çatışma" : "-");
            }

            b.Write(sb);

            sb.Append("### 7.3 2 kayıp sonrası booster teklifi x hayal kırıklığı ve ödeme baskısı algısı\n\n");
            sb.Append('*').Append(TableNote).Append("*\n\n");
            sb.Append("Modellenmedi: booster dönüşümü genişletmedir (§1 MVP çizgisi). Bu gerilim bu koşuda ölçülmedi; sonuç yok, \"sorun yok\" anlamına da gelmez.\n\n");
        }

        private static void LimitsSection(StringBuilder sb, CohortStudy s)
        {
            sb.Append("## 8. Sınırlar\n\n");
            sb.Append("- Bot gerçek oyuncu değildir (öğrenmez, sıkılmaz, bırakmaz); ayrılma, ücretli devam ve reklam kabulü parametrik varsayımdır.\n");
            sb.Append("- Parametre aralıkları kaynaksızdır: tahmin değil, tarama aralığıdır. Sonuçlar yalnız bu aralıklar için geçerlidir.\n");
            sb.Append("- %95 aralıkları ").Append(I(s.Scale.Repeats)).Append(" tekrardan Student t ile hesaplanır ve çoklu karşılaştırma için düzeltilmemiştir; çok sayıda hücre/karşılaştırma yan yana okunduğunda bazı \"anlamlı\" farklar şansla çıkabilir.\n");
            sb.Append("- Telafiden sonra oyuncunun botla aynı oynadığı varsayılır (§5). Ücretsiz telafi her zaman kabul edilir.\n");
            sb.Append("- Kayıtlar girdi CSV'sinden gelir; bu raporun sayıları kayıtlar ve CohortParams dışında kaynağa dayanmaz.\n");
            sb.Append("- Booster dönüşümü, D30, q0 x δ ısı haritası, tam parametre taraması ve çoklu beceri profili bu koşuda yoktur (genişletme).\n");
            sb.Append("- Herhangi bir mevcut oyunla sayısal kıyas yoktur.\n");
        }

        // ------------------------------------------------------------------ Breakpoint rows (shared by Markdown and CSV)

        private sealed class BreakpointRow
        {
            public string Axis, Metric, PolicyA, PolicyB, Label, Breakpoint, Below, Above, Uncertain;
            public bool HasBreakpoint, NoInformation;
            public double Constant;
        }

        private static List<BreakpointRow> BreakpointRows(CohortStudy s, AxisSweep axis)
        {
            List<BreakpointRow> rows = new List<BreakpointRow>();
            CohortMetric[] metrics = { CohortMetric.D7, CohortMetric.Arpdau };
            string symbol = CohortParams.Symbol(axis.Axis);
            for (int a = 1; a < s.PolicyNames.Length; a++)
            {
                for (int b = 0; b < a; b++)
                {
                    for (int m = 0; m < metrics.Length; m++)
                    {
                        string label = symbol + " · " + CohortMetrics.Name(metrics[m]) + " · " + s.PolicyNames[a] + " - " + s.PolicyNames[b];
                        double constant;
                        if (InformationRule.IsConstant(axis.Points, metrics[m], new[] { a, b }, out constant))
                        {
                            // "Bilgi yok" kuralı: iki politika da bu eksenin tüm noktalarında aynı sabit değerde; önde/geride hükmü verilmez.
                            rows.Add(new BreakpointRow
                            {
                                Axis = symbol, Metric = CohortMetrics.Name(metrics[m]), PolicyA = s.PolicyNames[a], PolicyB = s.PolicyNames[b],
                                Label = label, Breakpoint = NoInfoText(constant, "noktalarda"), HasBreakpoint = false, NoInformation = true,
                                Constant = constant, Below = "-", Above = "-", Uncertain = "-"
                            });
                            continue;
                        }

                        BreakpointAnalysis analysis = axis.Breakpoints(a, b, metrics[m]);
                        string uncertain = UncertainText(analysis, axis.Values);
                        if (analysis.Breakpoints.Count == 0)
                        {
                            rows.Add(new BreakpointRow
                            {
                                Axis = symbol, Metric = CohortMetrics.Name(metrics[m]), PolicyA = s.PolicyNames[a], PolicyB = s.PolicyNames[b],
                                Label = label, Breakpoint = "yok (işaret değişmedi)", HasBreakpoint = false,
                                Below = Leader(analysis.AllUncertain, analysis.LeaderAtLow, s.PolicyNames[a], s.PolicyNames[b]),
                                Above = Leader(analysis.AllUncertain, analysis.LeaderAtHigh, s.PolicyNames[a], s.PolicyNames[b]),
                                Uncertain = uncertain
                            });
                        }
                        else
                        {
                            Interval[] diffs = axis.Diffs(a, b, metrics[m]);
                            for (int k = 0; k < analysis.Breakpoints.Count; k++)
                            {
                                Breakpoint bp = analysis.Breakpoints[k];
                                double from = k > 0 ? analysis.Breakpoints[k - 1].X : double.NegativeInfinity;
                                double to = k + 1 < analysis.Breakpoints.Count ? analysis.Breakpoints[k + 1].X : double.PositiveInfinity;
                                // §4 kural 1-2: kırılmanın bir yanındaki (komşu kırılmaya kadar) tüm noktalar belirsizse o yan "belirsiz";
                                // bir yan tamamen belirsizse ya da kırılma iki belirsiz nokta arasına düşüyorsa değer yaklaşıktır (~).
                                bool belowUncertain = AllUncertainBetween(axis.Values, diffs, from, bp.X);
                                bool aboveUncertain = AllUncertainBetween(axis.Values, diffs, bp.X, to);
                                bool approximate = analysis.AllUncertain || belowUncertain || aboveUncertain || StraddlesUncertain(axis.Values, diffs, bp.X);
                                rows.Add(new BreakpointRow
                                {
                                    Axis = symbol, Metric = CohortMetrics.Name(metrics[m]), PolicyA = s.PolicyNames[a], PolicyB = s.PolicyNames[b],
                                    Label = label, Breakpoint = (approximate ? "~" : string.Empty) + Num(bp.X), HasBreakpoint = true,
                                    Below = Leader(analysis.AllUncertain || belowUncertain, bp.SignBelow, s.PolicyNames[a], s.PolicyNames[b]),
                                    Above = Leader(analysis.AllUncertain || aboveUncertain, bp.SignAbove, s.PolicyNames[a], s.PolicyNames[b]),
                                    Uncertain = uncertain
                                });
                            }
                        }
                    }
                }
            }

            return rows;
        }

        /// <summary>(from, to) açık aralığındaki tarama noktalarının hepsi belirsiz mi (en az bir nokta varsa).</summary>
        private static bool AllUncertainBetween(double[] xs, Interval[] diffs, double from, double to)
        {
            int n = 0;
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i] <= from || xs[i] >= to) continue;
                n++;
                if (!diffs[i].ContainsZero) return false;
            }

            return n > 0;
        }

        /// <summary>Kırılma değerinin hemen altındaki ve üstündeki tarama noktalarının ikisi de belirsiz mi (§4 kural 2).</summary>
        private static bool StraddlesUncertain(double[] xs, Interval[] diffs, double x)
        {
            int below = -1, above = -1;
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i] <= x) below = i;
                if (xs[i] >= x && above < 0) above = i;
            }

            return below >= 0 && above >= 0 && diffs[below].ContainsZero && diffs[above].ContainsZero;
        }

        /// <summary>§4 kural 1: tüm tarama aralığı belirsizse yön sayılmaz, lider yerine "belirsiz" yazılır.</summary>
        private static string Leader(bool allUncertain, int sign, string a, string b)
        {
            if (allUncertain) return "belirsiz";
            return sign > 0 ? a : (sign < 0 ? b : "fark yok");
        }

        private static string UncertainText(BreakpointAnalysis analysis, double[] xs)
        {
            if (analysis.AllUncertain) return "tüm tarama aralığı [" + Num(xs[0]) + ", " + Num(xs[xs.Length - 1]) + "]";
            if (analysis.Uncertain.Count == 0) return "yok";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < analysis.Uncertain.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                UncertainRange u = analysis.Uncertain[i];
                sb.Append('[').Append(Num(u.From)).Append(", ").Append(Num(u.To)).Append(']');
            }

            return sb.ToString();
        }

        // ------------------------------------------------------------------ CSV

        /// <summary>Ham tarama satırları: eksen x nokta x politika x tekrar.</summary>
        public static string SweepCsv(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CsvComment).Append('\n');
            sb.Append("axis,value,policy,repeat,players,days,attempts,d1,d3,d7,arpdau,attemptWinRate,continueConversion,adAcceptance,frustrationPer100,rescueMomentRatio,celebrationPerAttempt,flowRatio,revenue\n");
            for (int a = 0; a < s.Axes.Length; a++)
            {
                AxisSweep axis = s.Axes[a];
                for (int i = 0; i < axis.Values.Length; i++)
                {
                    RunSet runs = axis.Points[i];
                    for (int p = 0; p < runs.PolicyCount; p++)
                    {
                        for (int r = 0; r < runs.Repeats; r++)
                        {
                            CohortResult x = runs.Results[p][r];
                            sb.Append(CohortParams.Symbol(axis.Axis)).Append(',').Append(Csv(axis.Values[i])).Append(',').Append(runs.PolicyNames[p]).Append(',')
                              .Append(I(r)).Append(',').Append(I(x.Players)).Append(',').Append(I(x.Days)).Append(',').Append(I64(x.Attempts));
                            CohortMetric[] order =
                            {
                                CohortMetric.D1, CohortMetric.D3, CohortMetric.D7, CohortMetric.Arpdau, CohortMetric.AttemptWinRate, CohortMetric.ContinueConversion,
                                CohortMetric.AdAcceptance, CohortMetric.FrustrationPer100, CohortMetric.RescueMomentRatio,
                                CohortMetric.CelebrationPerAttempt, CohortMetric.FlowRatio
                            };
                            for (int m = 0; m < order.Length; m++) sb.Append(',').Append(Csv(CohortMetrics.Value(order[m], x)));
                            sb.Append(',').Append(Csv(x.Revenue)).Append('\n');
                        }
                    }
                }
            }

            return sb.ToString();
        }

        public static string BreakpointsCsv(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CsvComment).Append('\n');
            sb.Append("parameter,metric,policyA,policyB,breakpoint,belowLeader,aboveLeader,uncertain\n");
            for (int a = 0; a < s.Axes.Length; a++)
            {
                foreach (BreakpointRow row in BreakpointRows(s, s.Axes[a]))
                {
                    sb.Append(row.Axis).Append(',').Append(row.Metric).Append(',').Append(row.PolicyA).Append(',').Append(row.PolicyB).Append(',')
                      .Append(row.HasBreakpoint ? row.Breakpoint : string.Empty).Append(',');
                    if (row.NoInformation)
                        sb.Append("bilgi yok,bilgi yok,sabit ").Append(Csv(row.Constant)).Append('\n');
                    else
                        sb.Append(row.Below).Append(',').Append(row.Above).Append(',').Append(row.Uncertain.Replace(',', ' ')).Append('\n');
                }
            }

            return sb.ToString();
        }

        public static string HeatMapCsv(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CsvComment).Append('\n');
            sb.Append("bNear,g,policy,baseline,metric,diffMean,halfWidth,lower,upper,uncertain,information\n");
            int baseline = SensitivitySweep.BaselineIndex(s.PolicyNames);
            HeatMap h = s.HeatMap;
            List<RunSet> scope = HeatScope(s);
            for (int p = 0; p < s.PolicyNames.Length; p++)
            {
                if (p == baseline) continue;
                for (int m = 0; m < HeatMetrics.Length; m++)
                {
                    string information = InformationRule.IsInformative(scope, HeatMetrics[m], new[] { p, baseline }) ? "var" : "yok";
                    for (int b = 0; b < h.BNearValues.Length; b++)
                    {
                        for (int g = 0; g < h.GValues.Length; g++)
                        {
                            Interval d = h.Cells[b, g].Diff(p, baseline, HeatMetrics[m]);
                            sb.Append(Csv(h.BNearValues[b])).Append(',').Append(Csv(h.GValues[g])).Append(',').Append(s.PolicyNames[p]).Append(',')
                              .Append(s.PolicyNames[baseline]).Append(',').Append(CohortMetrics.Name(HeatMetrics[m])).Append(',')
                              .Append(Csv(d.Mean)).Append(',').Append(Csv(d.HalfWidth)).Append(',').Append(Csv(d.Lower)).Append(',').Append(Csv(d.Upper)).Append(',')
                              .Append(d.ContainsZero ? "1" : "0").Append(',').Append(information).Append('\n');
                        }
                    }
                }
            }

            return sb.ToString();
        }

        public static string MatrixCsv(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CsvComment).Append('\n');
            sb.Append("profile,scenario,policy,metric,mean,halfWidth,diffVsNoneMean,diffVsNoneHalfWidth,economic,satisfaction,conflict,information\n");
            int baseline = SensitivitySweep.BaselineIndex(s.Matrix.PolicyNames);
            List<RunSet> scope = MatrixScope(s);
            // information: taban satırında ölçütün tüm politikalarda, diğer satırlarda (politika, None) çiftinde bilgi taşıyıp taşımadığı.
            string[][] information = new string[s.Matrix.PolicyNames.Length][];
            for (int p = 0; p < information.Length; p++)
            {
                information[p] = new string[MatrixMetrics.Length];
                int[] pair = p == baseline ? null : new[] { p, baseline };
                for (int m = 0; m < MatrixMetrics.Length; m++) information[p][m] = InformationRule.IsInformative(scope, MatrixMetrics[m], pair) ? "var" : "yok";
            }

            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
                {
                    PolicyVerdict v = cell.Verdicts[p];
                    for (int m = 0; m < MatrixMetrics.Length; m++)
                    {
                        Interval abs = cell.Runs.Absolute(p, MatrixMetrics[m]);
                        sb.Append(cell.Profile.Name).Append(',').Append(cell.Scenario.Name).Append(',').Append(s.Matrix.PolicyNames[p]).Append(',')
                          .Append(CohortMetrics.Name(MatrixMetrics[m])).Append(',').Append(Csv(abs.Mean)).Append(',').Append(Csv(abs.HalfWidth)).Append(',');
                        if (p == baseline)
                        {
                            sb.Append(",,,,");
                        }
                        else
                        {
                            Interval d = cell.Runs.Diff(p, baseline, MatrixMetrics[m]);
                            sb.Append(Csv(d.Mean)).Append(',').Append(Csv(d.HalfWidth)).Append(',').Append(VerdictText(v.Economic)).Append(',')
                              .Append(VerdictText(v.Satisfaction)).Append(',').Append(v.IsConflict ? "Çatışma" : string.Empty);
                        }

                        sb.Append(',').Append(information[p][m]).Append('\n');
                    }
                }
            }

            return sb.ToString();
        }

        /// <summary>Matris hücrelerinin günlük hayatta kalma eğrisi: gün 0..Days, tekrar ortalaması ve %95 yarı genişliği.</summary>
        public static string SurvivalCsv(CohortStudy s)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(CsvComment).Append('\n');
            sb.Append("profile,scenario,policy,day,retentionMean,halfWidth\n");
            for (int c = 0; c < s.Matrix.Cells.Length; c++)
            {
                MatrixCell cell = s.Matrix.Cells[c];
                int days = cell.Runs.Results[0][0].Days;
                for (int p = 0; p < s.Matrix.PolicyNames.Length; p++)
                {
                    for (int d = 0; d <= days; d++)
                    {
                        Interval v = Stats.Of(RetentionSamples(cell.Runs, p, d));
                        sb.Append(cell.Profile.Name).Append(',').Append(cell.Scenario.Name).Append(',').Append(s.Matrix.PolicyNames[p]).Append(',')
                          .Append(I(d)).Append(',').Append(Csv(v.Mean)).Append(',').Append(Csv(v.HalfWidth)).Append('\n');
                    }
                }
            }

            return sb.ToString();
        }

        // ------------------------------------------------------------------ formatting helpers

        private static string CellName(MatrixCell cell)
        {
            return cell.Profile.Name + " / " + cell.Scenario.Name;
        }

        private static string ProfileText(SkillProfile profile)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < profile.Bots.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(profile.Bots[i]).Append(' ').Append(Num(profile.Weights[i]));
            }

            return sb.ToString();
        }

        private static string VerdictText(Verdict v)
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

        private static string VerdictLetter(Verdict v)
        {
            switch (v)
            {
                case Verdict.Ahead: return "Ö";
                case Verdict.Behind: return "G";
                case Verdict.Mixed: return "K";
                case Verdict.NoInformation: return "-";
                default: return "B";
            }
        }

        private static int IndexOf(string[] names, string name)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal)) return i;
            }

            return -1;
        }

        private static bool Equivalent(CohortResult a, CohortResult b)
        {
            if (a.Attempts != b.Attempts || a.Wins != b.Wins || a.Revenue != b.Revenue || a.FrustrationEvents != b.FrustrationEvents
                || a.CelebrationMoments != b.CelebrationMoments || a.ActiveAtDayStart.Length != b.ActiveAtDayStart.Length) return false;
            for (int i = 0; i < a.ActiveAtDayStart.Length; i++)
            {
                if (a.ActiveAtDayStart[i] != b.ActiveAtDayStart[i]) return false;
            }

            return true;
        }

        private static string I(int value)
        {
            return value.ToString(Inv);
        }

        private static string I64(long value)
        {
            return value.ToString(Inv);
        }

        /// <summary>Okunur sayı: en çok 4 ondalık, gereksiz sıfır yok.</summary>
        private static string Num(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "n/a";
            return NoNegativeZero(value.ToString("0.####", Inv));
        }

        /// <summary>CSV sayı: 6 ondalık; tanımsız = boş.</summary>
        private static string Csv(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return string.Empty;
            return NoNegativeZero(value.ToString("F6", Inv));
        }

        private static string Fixed(double value, int decimals)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "n/a";
            return NoNegativeZero(value.ToString("F" + decimals.ToString(Inv), Inv));
        }

        private static string Show(Interval v)
        {
            if (!v.IsDefined) return "n/a";
            return Fixed(v.Mean, 3) + (double.IsInfinity(v.HalfWidth) ? string.Empty : " ±" + Fixed(v.HalfWidth, 3));
        }

        private static string ShowSigned(Interval v)
        {
            return ShowSigned(v, 3, true);
        }

        private static string ShowSigned(Interval v, int decimals)
        {
            return ShowSigned(v, decimals, false);
        }

        private static string ShowSigned(Interval v, int decimals, bool withHalfWidth)
        {
            if (!v.IsDefined) return "n/a";
            string text = Fixed(v.Mean, decimals);
            if (!text.StartsWith("-", StringComparison.Ordinal)) text = "+" + text;
            if (withHalfWidth && !double.IsInfinity(v.HalfWidth)) text += " ±" + Fixed(v.HalfWidth, decimals);
            return text;
        }

        private static string NoNegativeZero(string text)
        {
            if (text.Length > 1 && text[0] == '-')
            {
                bool allZero = true;
                for (int i = 1; i < text.Length; i++)
                {
                    if (text[i] != '0' && text[i] != '.') allZero = false;
                }

                if (allZero) return text.Substring(1);
            }

            return text;
        }

        /// <summary>Basit Markdown tablo kurucu.</summary>
        private sealed class Table
        {
            private readonly string[] header;
            private readonly List<string[]> rows = new List<string[]>();

            public Table(params string[] header)
            {
                this.header = header;
            }

            public void Add(params string[] cells)
            {
                if (cells.Length != header.Length) throw new ArgumentException("hücre sayısı başlıkla uyuşmuyor");
                rows.Add(cells);
            }

            public void Write(StringBuilder sb)
            {
                sb.Append("| ").Append(string.Join(" | ", header)).Append(" |\n");
                sb.Append('|');
                for (int i = 0; i < header.Length; i++) sb.Append("---|");
                sb.Append('\n');
                for (int r = 0; r < rows.Count; r++) sb.Append("| ").Append(string.Join(" | ", rows[r])).Append(" |\n");
                sb.Append('\n');
            }
        }
    }
}
