using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// §5 ham kayıt CSV'sini okur ve (seviye, bot, önizleme) gruplarına ayırır. Ondalık ya da binlik ayırıcı yoktur;
    /// tüm sayı ayrıştırma <see cref="CultureInfo.InvariantCulture"/>. Alanlarda tırnak desteklenmez (şemada yok).
    /// Seviye kimliği metindir ("03" sayıya çevrilmez). Gruplar tohuma göre sıralıdır: dosya satır sırası sonucu değiştirmez.
    /// '#' ile başlayan satırlar (baştaki boşluk yok sayılarak) yorumdur ve atlanır; ör. kohort CSV'lerinin ilk satırı
    /// "# Simüle; gerçek oyuncu verisi değildir.". Hata mesajlarındaki satır numaraları dosyadaki fiziksel satırdır.
    /// </summary>
    public sealed class RecordTable
    {
        /// <summary>§5 şemasının zorunlu sütunları (ek sütunlar yok sayılır).</summary>
        public static readonly string[] RequiredColumns =
        {
            "level", "bot", "preview", "seed", "won", "movesUsed", "movesLeft", "remainingUnits", "totalUnits",
            "minExtraMovesToWin", "remainingByExtra", "maxCascadeDepth", "boostersActivated",
            "maxCascadeDepthByExtra", "boostersActivatedByExtra"
        };

        private const char KeySeparator = '\u001f';

        private readonly List<string> levels = new List<string>();
        private readonly List<string> bots = new List<string>();
        private readonly List<int> previews = new List<int>();
        private readonly Dictionary<string, SimRecord[]> groups = new Dictionary<string, SimRecord[]>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> continueMoves = new Dictionary<string, int>(StringComparer.Ordinal);
        private int count;

        private RecordTable()
        {
        }

        /// <summary>Seviyeler dosyadaki ilk görünme sırasıyla (= oyuncunun oynadığı sıra).</summary>
        public IReadOnlyList<string> Levels => levels;

        /// <summary>Bot adları ilk görünme sırasıyla.</summary>
        public IReadOnlyList<string> Bots => bots;

        public IReadOnlyList<int> Previews => previews;

        public int Count => count;

        /// <summary>Seviyenin <c>continue</c> değeri N (kayıtlardaki E_max - MaxExtraMoves); seviye yoksa istisna.</summary>
        public int ContinueMoves(string level)
        {
            int value;
            if (!continueMoves.TryGetValue(level, out value)) throw new ArgumentException("bilinmeyen seviye: " + level, nameof(level));
            return value;
        }

        /// <summary>Bot adı büyük-küçük harf duyarsız (Ordinal) eşleşir. Grup yoksa boş dizi.</summary>
        public SimRecord[] Records(string level, string bot, int preview)
        {
            string canonicalBot = CanonicalBot(bot);
            SimRecord[] found;
            if (canonicalBot != null && groups.TryGetValue(Key(level, canonicalBot, preview), out found)) return found;
            return new SimRecord[0];
        }

        /// <summary>Kayıtlardaki bot adını (kayıttaki yazımıyla) döndürür; yoksa null.</summary>
        public string CanonicalBot(string bot)
        {
            for (int i = 0; i < bots.Count; i++)
            {
                if (string.Equals(bots[i], bot, StringComparison.OrdinalIgnoreCase)) return bots[i];
            }

            return null;
        }

        /// <summary>CSV metnini okur. Hatalar satır numaralı <see cref="FormatException"/>.</summary>
        public static RecordTable Parse(string csv)
        {
            if (csv == null) throw new ArgumentNullException(nameof(csv));
            if (csv.Length > 0 && csv[0] == '﻿') csv = csv.Substring(1);
            string[] lines = csv.Split('\n');
            int headerLine = -1;
            string[] header = null;
            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].TrimEnd('\r');
                if (trimmed.Length == 0 || IsComment(trimmed)) continue;
                header = trimmed.Split(',');
                headerLine = i;
                break;
            }

            if (header == null) throw new FormatException("satır 1: CSV boş (başlık yok)");
            for (int i = 0; i < header.Length; i++) header[i] = header[i].Trim();

            int[] column = new int[RequiredColumns.Length];
            for (int c = 0; c < RequiredColumns.Length; c++)
            {
                column[c] = -1;
                for (int h = 0; h < header.Length; h++)
                {
                    if (string.Equals(header[h], RequiredColumns[c], StringComparison.Ordinal))
                    {
                        column[c] = h;
                        break;
                    }
                }

                if (column[c] < 0) throw new FormatException("satır " + (headerLine + 1).ToString(CultureInfo.InvariantCulture) + ": zorunlu sütun yok: " + RequiredColumns[c]);
            }

            List<SimRecord> records = new List<SimRecord>();
            for (int i = headerLine + 1; i < lines.Length; i++)
            {
                string text = lines[i].TrimEnd('\r');
                if (text.Trim().Length == 0 || IsComment(text)) continue;
                int lineNo = i + 1;
                string[] f = text.Split(',');
                if (f.Length != header.Length)
                    throw new FormatException("satır " + lineNo.ToString(CultureInfo.InvariantCulture) + ": " + f.Length.ToString(CultureInfo.InvariantCulture) + " alan var, başlıkta " + header.Length.ToString(CultureInfo.InvariantCulture));
                if (text.IndexOf('"') >= 0) throw new FormatException("satır " + lineNo.ToString(CultureInfo.InvariantCulture) + ": tırnaklı alan desteklenmez");

                string level = f[column[0]].Trim();
                string bot = f[column[1]].Trim();
                int preview = ParseInt(f[column[2]], lineNo, "preview");
                long seed = ParseLong(f[column[3]], lineNo, "seed");
                bool won = ParseBool(f[column[4]], lineNo, "won");
                int movesUsed = ParseInt(f[column[5]], lineNo, "movesUsed");
                int movesLeft = ParseInt(f[column[6]], lineNo, "movesLeft");
                int remainingUnits = ParseInt(f[column[7]], lineNo, "remainingUnits");
                int totalUnits = ParseInt(f[column[8]], lineNo, "totalUnits");
                int minExtra = ParseInt(f[column[9]], lineNo, "minExtraMovesToWin");
                int[] remainingByExtra = ParseList(f[column[10]], lineNo, "remainingByExtra");
                int maxDepth = ParseInt(f[column[11]], lineNo, "maxCascadeDepth");
                int boosters = ParseInt(f[column[12]], lineNo, "boostersActivated");
                int[] depthByExtra = ParseList(f[column[13]], lineNo, "maxCascadeDepthByExtra");
                int[] boostersByExtra = ParseList(f[column[14]], lineNo, "boostersActivatedByExtra");
                records.Add(new SimRecord(lineNo, level, bot, preview, seed, won, movesUsed, movesLeft, remainingUnits, totalUnits,
                    minExtra, remainingByExtra, maxDepth, boosters, depthByExtra, boostersByExtra));
            }

            return FromRecords(records);
        }

        /// <summary>Kayıt listesinden tablo kurar (tutarlılık: bir seviyenin tüm kayıtlarında aynı E_max).</summary>
        public static RecordTable FromRecords(IEnumerable<SimRecord> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            RecordTable table = new RecordTable();
            Dictionary<string, List<SimRecord>> building = new Dictionary<string, List<SimRecord>>(StringComparer.Ordinal);
            List<string> keyOrder = new List<string>();
            foreach (SimRecord r in source)
            {
                if (r == null) throw new ArgumentException("null kayıt");
                if (!table.levels.Contains(r.Level)) table.levels.Add(r.Level);
                if (table.CanonicalBot(r.Bot) == null) table.bots.Add(r.Bot);
                if (!table.previews.Contains(r.Preview)) table.previews.Add(r.Preview);
                int known;
                if (table.continueMoves.TryGetValue(r.Level, out known))
                {
                    if (known != r.ContinueMoves)
                        throw new FormatException((r.Line > 0 ? "satır " + r.Line.ToString(CultureInfo.InvariantCulture) + ": " : "kayıt: ")
                            + "seviye " + r.Level + " için E_max tutarsız (devam değeri N " + known.ToString(CultureInfo.InvariantCulture)
                            + " iken bu kayıtta " + r.ContinueMoves.ToString(CultureInfo.InvariantCulture) + ")");
                }
                else
                {
                    table.continueMoves[r.Level] = r.ContinueMoves;
                }

                string key = Key(r.Level, table.CanonicalBot(r.Bot), r.Preview);
                List<SimRecord> list;
                if (!building.TryGetValue(key, out list))
                {
                    list = new List<SimRecord>();
                    building[key] = list;
                    keyOrder.Add(key);
                }

                list.Add(r);
                table.count++;
            }

            for (int i = 0; i < keyOrder.Count; i++)
            {
                // OrderBy kararlıdır: aynı tohumlu kayıtlar dosya sırasını korur.
                table.groups[keyOrder[i]] = building[keyOrder[i]].OrderBy(x => x.Seed).ToArray();
            }

            return table;
        }

        /// <summary>Taban (e = 0, politikasız) kazanma oranı; grup boşsa NaN.</summary>
        public double BaseWinRate(string level, string bot, int preview)
        {
            SimRecord[] group = Records(level, bot, preview);
            if (group.Length == 0) return double.NaN;
            int wins = 0;
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i].Won) wins++;
            }

            return wins / (double)group.Length;
        }

        /// <summary>Yorum satırı: ilk boşluk olmayan karakter '#'.</summary>
        public static bool IsComment(string line)
        {
            return line.TrimStart().StartsWith("#", StringComparison.Ordinal);
        }

        private static string Key(string level, string canonicalBot, int preview)
        {
            return level + KeySeparator + canonicalBot + KeySeparator + preview.ToString(CultureInfo.InvariantCulture);
        }

        private static int ParseInt(string text, int line, string name)
        {
            int value;
            if (!int.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                throw new FormatException("satır " + line.ToString(CultureInfo.InvariantCulture) + ": " + name + " tamsayı değil: '" + text + "'");
            return value;
        }

        private static long ParseLong(string text, int line, string name)
        {
            long value;
            if (!long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                throw new FormatException("satır " + line.ToString(CultureInfo.InvariantCulture) + ": " + name + " tamsayı değil: '" + text + "'");
            return value;
        }

        /// <summary>won: 1/0 ya da true/false (büyük-küçük harf duyarsız; paket (b) yazımı şemada belirtilmedi).</summary>
        private static bool ParseBool(string text, int line, string name)
        {
            string t = text.Trim().ToLowerInvariant();
            if (t == "1" || t == "true") return true;
            if (t == "0" || t == "false") return false;
            throw new FormatException("satır " + line.ToString(CultureInfo.InvariantCulture) + ": " + name + " 0/1 ya da true/false olmalı: '" + text + "'");
        }

        private static int[] ParseList(string text, int line, string name)
        {
            string[] parts = text.Trim().Split(';');
            int[] values = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) values[i] = ParseInt(parts[i], line, name);
            return values;
        }
    }
}
