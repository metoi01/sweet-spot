using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Report
{
    /// <summary>
    /// Ham kaydı CSV'ye yazar (tasarım belgesi §5; paketler arası sözleşme: sütun adları ve sırası değişmez).
    /// Biçim: UTF-8 (çağıran BOM'suz yazar), satır sonu yalnız "\n", ondalık yok (yalnız tamsayı), her sayı
    /// <see cref="CultureInfo.InvariantCulture"/> ile yazılır; <c>won</c> 1 ya da 0; <c>...ByExtra</c> sütunları ';' ile ayrılmış
    /// <c>E_max + 1</c> tamsayı (<c>e</c>'inci değer ilk <c>e</c> uzatma hamlesinden sonraki durum).
    /// </summary>
    public static class CsvReportWriter
    {
        public static readonly IReadOnlyList<string> Columns = Array.AsReadOnly(new[]
        {
            "level", "bot", "preview", "seed", "won", "movesUsed", "movesLeft", "remainingUnits", "totalUnits",
            "minExtraMovesToWin", "remainingByExtra", "maxCascadeDepth", "boostersActivated",
            "maxCascadeDepthByExtra", "boostersActivatedByExtra"
        });

        /// <summary>Başlık satırı (satır sonu olmadan).</summary>
        public static string Header => string.Join(",", Columns);

        /// <summary>Başlık ve her kayıt için bir satır; her satır "\n" ile biter.</summary>
        public static string Write(IReadOnlyList<GameRecord> records)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            StringBuilder sb = new StringBuilder(128 + records.Count * 96);
            sb.Append(Header).Append('\n');
            for (int i = 0; i < records.Count; i++) sb.Append(FormatRow(records[i])).Append('\n');
            return sb.ToString();
        }

        public static string FormatRow(GameRecord r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            StringBuilder sb = new StringBuilder(96);
            sb.Append(Escape(r.Level)).Append(',');
            sb.Append(Escape(r.Bot)).Append(',');
            sb.Append(Int(r.Preview)).Append(',');
            sb.Append(r.Seed.ToString(CultureInfo.InvariantCulture)).Append(',');
            sb.Append(r.Won ? "1" : "0").Append(',');
            sb.Append(Int(r.MovesUsed)).Append(',');
            sb.Append(Int(r.MovesLeft)).Append(',');
            sb.Append(Int(r.RemainingUnits)).Append(',');
            sb.Append(Int(r.TotalUnits)).Append(',');
            sb.Append(Int(r.MinExtraMovesToWin)).Append(',');
            AppendList(sb, r.RemainingByExtra).Append(',');
            sb.Append(Int(r.MaxCascadeDepth)).Append(',');
            sb.Append(Int(r.BoostersActivated)).Append(',');
            AppendList(sb, r.MaxCascadeDepthByExtra).Append(',');
            AppendList(sb, r.BoostersActivatedByExtra);
            return sb.ToString();
        }

        private static StringBuilder AppendList(StringBuilder sb, IReadOnlyList<int> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(Int(values[i]));
            }

            return sb;
        }

        private static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // RFC 4180: virgül, çift tırnak ya da satır sonu içeren alan tırnaklanır.
        private static string Escape(string field)
        {
            if (field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return field;
            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}
