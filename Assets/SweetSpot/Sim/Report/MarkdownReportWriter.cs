using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SweetSpot.Core.Levels;
using SweetSpot.Sim.Metrics;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Report
{
    /// <summary>
    /// Ham kayıttan özet Markdown üretir (CSV ile aynı veriden). Her rapor <see cref="Disclaimer"/> cümlesiyle başlar.
    /// Çıktı kültürden bağımsızdır: ondalıklar <see cref="CultureInfo.InvariantCulture"/> ile 3 basamak, satır sonu "\n".
    /// Zamanlama ya da saat bilgisi içermez (aynı veri = aynı bayt).
    /// </summary>
    public static class MarkdownReportWriter
    {
        public const string Disclaimer = "Simüle edilmiştir; gerçek oyuncu verisi değildir.";

        /// <summary>Değer yoksa (payda 0) tablo hücresi.</summary>
        public const string Missing = "—";

        public static string Write(IReadOnlyList<GameRecord> records)
        {
            return Write(records, null);
        }

        /// <param name="tiers">Seviye kimliği → tasarımcının niyeti (S3 için); null ise S3 tablosu "niyet bilgisi verilmedi" der.</param>
        public static string Write(IReadOnlyList<GameRecord> records, IReadOnlyDictionary<string, LevelTier> tiers)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            IReadOnlyList<LevelMetrics> metrics = MetricsAggregator.Aggregate(records);
            StringBuilder sb = new StringBuilder(4096);
            sb.Append(Disclaimer).Append("\n\n");
            sb.Append("# Sweet Spot: bot düzeyi zorluk ölçümü\n\n");
            AppendScope(sb, records, metrics);
            AppendMainTable(sb, metrics);
            AppendSkillTable(sb, MetricsAggregator.SkillSensitivity(metrics));
            AppendRhythm(sb, MetricsAggregator.RhythmPairs(metrics));
            AppendHistogram(sb, metrics);
            PlannedQuestionsSection.Append(sb, records, metrics, tiers);
            AppendDefinitions(sb);
            return sb.ToString();
        }

        private static void AppendScope(StringBuilder sb, IReadOnlyList<GameRecord> records, IReadOnlyList<LevelMetrics> metrics)
        {
            List<string> levels = new List<string>();
            List<string> bots = new List<string>();
            List<int> previews = new List<int>();
            long firstSeed = long.MaxValue;
            long lastSeed = long.MinValue;
            for (int i = 0; i < records.Count; i++)
            {
                GameRecord r = records[i];
                if (!levels.Contains(r.Level)) levels.Add(r.Level);
                if (!bots.Contains(r.Bot)) bots.Add(r.Bot);
                if (!previews.Contains(r.Preview)) previews.Add(r.Preview);
                if (r.Seed < firstSeed) firstSeed = r.Seed;
                if (r.Seed > lastSeed) lastSeed = r.Seed;
            }

            sb.Append("## Kapsam\n\n");
            sb.Append("- Oyun sayısı: ").Append(Int(records.Count)).Append('\n');
            sb.Append("- Seviyeler (sıra): ").Append(Join(levels)).Append('\n');
            sb.Append("- Botlar: ").Append(Join(bots)).Append('\n');
            sb.Append("- Önizleme derinlikleri: ").Append(JoinInts(previews)).Append('\n');
            if (records.Count > 0)
            {
                sb.Append("- Hücre başına tohum N: ").Append(Int(metrics[0].Games)).Append(" (tohumlar ")
                    .Append(firstSeed.ToString(CultureInfo.InvariantCulture)).Append(" .. ")
                    .Append(lastSeed.ToString(CultureInfo.InvariantCulture)).Append(", tüm hücrelerde aynı)\n");
            }

            sb.Append("- Kıl payı eşiği k: ").Append(Int(LevelMetrics.NearMissUnits)).Append(" birim\n");
            sb.Append("- Kayıtlar politikasızdır: bot telafisiz oynar; kayıp sonrası ek hamleler ham kayıtta (CSV) tutulur.\n\n");
        }

        private static void AppendMainTable(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics)
        {
            sb.Append("## Seviye x bot x önizleme\n\n");
            sb.Append("| Seviye | Bot | Önizleme | N | Kazanma | %95 Wilson | Kalan hamle (kazanılan) | Akış | Kıl payı kayıp | Kıl payı / kayıp | Telafi sonrası kazanma |\n");
            sb.Append("|---|---|---|---|---|---|---|---|---|---|---|\n");
            for (int i = 0; i < metrics.Count; i++)
            {
                LevelMetrics m = metrics[i];
                sb.Append("| ").Append(Cell(m.Level)).Append(" | ").Append(Cell(m.Bot)).Append(" | ").Append(Int(m.Preview))
                    .Append(" | ").Append(Int(m.Games))
                    .Append(" | ").Append(Fmt(m.WinRate))
                    .Append(" | [").Append(Fmt(m.WinRateLow)).Append(", ").Append(Fmt(m.WinRateHigh)).Append(']')
                    .Append(" | ").Append(Fmt(m.AverageMovesLeftOnWins))
                    .Append(" | ").Append(Fmt(m.FlowRate))
                    .Append(" | ").Append(Fmt(m.NearMissRate))
                    .Append(" | ").Append(Fmt(m.NearMissShareOfLosses))
                    .Append(" | ").Append(Fmt(m.PostRescueWinRate))
                    .Append(" |\n");
            }

            sb.Append('\n');
        }

        private static void AppendSkillTable(StringBuilder sb, IReadOnlyList<SkillSensitivityRow> rows)
        {
            sb.Append("## Beceri duyarlılığı\n\n");
            if (rows.Count == 0)
            {
                sb.Append("Greedy ve Random birlikte koşulmadı; beceri duyarlılığı hesaplanamadı.\n\n");
                return;
            }

            sb.Append("Fark = WinRate(Greedy) − WinRate(Random). Sıfıra yakınsa sonuç beceriden çok şansa bağlıdır.\n\n");
            sb.Append("| Seviye | Önizleme | Greedy | Random | Fark |\n|---|---|---|---|---|\n");
            for (int i = 0; i < rows.Count; i++)
            {
                SkillSensitivityRow r = rows[i];
                sb.Append("| ").Append(Cell(r.Level)).Append(" | ").Append(Int(r.Preview)).Append(" | ").Append(Fmt(r.GreedyWinRate))
                    .Append(" | ").Append(Fmt(r.RandomWinRate)).Append(" | ").Append(Fmt(r.Difference)).Append(" |\n");
            }

            sb.Append('\n');
        }

        private static void AppendRhythm(StringBuilder sb, IReadOnlyList<RhythmPair> pairs)
        {
            sb.Append("## Ritim raporu\n\n");
            sb.Append("Ardışık iki seviyenin Greedy kazanma oranı da 0,4'ten küçükse çift listelenir (seviye sırası = klasördeki ordinal dosya adı sırası).\n\n");
            if (pairs.Count == 0)
            {
                sb.Append("Çift yok (Greedy koşulmadıysa bu da \"çift yok\" görünür; Kapsam bölümündeki botlara bakın).\n\n");
                return;
            }

            sb.Append("| Önizleme | Seviye A | Seviye B | Greedy A | Greedy B |\n|---|---|---|---|---|\n");
            for (int i = 0; i < pairs.Count; i++)
            {
                RhythmPair p = pairs[i];
                sb.Append("| ").Append(Int(p.Preview)).Append(" | ").Append(Cell(p.FirstLevel)).Append(" | ").Append(Cell(p.SecondLevel))
                    .Append(" | ").Append(Fmt(p.FirstWinRate)).Append(" | ").Append(Fmt(p.SecondWinRate)).Append(" |\n");
            }

            sb.Append("\nListe boş değil: seviye sırası gözden geçirilmeli (paket c'ye geri bildirim).\n\n");
        }

        private static void AppendHistogram(StringBuilder sb, IReadOnlyList<LevelMetrics> metrics)
        {
            sb.Append("## Kayıp uzaklık histogramı\n\n");
            sb.Append("Telafisiz kayıplarda asıl hamleler bittiğinde kalan hedef birimi (kayıp sayısı).\n\n");
            sb.Append("| Seviye | Bot | Önizleme");
            for (int b = 0; b < LevelMetrics.LossBucketLabels.Count; b++) sb.Append(" | ").Append(LevelMetrics.LossBucketLabels[b]);
            sb.Append(" |\n|---|---|---");
            for (int b = 0; b < LevelMetrics.LossBucketLabels.Count; b++) sb.Append("|---");
            sb.Append("|\n");
            for (int i = 0; i < metrics.Count; i++)
            {
                LevelMetrics m = metrics[i];
                sb.Append("| ").Append(Cell(m.Level)).Append(" | ").Append(Cell(m.Bot)).Append(" | ").Append(Int(m.Preview));
                for (int b = 0; b < m.LossHistogram.Count; b++) sb.Append(" | ").Append(Int(m.LossHistogram[b]));
                sb.Append(" |\n");
            }

            sb.Append('\n');
        }

        private static void AppendDefinitions(StringBuilder sb)
        {
            sb.Append("## Tanımlar ve sınırlar\n\n");
            sb.Append("- Kazanma: asıl hamlelerde (telafisiz, ücretli devamsız) hedefin tamamlanması. Aralık: %95 Wilson; aralıklar çoklu karşılaştırma için düzeltilmemiştir.\n");
            sb.Append("- Akış: kazanılıp ").Append(Int(LevelMetrics.FlowMinMovesLeft)).Append("..").Append(Int(LevelMetrics.FlowMaxMovesLeft)).Append(" hamle kalan oyunların tüm oyunlara oranı (eşik VARSAYIM).\n");
            sb.Append("- Kıl payı kayıp: kazanılmayan ve asıl hamleler sonunda kalan birim <= k olan oyun; oran N'e ve kayıplara göre verilir. Bu bir tanı metriğidir, artırılacak hedef değildir.\n");
            sb.Append("- Telafi sonrası kazanma: kıl payı kayıplardan, ").Append(Int(LevelMetrics.ProbeExtraMoves)).Append(" ek hamleyle (aynı bot devam eder) kazanılan pay; referans politikaların telafi tutarı VARSAYIM.\n");
            sb.Append("- Beceri duyarlılığı: WinRate(Greedy) − WinRate(Random). Random dolum önizlemesine bakmadığı için önizleme derinlikleri arasında aynı kaydı verir.\n");
            sb.Append("- Geçerlilik tehditleri: bot gerçek oyuncu değildir (öğrenmez, sıkılmaz, bırakmaz); k ve hedef birimleri keyfidir, hedef türleri karşılaştırılamaz; az seviye ve seviyeleri bota göre ayarlamak aşırı uyum yaratır.\n");
        }

        internal static string Fmt(double value)
        {
            if (double.IsNaN(value)) return Missing;
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        internal static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        internal static string Cell(string text)
        {
            return text.Replace("|", "\\|");
        }

        private static string Join(List<string> items)
        {
            return string.Join(", ", items.ToArray());
        }

        private static string JoinInts(List<int> items)
        {
            string[] parts = new string[items.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = Int(items[i]);
            return string.Join(", ", parts);
        }
    }
}
