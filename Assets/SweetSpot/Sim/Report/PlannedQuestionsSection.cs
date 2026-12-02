using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SweetSpot.Core.Levels;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Metrics;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Report
{
    /// <summary>
    /// "Planlı sorular" bölümü: <c>docs/results/hypothesis.md</c> §3'teki S1-S6'nın her biri için YALNIZ ölçülen değerler.
    /// Yön söylenmez, değer yargısı yazılmaz; karşılaştırmalar sayısal ifadelerdir ("örtüşüyor", "ayrışıyor").
    /// Her tablonun başında <see cref="MarkdownReportWriter.Disclaimer"/> cümlesi vardır.
    /// </summary>
    internal static class PlannedQuestionsSection
    {
        private const double SkillCloseThreshold = 0.05;

        internal static void Append(StringBuilder sb, IReadOnlyList<GameRecord> records, IReadOnlyList<LevelMetrics> metrics,
            IReadOnlyDictionary<string, LevelTier> tiers)
        {
            List<string> levels = new List<string>();
            for (int i = 0; i < metrics.Count; i++)
            {
                if (!levels.Contains(metrics[i].Level)) levels.Add(metrics[i].Level);
            }

            sb.Append("## Planlı sorular (hypothesis.md S1-S6)\n\n");
            sb.Append("Bu bölüm `docs/results/hypothesis.md` §3'teki planlı soruların ölçülen değerlerini verir; yorum ve değer yargısı içermez. ");
            sb.Append("Aralıklar %95 Wilson aralığıdır ve çoklu karşılaştırma için düzeltilmemiştir; \"örtüşüyor\" resmi bir anlamlılık testi değildir.\n\n");
            AppendS1(sb, records, metrics, levels);
            AppendS2(sb, metrics, levels);
            AppendS3(sb, metrics, levels, tiers);
            AppendS4(sb, metrics);
            AppendS5S6(sb, metrics);
        }

        private static void Header(StringBuilder sb, string title)
        {
            sb.Append("### ").Append(title).Append("\n\n");
            sb.Append(MarkdownReportWriter.Disclaimer).Append("\n\n");
        }

        private static LevelMetrics Find(IReadOnlyList<LevelMetrics> metrics, string level, string bot, int preview)
        {
            for (int i = 0; i < metrics.Count; i++)
            {
                LevelMetrics m = metrics[i];
                if (string.Equals(m.Level, level, StringComparison.Ordinal) && string.Equals(m.Bot, bot, StringComparison.Ordinal) && m.Preview == preview) return m;
            }

            return null;
        }

        private static bool Overlap(LevelMetrics a, LevelMetrics b)
        {
            return a.WinRateHigh >= b.WinRateLow && b.WinRateHigh >= a.WinRateLow;
        }

        private static string YesNo(bool value)
        {
            return value ? "evet" : "hayır";
        }

        private static string Range(LevelMetrics m)
        {
            return "[" + MarkdownReportWriter.Fmt(m.WinRateLow) + ", " + MarkdownReportWriter.Fmt(m.WinRateHigh) + "]";
        }

        // --- S1 ---

        private static void AppendS1(StringBuilder sb, IReadOnlyList<GameRecord> records, IReadOnlyList<LevelMetrics> metrics, List<string> levels)
        {
            Header(sb, "S1. Açık Dolum: Greedy, önizleme 2 ile önizleme 0");
            bool any = false;
            StringBuilder rows = new StringBuilder();
            for (int i = 0; i < levels.Count; i++)
            {
                LevelMetrics closed = Find(metrics, levels[i], GreedyBot.BotName, 0);
                LevelMetrics open = Find(metrics, levels[i], GreedyBot.BotName, 2);
                if (closed == null || open == null) continue;
                any = true;
                rows.Append("| ").Append(MarkdownReportWriter.Cell(levels[i]))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(closed.WinRate)).Append(" | ").Append(Range(closed))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(open.WinRate)).Append(" | ").Append(Range(open))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(open.WinRate - closed.WinRate))
                    .Append(" | ").Append(YesNo(Overlap(closed, open))).Append(" |\n");
            }

            if (!any)
            {
                sb.Append("Greedy önizleme 0 ve 2 ile birlikte koşulmadı; S1 hesaplanamadı.\n\n");
            }
            else
            {
                sb.Append("Fark = WinRate(Greedy, P=2) − WinRate(Greedy, P=0), seviye başına.\n\n");
                sb.Append("| Seviye | P=0 kazanma | P=0 %95 Wilson | P=2 kazanma | P=2 %95 Wilson | Fark | Aralıklar örtüşüyor mu |\n|---|---|---|---|---|---|---|\n");
                sb.Append(rows).Append('\n');
            }

            AppendRandomControl(sb, records);
        }

        // Kontrol: Random önizlemeyi görmez; P=0 ve P=2 kayıtları aynı olmalı.
        private static void AppendRandomControl(StringBuilder sb, IReadOnlyList<GameRecord> records)
        {
            Dictionary<string, GameRecord> closed = new Dictionary<string, GameRecord>(StringComparer.Ordinal);
            for (int i = 0; i < records.Count; i++)
            {
                GameRecord r = records[i];
                if (string.Equals(r.Bot, RandomBot.BotName, StringComparison.Ordinal) && r.Preview == 0) closed[Key(r)] = r;
            }

            int compared = 0;
            int differing = 0;
            for (int i = 0; i < records.Count; i++)
            {
                GameRecord r = records[i];
                if (!string.Equals(r.Bot, RandomBot.BotName, StringComparison.Ordinal) || r.Preview != 2) continue;
                GameRecord other;
                if (!closed.TryGetValue(Key(r), out other)) continue;
                compared++;
                if (!SameExceptPreview(r, other)) differing++;
            }

            if (compared == 0)
            {
                sb.Append("Random kontrolü: Random için önizleme 0 ve 2 kayıtları birlikte yok; karşılaştırılamadı.\n\n");
                return;
            }

            sb.Append("Random kontrolü (Random dolumu görmez, P=0 ve P=2 kayıtları aynı olmalı): karşılaştırılan oyun ")
                .Append(MarkdownReportWriter.Int(compared)).Append(", kayıtları farklı olan oyun ").Append(MarkdownReportWriter.Int(differing)).Append(".\n\n");
        }

        private static string Key(GameRecord r)
        {
            return r.Level + "\n" + r.Seed.ToString(CultureInfo.InvariantCulture);
        }

        private static bool SameExceptPreview(GameRecord a, GameRecord b)
        {
            if (a.Won != b.Won || a.MovesUsed != b.MovesUsed || a.MovesLeft != b.MovesLeft || a.RemainingUnits != b.RemainingUnits
                || a.TotalUnits != b.TotalUnits || a.MinExtraMovesToWin != b.MinExtraMovesToWin
                || a.MaxCascadeDepth != b.MaxCascadeDepth || a.BoostersActivated != b.BoostersActivated) return false;
            return SameList(a.RemainingByExtra, b.RemainingByExtra) && SameList(a.MaxCascadeDepthByExtra, b.MaxCascadeDepthByExtra)
                && SameList(a.BoostersActivatedByExtra, b.BoostersActivatedByExtra);
        }

        private static bool SameList(IReadOnlyList<int> a, IReadOnlyList<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i]) return false;
            }

            return true;
        }

        // --- S2 ---

        private static void AppendS2(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics, List<string> levels)
        {
            Header(sb, "S2. Beceri duyarlılığı: Greedy − Random");
            IReadOnlyList<SkillSensitivityRow> rows = MetricsAggregator.SkillSensitivity(metrics);
            if (rows.Count == 0)
            {
                sb.Append("Greedy ve Random birlikte koşulmadı; S2 hesaplanamadı.\n\n");
                return;
            }

            sb.Append("Fark = WinRate(Greedy) − WinRate(Random). Eşik: |fark| < ").Append(MarkdownReportWriter.Fmt(SkillCloseThreshold)).Append(" (VARSAYIM).\n\n");
            sb.Append("| Seviye | Önizleme | Greedy | Random | Fark | \\|Fark\\| < 0.050 | Aralıklar örtüşüyor mu |\n|---|---|---|---|---|---|---|\n");
            for (int i = 0; i < rows.Count; i++)
            {
                SkillSensitivityRow r = rows[i];
                LevelMetrics greedy = Find(metrics, r.Level, GreedyBot.BotName, r.Preview);
                LevelMetrics random = Find(metrics, r.Level, RandomBot.BotName, r.Preview);
                sb.Append("| ").Append(MarkdownReportWriter.Cell(r.Level)).Append(" | ").Append(MarkdownReportWriter.Int(r.Preview))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(r.GreedyWinRate)).Append(" | ").Append(MarkdownReportWriter.Fmt(r.RandomWinRate))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(r.Difference))
                    .Append(" | ").Append(YesNo(Math.Abs(r.Difference) < SkillCloseThreshold))
                    .Append(" | ").Append(YesNo(Overlap(greedy, random))).Append(" |\n");
            }

            sb.Append('\n');
        }

        // --- S3 ---

        private static string TierName(LevelTier tier)
        {
            if (tier == LevelTier.Easy) return "easy";
            if (tier == LevelTier.Normal) return "normal";
            return "hard";
        }

        private static void AppendS3(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics, List<string> levels, IReadOnlyDictionary<string, LevelTier> tiers)
        {
            Header(sb, "S3. Seviye niyeti (tier) ile ölçülen Greedy kazanma oranı");
            if (tiers == null)
            {
                sb.Append("Niyet (tier) bilgisi verilmedi (rapor yalnız ham kayıttan üretildi, seviye klasörü verilmedi); S3 hesaplanamadı.\n\n");
                return;
            }

            List<int> previews = new List<int>();
            for (int i = 0; i < metrics.Count; i++)
            {
                if (string.Equals(metrics[i].Bot, GreedyBot.BotName, StringComparison.Ordinal) && !previews.Contains(metrics[i].Preview)) previews.Add(metrics[i].Preview);
            }

            if (previews.Count == 0)
            {
                sb.Append("Greedy koşulmadı; S3 hesaplanamadı.\n\n");
                return;
            }

            sb.Append("Niyet sırası: easy, normal, hard (tasarımcının niyeti). Ölçülen sıra, Greedy kazanma oranıdır. Karşılaştırmalar yalnız sayısaldır.\n");
            sb.Append("Hipotezdeki \"listelenir\" ifadesi, değer yargısı içeren bir sıfattan kaçınmak için bilinçli olarak aşağıdaki \"ayrıştığı seviye çiftleri\" tablosuna çevrilmiştir.\n\n");
            for (int p = 0; p < previews.Count; p++)
            {
                int preview = previews[p];
                sb.Append("**Önizleme ").Append(MarkdownReportWriter.Int(preview)).Append("**\n\n");
                sb.Append(MarkdownReportWriter.Disclaimer).Append("\n\n");
                sb.Append("| Seviye | Niyet | Greedy kazanma | %95 Wilson |\n|---|---|---|---|\n");
                List<LevelMetrics> rated = new List<LevelMetrics>();
                List<LevelTier> ratedTiers = new List<LevelTier>();
                for (int i = 0; i < levels.Count; i++)
                {
                    LevelMetrics m = Find(metrics, levels[i], GreedyBot.BotName, preview);
                    if (m == null) continue;
                    LevelTier tier;
                    bool known = tiers.TryGetValue(levels[i], out tier);
                    sb.Append("| ").Append(MarkdownReportWriter.Cell(levels[i])).Append(" | ").Append(known ? TierName(tier) : MarkdownReportWriter.Missing)
                        .Append(" | ").Append(MarkdownReportWriter.Fmt(m.WinRate)).Append(" | ").Append(Range(m)).Append(" |\n");
                    if (known)
                    {
                        rated.Add(m);
                        ratedTiers.Add(tier);
                    }
                }

                sb.Append('\n');
                AppendTierGroups(sb, rated, ratedTiers);
                AppendDivergingPairs(sb, rated, ratedTiers);
            }
        }

        private static void AppendTierGroups(StringBuilder sb, List<LevelMetrics> rated, List<LevelTier> ratedTiers)
        {
            sb.Append("Hipotezdeki \"grup aralığı\" yerine: her grup için seviye başına Wilson aralıkları yukarıdaki tabloda verilir; aşağıdaki tablo grubun seviye oranlarının ortalamasını, en düşük ve en yüksek seviye oranını (seviyeler arası aralık) verir.\n\n");
            sb.Append(MarkdownReportWriter.Disclaimer).Append("\n\n");
            sb.Append("| Niyet | Seviye sayısı | Seviye oranlarının ortalaması | En düşük seviye oranı | En yüksek seviye oranı |\n|---|---|---|---|---|\n");
            List<double> means = new List<double>();
            List<string> names = new List<string>();
            LevelTier[] order = { LevelTier.Easy, LevelTier.Normal, LevelTier.Hard };
            for (int t = 0; t < order.Length; t++)
            {
                int count = 0;
                double sum = 0.0;
                double min = 1.0;
                double max = 0.0;
                for (int i = 0; i < rated.Count; i++)
                {
                    if (ratedTiers[i] != order[t]) continue;
                    count++;
                    sum += rated[i].WinRate;
                    if (rated[i].WinRate < min) min = rated[i].WinRate;
                    if (rated[i].WinRate > max) max = rated[i].WinRate;
                }

                if (count == 0) continue;
                double mean = sum / count;
                means.Add(mean);
                names.Add(TierName(order[t]));
                sb.Append("| ").Append(TierName(order[t])).Append(" | ").Append(MarkdownReportWriter.Int(count)).Append(" | ").Append(MarkdownReportWriter.Fmt(mean))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(min)).Append(" | ").Append(MarkdownReportWriter.Fmt(max)).Append(" |\n");
            }

            bool sameOrder = true;
            for (int i = 1; i < means.Count; i++)
            {
                if (means[i - 1] < means[i]) sameOrder = false;
            }

            sb.Append("\nGrup ortalamaları niyet sırasını (easy ≥ normal ≥ hard) koruyor mu: ").Append(means.Count < 2 ? "karşılaştırılamadı (tek grup)" : YesNo(sameOrder)).Append(".\n\n");
        }

        // Niyette A, B'den kolay (tier A < tier B) iken ölçülen kazanma oranı A < B olan çiftler.
        private static void AppendDivergingPairs(StringBuilder sb, List<LevelMetrics> rated, List<LevelTier> ratedTiers)
        {
            int total = 0;
            StringBuilder rows = new StringBuilder();
            int diverging = 0;
            for (int a = 0; a < rated.Count; a++)
            {
                for (int b = 0; b < rated.Count; b++)
                {
                    if ((int)ratedTiers[a] >= (int)ratedTiers[b]) continue;
                    total++;
                    if ((long)rated[a].Wins * rated[b].Games >= (long)rated[b].Wins * rated[a].Games) continue;
                    diverging++;
                    rows.Append("| ").Append(MarkdownReportWriter.Cell(rated[a].Level)).Append(" | ").Append(TierName(ratedTiers[a])).Append(" | ").Append(MarkdownReportWriter.Fmt(rated[a].WinRate))
                        .Append(" | ").Append(MarkdownReportWriter.Cell(rated[b].Level)).Append(" | ").Append(TierName(ratedTiers[b])).Append(" | ").Append(MarkdownReportWriter.Fmt(rated[b].WinRate)).Append(" |\n");
                }
            }

            sb.Append("Niyet sırası ile ölçülen sıranın ayrıştığı seviye çiftleri (niyette A, B'den kolay; ölçülen kazanma oranı A < B): ")
                .Append(MarkdownReportWriter.Int(diverging)).Append(" / ").Append(MarkdownReportWriter.Int(total)).Append(" çift.\n\n");
            if (diverging == 0) return;
            sb.Append(MarkdownReportWriter.Disclaimer).Append("\n\n");
            sb.Append("| Seviye A | Niyet A | Greedy A | Seviye B | Niyet B | Greedy B |\n|---|---|---|---|---|---|\n");
            sb.Append(rows).Append('\n');
        }

        // --- S4 ---

        private static void AppendS4(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics)
        {
            Header(sb, "S4. Ritim: ardışık seviyelerde Greedy kazanma oranı < 0,4");
            IReadOnlyList<RhythmPair> pairs = MetricsAggregator.RhythmPairs(metrics);
            List<int> previews = new List<int>();
            for (int i = 0; i < metrics.Count; i++)
            {
                if (string.Equals(metrics[i].Bot, GreedyBot.BotName, StringComparison.Ordinal) && !previews.Contains(metrics[i].Preview)) previews.Add(metrics[i].Preview);
            }

            if (previews.Count == 0)
            {
                sb.Append("Greedy koşulmadı; S4 hesaplanamadı.\n\n");
                return;
            }

            sb.Append("| Önizleme | Greedy kazanma oranı < 0.4 olan seviyeler | Ardışık çift sayısı |\n|---|---|---|\n");
            for (int p = 0; p < previews.Count; p++)
            {
                StringBuilder low = new StringBuilder();
                for (int i = 0; i < metrics.Count; i++)
                {
                    LevelMetrics m = metrics[i];
                    if (!string.Equals(m.Bot, GreedyBot.BotName, StringComparison.Ordinal) || m.Preview != previews[p]) continue;
                    if (!MetricsAggregator.IsHard(m)) continue;
                    if (low.Length > 0) low.Append(", ");
                    low.Append(MarkdownReportWriter.Cell(m.Level));
                }

                int count = 0;
                for (int i = 0; i < pairs.Count; i++)
                {
                    if (pairs[i].Preview == previews[p]) count++;
                }

                sb.Append("| ").Append(MarkdownReportWriter.Int(previews[p])).Append(" | ").Append(low.Length == 0 ? "yok" : low.ToString())
                    .Append(" | ").Append(MarkdownReportWriter.Int(count)).Append(" |\n");
            }

            sb.Append("\nÇiftlerin listesi yukarıdaki \"Ritim raporu\" bölümündedir; eşik tam 0,4 ise seviye sayılmaz (kazanma × 10 < N × 4).\n\n");
        }

        // --- S5 ve S6 ---

        private static void AppendS5S6(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics)
        {
            Header(sb, "S5 ve S6. Kıl payı kayıp ve telafi sondası");
            sb.Append("k = ").Append(MarkdownReportWriter.Int(LevelMetrics.NearMissUnits)).Append(" birim; sonda = kıl payı kayıpta ").Append(MarkdownReportWriter.Int(LevelMetrics.ProbeExtraMoves))
                .Append(" ek hamleyle kazanılan (aynı bot devam eder). Kıl payı kayıp oranı bir tanı metriğidir. Payda 0 ise \"—\".\n\n");
            sb.Append("| Seviye | Bot | Önizleme | Kayıp | Kıl payı kayıp | Kıl payı oranı (N'e göre) | Kıl payı / kayıp | Sondayla kazanılan | Sondayla kazanılan / kıl payı kayıp |\n|---|---|---|---|---|---|---|---|---|\n");
            for (int i = 0; i < metrics.Count; i++)
            {
                LevelMetrics m = metrics[i];
                sb.Append("| ").Append(MarkdownReportWriter.Cell(m.Level)).Append(" | ").Append(MarkdownReportWriter.Cell(m.Bot)).Append(" | ").Append(MarkdownReportWriter.Int(m.Preview))
                    .Append(" | ").Append(MarkdownReportWriter.Int(m.Losses)).Append(" | ").Append(MarkdownReportWriter.Int(m.NearMissLosses))
                    .Append(" | ").Append(MarkdownReportWriter.Fmt(m.NearMissRate)).Append(" | ").Append(MarkdownReportWriter.Fmt(m.NearMissShareOfLosses))
                    .Append(" | ").Append(MarkdownReportWriter.Int(m.ProbeWins)).Append(" | ").Append(MarkdownReportWriter.Fmt(m.PostRescueWinRate)).Append(" |\n");
            }

            sb.Append('\n');
        }
    }
}
