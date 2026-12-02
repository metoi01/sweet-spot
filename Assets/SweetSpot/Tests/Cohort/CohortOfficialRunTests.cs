using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// RESMİ kohort koşusu: docs/results/records.csv (paket b'nin gerçek bot kayıtları) ile MVP yapılandırması
    /// (CohortScale.Mvp, SensitivitySweep.MvpPolicies). Aynı yapılandırma üç kez koşulur: Invariant, tr-TR, de-DE;
    /// çıktılar bayt düzeyinde karşılaştırılır, birinci koşunun çıktıları docs/results/cohort/ altına yazılır ve
    /// SHA256SUMS.txt üretilir. Süre TestResults/cohort-official/timing.txt'ye yazılır (git'e girmez, sürüm dosyası değildir).
    /// [Explicit]: yalnız adıyla seçilince koşar.
    /// </summary>
    public sealed class CohortOfficialRunTests
    {
        private static readonly string[] FileNames =
        {
            "cohort-report.md", "cohort-sweep.csv", "cohort-breakpoints.csv", "cohort-heatmap.csv", "cohort-matrix.csv", "cohort-survival.csv"
        };

        private static string[] Outputs(CohortStudy s)
        {
            return new[]
            {
                CohortReportWriter.Markdown(s), CohortReportWriter.SweepCsv(s), CohortReportWriter.BreakpointsCsv(s),
                CohortReportWriter.HeatMapCsv(s), CohortReportWriter.MatrixCsv(s), CohortReportWriter.SurvivalCsv(s)
            };
        }

        private static string Sha256(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static CohortStudy Run(RecordTable table, string source, bool ownerCriterion, string dir)
        {
            CohortStudy s = SensitivitySweep.RunMvp(table, CohortScale.Mvp, SensitivitySweep.MvpPolicies());
            s.RecordSource = source;
            s.OwnerCriterionPresent = ownerCriterion;
            Directory.CreateDirectory(dir);
            string[] texts = Outputs(s);
            for (int i = 0; i < FileNames.Length; i++) File.WriteAllBytes(Path.Combine(dir, FileNames[i]), CohortReportWriter.Utf8(texts[i]));
            return s;
        }

        [Test, Explicit("resmi kohort koşusu; yalnız elle")]
        public void OfficialCohortRun_RealRecords_InvariantAndTurkish_ByteIdentical()
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            byte[] raw = File.ReadAllBytes(Path.Combine(project, "docs", "results", "records.csv"));
            string recordsSha = Sha256(raw);
            RecordTable table = RecordTable.Parse(new UTF8Encoding(false).GetString(raw));
            bool owner = File.Exists(Path.Combine(project, "docs", "owner-failure-criterion.md"));
            CultureInfo inv = CultureInfo.InvariantCulture;
            string source = "docs/results/records.csv (paket b resmi bot koşusu; " + table.Count.ToString(inv) + " satır; sha256 " + recordsSha + ")";
            string work = Path.Combine(project, "TestResults", "cohort-official");

            // Üç koşu, üç ayrı kültür: gerçek InvariantCulture (CultureScope("")), tr-TR ve de-DE (ikisi de ondalık virgül; de-DE binlik nokta).
            Stopwatch w1, w2, w3;
            CohortStudy first;
            using (new CultureScope(""))
            {
                Assert.AreEqual(string.Empty, CultureInfo.CurrentCulture.Name, "ön koşul: InvariantCulture");
                w1 = Stopwatch.StartNew();
                first = Run(table, source, owner, Path.Combine(work, "run1-invariant"));
                w1.Stop();
            }

            using (new CultureScope("tr-TR"))
            {
                w2 = Stopwatch.StartNew();
                Run(table, source, owner, Path.Combine(work, "run2-tr-TR"));
                w2.Stop();
            }

            using (new CultureScope("de-DE"))
            {
                Assert.AreEqual("de-DE", CultureInfo.CurrentCulture.Name, "ön koşul: de-DE");
                Assert.AreEqual("1.234,5", 1234.5.ToString("N1"), "ön koşul: de-DE sayı biçimi");
                w3 = Stopwatch.StartNew();
                Run(table, source, owner, Path.Combine(work, "run3-de-DE"));
                w3.Stop();
            }

            string outDir = Path.Combine(project, "docs", "results", "cohort");
            Directory.CreateDirectory(outDir);
            StringBuilder sums = new StringBuilder();
            sums.Append(CohortReportWriter.CsvComment).Append('\n');
            long total = 0;
            for (int i = 0; i < FileNames.Length; i++)
            {
                byte[] a = File.ReadAllBytes(Path.Combine(work, "run1-invariant", FileNames[i]));
                byte[] b = File.ReadAllBytes(Path.Combine(work, "run2-tr-TR", FileNames[i]));
                byte[] c = File.ReadAllBytes(Path.Combine(work, "run3-de-DE", FileNames[i]));
                CollectionAssert.AreEqual(a, b, FileNames[i] + " invariant ve tr-TR koşularında bayt düzeyinde aynı olmalı");
                CollectionAssert.AreEqual(a, c, FileNames[i] + " invariant ve de-DE koşularında bayt düzeyinde aynı olmalı");
                StringAssert.StartsWith(i == 0 ? CohortReportWriter.TableNote : CohortReportWriter.CsvComment, Encoding.UTF8.GetString(a), FileNames[i]);
                File.WriteAllBytes(Path.Combine(outDir, FileNames[i]), a);
                sums.Append(Sha256(a)).Append("  ").Append(FileNames[i]).Append('\n');
                total += a.Length;
            }

            File.WriteAllBytes(Path.Combine(outDir, "SHA256SUMS.txt"), CohortReportWriter.Utf8(sums.ToString()));
            Assert.Less(total, 12L * 1024 * 1024, "çıktıların toplamı 12 MB altında olmalı");

            StringBuilder t = new StringBuilder();
            t.Append("kayit satiri = ").Append(table.Count.ToString(inv)).Append(", records.csv sha256 = ").Append(recordsSha).Append('\n');
            t.Append("kosu sayisi = ").Append(first.TotalRuns.ToString(inv)).Append(", deneme cekimi = ").Append(first.TotalAttempts.ToString(inv)).Append('\n');
            t.Append("kosu 1 (InvariantCulture, yazim dahil) = ").Append(w1.Elapsed.TotalSeconds.ToString("F2", inv)).Append(" s\n");
            t.Append("kosu 2 (tr-TR, yazim dahil) = ").Append(w2.Elapsed.TotalSeconds.ToString("F2", inv)).Append(" s\n");
            t.Append("kosu 3 (de-DE, yazim dahil) = ").Append(w3.Elapsed.TotalSeconds.ToString("F2", inv)).Append(" s\n");
            t.Append("uc kosunun 6 dosyasi bayt duzeyinde ayni\n");
            t.Append("cikti toplami = ").Append(total.ToString(inv)).Append(" bayt\n");
            File.WriteAllText(Path.Combine(work, "timing.txt"), t.ToString(), new UTF8Encoding(false));
        }
    }
}
