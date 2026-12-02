using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using SweetSpot.Core.Rescue;
using UnityEngine;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>
    /// A3: MVP kohort koşusunun küçük ölçekli düzenek denemesi. Kayıtlar SENTETİK fikstürdür (gerçek Sim çıktısı değildir);
    /// buradaki sayılar sonuç değildir. Koşu aynı tohumla iki kez yapılır ve çıktı dosyaları bayt düzeyinde karşılaştırılır;
    /// süre ve hız TestResults/cohort-mvp-fixture/timing.txt'ye yazılır (git'e girmez).
    /// </summary>
    public sealed class CohortMvpFixtureRunTests
    {
        private static string OutDir()
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(project, "TestResults", "cohort-mvp-fixture");
        }

        private static readonly string[] FileNames =
        {
            "cohort-report.md", "cohort-sweep.csv", "cohort-breakpoints.csv", "cohort-heatmap.csv", "cohort-matrix.csv", "cohort-survival.csv"
        };

        private static void WriteAll(CohortStudy s, string dir)
        {
            Directory.CreateDirectory(dir);
            string[] texts =
            {
                CohortReportWriter.Markdown(s), CohortReportWriter.SweepCsv(s), CohortReportWriter.BreakpointsCsv(s),
                CohortReportWriter.HeatMapCsv(s), CohortReportWriter.MatrixCsv(s), CohortReportWriter.SurvivalCsv(s)
            };
            for (int i = 0; i < FileNames.Length; i++) File.WriteAllBytes(Path.Combine(dir, FileNames[i]), CohortReportWriter.Utf8(texts[i]));
        }

        [Test]
        public void MvpRun_OnSyntheticRecords_TwiceWithSameSeed_ProducesByteIdenticalFiles_AndMeasuresSpeed()
        {
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(5, 60, 3));
            CohortScale scale = new CohortScale(300, 30, 3, 5, 20261129UL, 2);
            IRescuePolicy[] policies = SensitivitySweep.MvpPolicies();

            Stopwatch w1 = Stopwatch.StartNew();
            CohortStudy first = SensitivitySweep.RunMvp(table, scale, policies);
            first.RecordSource = "SENTETİK fikstür (TestRecords.SyntheticCsv; gerçek Sim çıktısı değildir)";
            w1.Stop();
            Stopwatch w2 = Stopwatch.StartNew();
            CohortStudy second = SensitivitySweep.RunMvp(table, scale, SensitivitySweep.MvpPolicies());
            second.RecordSource = first.RecordSource;
            w2.Stop();

            string dir = OutDir();
            WriteAll(first, Path.Combine(dir, "run1"));
            WriteAll(second, Path.Combine(dir, "run2"));
            for (int i = 0; i < FileNames.Length; i++)
            {
                byte[] a = File.ReadAllBytes(Path.Combine(dir, "run1", FileNames[i]));
                byte[] b = File.ReadAllBytes(Path.Combine(dir, "run2", FileNames[i]));
                Assert.Greater(a.Length, 100, FileNames[i]);
                CollectionAssert.AreEqual(a, b, FileNames[i] + " iki koşuda bayt düzeyinde aynı olmalı");
            }

            Assert.AreEqual(first.TotalAttempts, second.TotalAttempts);
            string report = File.ReadAllText(Path.Combine(dir, "run1", "cohort-report.md"), Encoding.UTF8);
            StringAssert.Contains("Simüle edilmiştir; gerçek oyuncu verisi değildir.", report);
            StringAssert.StartsWith(CohortReportWriter.TableNote + "\n\n" + CohortReportWriter.SyntheticBanner, report, "sentetik kayıtla koşuda şerit, simüle notundan hemen sonra");

            // Hız: tam ölçekli (1000 oyuncu x 30 gün) tek koşu, üç politika, ısınma sonrası.
            CohortModel model = new CohortModel(table, 2);
            CohortParams p = CohortParams.Default();
            model.Run(p, CohortParams.MidProfile, new NoRescuePolicy(), 1000, 30, 1UL);
            IRescuePolicy[] timed = { new NoRescuePolicy(), new FrustrationGatedPolicy(), new RewardedAdRescuePolicy() };
            StringBuilder sb = new StringBuilder();
            sb.Append("Sentetik kayit, duzenek denemesi; sonuc degildir.\n");
            sb.Append("kucuk calisma (300 oyuncu x 30 gun, 3 tekrar, 5 nokta, 5 politika): kosu 1 = ")
              .Append(w1.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture)).Append(" s, kosu 2 = ")
              .Append(w2.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture)).Append(" s; kosu sayisi = ")
              .Append(first.TotalRuns.ToString(CultureInfo.InvariantCulture)).Append(", deneme cekimi = ")
              .Append(first.TotalAttempts.ToString(CultureInfo.InvariantCulture)).Append('\n');
            double perRunSum = 0;
            double rateSum = 0;
            for (int i = 0; i < timed.Length; i++)
            {
                Stopwatch w = Stopwatch.StartNew();
                CohortResult r = model.Run(p, CohortParams.MidProfile, timed[i], 1000, 30, 2UL);
                w.Stop();
                double rate = r.Attempts / w.Elapsed.TotalSeconds;
                perRunSum += w.Elapsed.TotalSeconds;
                rateSum += rate;
                sb.Append("tam olcekli tek kosu (1000 x 30) ").Append(timed[i].Name).Append(": ")
                  .Append(w.Elapsed.TotalSeconds.ToString("F3", CultureInfo.InvariantCulture)).Append(" s, ")
                  .Append(r.Attempts.ToString(CultureInfo.InvariantCulture)).Append(" deneme, ")
                  .Append(rate.ToString("F0", CultureInfo.InvariantCulture)).Append(" deneme/s\n");
            }

            // MVP kosu sayisi (§10.2): (49 isi haritasi + 21 eksen + 3 senaryo noktasi) x politika x 5 tekrar;
            // 4 politikada 1460, FixedExtraMoves eklenince 5 politikada 1825.
            double meanRun = perRunSum / timed.Length;
            int mvpRuns = 73 * SensitivitySweep.MvpPolicies().Length * 5;
            sb.Append("TAHMIN (olculmus ortalama tek kosu x ").Append(mvpRuns.ToString(CultureInfo.InvariantCulture))
              .Append(" kosu; sentetik kayit, ayrilma mekanigi dahil): ")
              .Append((meanRun * mvpRuns).ToString("F0", CultureInfo.InvariantCulture)).Append(" s; ortalama hiz ")
              .Append((rateSum / timed.Length).ToString("F0", CultureInfo.InvariantCulture)).Append(" deneme/s\n");
            File.WriteAllText(Path.Combine(dir, "timing.txt"), sb.ToString(), new UTF8Encoding(false));
            Assert.Greater(rateSum, 0.0);
        }

        /// <summary>
        /// Tam ölçekli MVP (CohortScale.Mvp: 1000 oyuncu x 30 gün, 7 nokta, 5 tekrar; MvpPolicies) 40 000 satırlık SENTETİK
        /// kayıtla (10 seviye x 2 bot x 2 önizleme x 1000 tohum). İki koşu: biri InvariantCulture, biri tr-TR; çıktılar
        /// bayt düzeyinde karşılaştırılır. Süre ve bellek TestResults/cohort-mvp-full/timing.txt'ye yazılır. Sonuç değildir.
        /// Uzun sürdüğü için [Explicit]: yalnız adıyla seçilince koşar (MIN_TESTS'e sayılmaz).
        /// </summary>
        [Test, Explicit("tam ölçekli MVP koşusu; yalnız elle")]
        public void FullScaleMvp_OnSyntheticRecords_InvariantAndTurkish_ByteIdentical_Timed()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "TestResults", "cohort-mvp-full");
            string source = "SENTETİK fikstür (TestRecords.SyntheticCsv(10, 1000); 40 000 satır; gerçek Sim çıktısı değildir)";
            RecordTable table = RecordTable.Parse(TestRecords.SyntheticCsv(10, 1000));
            Assert.AreEqual(40000, table.Count);
            GC.Collect();
            long memoryBefore = GC.GetTotalMemory(true);

            Stopwatch w1 = Stopwatch.StartNew();
            CohortStudy first = SensitivitySweep.RunMvp(table, CohortScale.Mvp, SensitivitySweep.MvpPolicies());
            first.RecordSource = source;
            WriteAll(first, Path.Combine(dir, "run1-invariant"));
            w1.Stop();
            long memoryAfterFirst = GC.GetTotalMemory(false);
            first = null;
            GC.Collect();
            long memoryAfterCollect = GC.GetTotalMemory(true);

            Stopwatch w2;
            CohortStudy second;
            using (new CultureScope("tr-TR"))
            {
                w2 = Stopwatch.StartNew();
                second = SensitivitySweep.RunMvp(table, CohortScale.Mvp, SensitivitySweep.MvpPolicies());
                second.RecordSource = source;
                WriteAll(second, Path.Combine(dir, "run2-tr-TR"));
                w2.Stop();
            }

            for (int i = 0; i < FileNames.Length; i++)
            {
                byte[] a = File.ReadAllBytes(Path.Combine(dir, "run1-invariant", FileNames[i]));
                byte[] b = File.ReadAllBytes(Path.Combine(dir, "run2-tr-TR", FileNames[i]));
                CollectionAssert.AreEqual(a, b, FileNames[i] + " invariant ve tr-TR koşularında bayt düzeyinde aynı olmalı");
            }

            CultureInfo inv = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.Append("Sentetik kayit (40 000 satir), duzenek denemesi; sonuc degildir.\n");
            sb.Append("kosu sayisi = ").Append(second.TotalRuns.ToString(inv)).Append(", deneme cekimi = ").Append(second.TotalAttempts.ToString(inv)).Append('\n');
            sb.Append("kosu 1 (InvariantCulture, cikti yazimi dahil) = ").Append(w1.Elapsed.TotalSeconds.ToString("F2", inv)).Append(" s\n");
            sb.Append("kosu 2 (tr-TR, cikti yazimi dahil) = ").Append(w2.Elapsed.TotalSeconds.ToString("F2", inv)).Append(" s\n");
            sb.Append("yonetilen bellek (MB): once = ").Append((memoryBefore / 1048576.0).ToString("F1", inv))
              .Append(", kosu 1 sonrasi = ").Append((memoryAfterFirst / 1048576.0).ToString("F1", inv))
              .Append(", toplama sonrasi = ").Append((memoryAfterCollect / 1048576.0).ToString("F1", inv))
              .Append(", kosu 2 sonrasi = ").Append((GC.GetTotalMemory(false) / 1048576.0).ToString("F1", inv)).Append('\n');
            File.WriteAllText(Path.Combine(dir, "timing.txt"), sb.ToString(), new UTF8Encoding(false));

            string report = File.ReadAllText(Path.Combine(dir, "run1-invariant", "cohort-report.md"), Encoding.UTF8);
            StringAssert.StartsWith(CohortReportWriter.TableNote + "\n\n" + CohortReportWriter.SyntheticBanner, report);
            StringAssert.Contains("### 1.5 Günlük hayatta kalma eğrisi", report);
        }
    }
}
