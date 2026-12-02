using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Tests.Support;
using SweetSpot.SimEditor;

namespace SweetSpot.Sim.Tests.Cli
{
    [TestFixture]
    public sealed class SimCliTests
    {
        private string root;
        private List<string> log;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "sweetspot-sim-cli-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "levels"));
            File.WriteAllText(Path.Combine(root, "levels", "01.level.txt"), SimFixtures.SyntheticOne);
            File.WriteAllText(Path.Combine(root, "levels", "02.level.txt"), SimFixtures.SyntheticTwo);
            File.WriteAllText(Path.Combine(root, "sim.cfg"), "levels: levels\nout: out\nbots: random, greedy\npreviews: 0, 2\nseeds: 3\n");
            log = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private int Run(params string[] args)
        {
            return SimCli.Execute(args, root, line => log.Add(line));
        }

        [Test]
        public void ProducesTheCsvAndTheMarkdownFromAConfigFile()
        {
            int code = Run("-simConfig", "sim.cfg");
            Assert.AreEqual(SimCli.ExitOk, code, string.Join("\n", log));
            string csvPath = Path.Combine(root, "out", SimCli.RecordsFileName);
            string mdPath = Path.Combine(root, "out", SimCli.SummaryFileName);
            Assert.IsTrue(File.Exists(csvPath));
            Assert.IsTrue(File.Exists(mdPath));
            string[] lines = File.ReadAllText(csvPath).Split('\n');
            Assert.AreEqual(CsvReportWriter.Header, lines[0]);
            Assert.AreEqual(1 + 2 * 2 * 2 * 3 + 1, lines.Length, "başlık + 24 oyun + sondaki boş parça");
            Assert.IsTrue(File.ReadAllText(mdPath).StartsWith(MarkdownReportWriter.Disclaimer, StringComparison.Ordinal));
            Assert.IsTrue(log.Exists(l => l.StartsWith("SIM-BASLA", StringComparison.Ordinal)));
            Assert.IsTrue(log.Exists(l => l.StartsWith("SIM-BITTI", StringComparison.Ordinal)));
        }

        [Test]
        public void OutputsAreUtf8WithoutBomAndUnixLineEndings()
        {
            Run("-simConfig", "sim.cfg");
            foreach (string name in new[] { SimCli.RecordsFileName, SimCli.SummaryFileName })
            {
                byte[] bytes = File.ReadAllBytes(Path.Combine(root, "out", name));
                Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, name + ": BOM yok");
                Assert.AreEqual(-1, Array.IndexOf(bytes, (byte)'\r'), name + ": CR yok");
            }
        }

        [Test]
        public void TwoRunsGiveByteIdenticalFilesAlsoUnderTurkishAndHostileCultures()
        {
            Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", "sim.cfg", "-simOut", "run-a"));
            Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", "sim.cfg", "-simOut", "run-b"));
            AssertSameBytes("run-a", "run-b");

            int index = 0;
            foreach (CultureInfo culture in new[] { new CultureInfo("tr-TR"), CultureScope.Hostile() })
            {
                string name = "run-culture-" + (index++).ToString(CultureInfo.InvariantCulture);
                using (new CultureScope(culture))
                {
                    Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", "sim.cfg", "-simOut", name));
                }

                AssertSameBytes("run-a", name);
            }
        }

        private void AssertSameBytes(string firstDir, string secondDir)
        {
            foreach (string file in new[] { SimCli.RecordsFileName, SimCli.SummaryFileName })
            {
                byte[] a = File.ReadAllBytes(Path.Combine(root, firstDir, file));
                byte[] b = File.ReadAllBytes(Path.Combine(root, secondDir, file));
                CollectionAssert.AreEqual(a, b, file + " " + firstDir + " ≠ " + secondDir);
            }
        }

        [Test]
        public void CommandLineLevelsAndOutOverrideTheConfig()
        {
            File.WriteAllText(Path.Combine(root, "other.cfg"), "levels: yok-boyle-bir-klasor\nout: yanlis\nseeds: 2\nbots: random\npreviews: 0\n");
            int code = Run("-simConfig", "other.cfg", "-simLevels", "levels", "-simOut", "elle");
            Assert.AreEqual(SimCli.ExitOk, code, string.Join("\n", log));
            Assert.IsTrue(File.Exists(Path.Combine(root, "elle", SimCli.RecordsFileName)));
            Assert.IsFalse(Directory.Exists(Path.Combine(root, "yanlis")));
            Assert.AreEqual(1 + 2 * 1 * 1 * 2 + 1, File.ReadAllText(Path.Combine(root, "elle", SimCli.RecordsFileName)).Split('\n').Length);
        }

        [Test]
        public void WithoutAnOutputDirectoryItWritesUnderTestResultsSim()
        {
            File.WriteAllText(Path.Combine(root, "noout.cfg"), "levels: levels\nseeds: 1\nbots: random\npreviews: 0\n");
            Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", "noout.cfg"));
            Assert.IsTrue(File.Exists(Path.Combine(root, "TestResults", "sim", SimCli.RecordsFileName)));
        }

