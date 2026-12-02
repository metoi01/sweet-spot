using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SweetSpot.Sim.Runner;

namespace SweetSpot.Sim.Report
{
    /// <summary>
    /// <see cref="CsvReportWriter"/> çıktısını (ham kayıt, §5 şeması) <see cref="GameRecord"/> listesine geri okur. Böylece özet,
    /// oyun koşturmadan mevcut <c>records.csv</c>'den yeniden üretilebilir. Başlık satırı sözleşmedeki sütunlarla birebir aynı olmalıdır.
    /// Hata mesajları "satır N: ..." ile başlar.
    /// </summary>
    public static class CsvReportReader
    {
        public static List<GameRecord> Read(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            string[] lines = text.Split('\n');
            if (lines.Length == 0 || !string.Equals(lines[0], CsvReportWriter.Header, StringComparison.Ordinal))
                throw new InvalidDataException("satır 1: başlık sözleşmedeki sütunlarla aynı değil");

            List<GameRecord> records = new List<GameRecord>(Math.Max(0, lines.Length - 1));
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) continue;
                int lineNo = i + 1;
                try
                {
                    records.Add(ParseRow(lines[i], lineNo));
                }
                catch (InvalidDataException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new InvalidDataException("satır " + lineNo.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message, ex);
                }
            }

            return records;
        }

        private static GameRecord ParseRow(string line, int lineNo)
        {
            List<string> f = SplitFields(line);
            if (f.Count != CsvReportWriter.Columns.Count)
                throw new InvalidDataException("satır " + lineNo.ToString(CultureInfo.InvariantCulture) + ": " + f.Count.ToString(CultureInfo.InvariantCulture)
                    + " alan var, " + CsvReportWriter.Columns.Count.ToString(CultureInfo.InvariantCulture) + " bekleniyordu");
            string won = f[4];
            if (!string.Equals(won, "1", StringComparison.Ordinal) && !string.Equals(won, "0", StringComparison.Ordinal))
                throw new InvalidDataException("satır " + lineNo.ToString(CultureInfo.InvariantCulture) + ": 'won' 1 ya da 0 olmalı: '" + won + "'");
            return new GameRecord(f[0], f[1], Int(f[2]), Long(f[3]), string.Equals(won, "1", StringComparison.Ordinal), Int(f[5]), Int(f[6]), Int(f[7]), Int(f[8]),
                Int(f[9]), IntList(f[10]), Int(f[11]), Int(f[12]), IntList(f[13]), IntList(f[14]));
        }

        private static int Int(string value)
        {
            return int.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        private static long Long(string value)
        {
            return long.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }

        private static int[] IntList(string value)
        {
            string[] parts = value.Split(';');
            int[] result = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) result[i] = Int(parts[i]);
            return result;
        }

        // RFC 4180: çift tırnaklı alanlarda virgül ve "" kaçışı.
        private static List<string> SplitFields(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else if (c == '"')
                {
                    quoted = true;
                }
                else if (c == ',')
                {
                    fields.Add(current.ToString());
                    current.Length = 0;
                }
                else
                {
                    current.Append(c);
                }
            }

            fields.Add(current.ToString());
            return fields;
        }
    }
}