        [Test]
        public void AbsolutePathsAreUsedAsIs()
        {
            string absoluteOut = Path.Combine(root, "abs-out");
            Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", Path.Combine(root, "sim.cfg"), "-simLevels", Path.Combine(root, "levels"), "-simOut", absoluteOut));
            Assert.IsTrue(File.Exists(Path.Combine(absoluteOut, SimCli.RecordsFileName)));
        }

        [Test]
        public void FailuresReturnExitCodeOneAndLogTheCause()
        {
            Assert.AreEqual(SimCli.ExitFailure, Run());
            StringAssert.Contains("SIM-HATA", log[log.Count - 1]);
            StringAssert.Contains("-simConfig", log[log.Count - 1]);

            Assert.AreEqual(SimCli.ExitFailure, Run("-simConfig", "yok.cfg"));
            StringAssert.Contains("yapılandırma dosyası yok", log[log.Count - 1]);

            File.WriteAllText(Path.Combine(root, "bad.cfg"), "levels: levels\nzzz: 1\n");
            Assert.AreEqual(SimCli.ExitFailure, Run("-simConfig", "bad.cfg"));
            StringAssert.Contains("bilinmeyen anahtar", log[log.Count - 1]);

            File.WriteAllText(Path.Combine(root, "nolevels.cfg"), "seeds: 1\n");
            Assert.AreEqual(SimCli.ExitFailure, Run("-simConfig", "nolevels.cfg"));
            StringAssert.Contains("seviye klasörü verilmedi", log[log.Count - 1]);

            File.WriteAllText(Path.Combine(root, "missing.cfg"), "levels: olmayan\nseeds: 1\n");
            Assert.AreEqual(SimCli.ExitFailure, Run("-simConfig", "missing.cfg"));
            StringAssert.Contains("seviye klasörü yok", log[log.Count - 1]);
        }

        [Test]
        public void ReportOnlyRegeneratesTheSameSummaryFromTheCsvWithoutTouchingIt()
        {
            Assert.AreEqual(SimCli.ExitOk, Run("-simConfig", "sim.cfg"));
            string csvPath = Path.Combine(root, "out", SimCli.RecordsFileName);
            string summaryPath = Path.Combine(root, "out", SimCli.SummaryFileName);
            byte[] csvBefore = File.ReadAllBytes(csvPath);
            byte[] summaryBefore = File.ReadAllBytes(summaryPath);

            // Başka klasöre: oyun koşulmaz, özet bayt düzeyinde aynıdır (seviye klasörü verildiği için niyet bilgisi de aynı).
            Assert.AreEqual(SimCli.ExitOk, Run("-simReport", csvPath, "-simLevels", "levels", "-simOut", "report-a"));
            CollectionAssert.AreEqual(summaryBefore, File.ReadAllBytes(Path.Combine(root, "report-a", SimCli.SummaryFileName)));
            Assert.IsFalse(File.Exists(Path.Combine(root, "report-a", SimCli.RecordsFileName)), "rapor yolu records.csv yazmaz");
            Assert.IsTrue(log.Exists(l => l.StartsWith("SIM-RAPOR-BITTI", StringComparison.Ordinal)));

            // -simOut verilmezse CSV'nin klasörüne yazar; records.csv değişmez, summary.md aynı baytlar.
            File.Delete(summaryPath);
            Assert.AreEqual(SimCli.ExitOk, Run("-simReport", csvPath, "-simLevels", "levels"));
            CollectionAssert.AreEqual(csvBefore, File.ReadAllBytes(csvPath));
            CollectionAssert.AreEqual(summaryBefore, File.ReadAllBytes(summaryPath));

            // Seviye klasörü verilmezse niyet bilgisi yoktur; S3 bunu söyler.
            Assert.AreEqual(SimCli.ExitOk, Run("-simReport", csvPath, "-simOut", "report-b"));
            StringAssert.Contains("Niyet (tier) bilgisi verilmedi", File.ReadAllText(Path.Combine(root, "report-b", SimCli.SummaryFileName)));
        }

        [Test]
        public void ReportOnlyFailsOnMissingOrBrokenCsv()
        {
            Assert.AreEqual(SimCli.ExitFailure, Run("-simReport", "yok.csv"));
            StringAssert.Contains("ham kayıt dosyası yok", log[log.Count - 1]);
            File.WriteAllText(Path.Combine(root, "bozuk.csv"), "level,bot\n");
            Assert.AreEqual(SimCli.ExitFailure, Run("-simReport", "bozuk.csv"));
            StringAssert.Contains("satır 1", log[log.Count - 1]);
        }

        [Test]
        public void FailureLeavesNoOutputBehind()
        {
            File.WriteAllText(Path.Combine(root, "levels", "03.level.txt"), "id: bozuk\n");
            Assert.AreEqual(SimCli.ExitFailure, Run("-simConfig", "sim.cfg"));
            Assert.IsFalse(File.Exists(Path.Combine(root, "out", SimCli.RecordsFileName)));
        }
    }
}
