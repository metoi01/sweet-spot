using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Runner;
using UnityEditor;

namespace SweetSpot.SimEditor
{
    /// <summary>
    /// Batchmode giriş noktası:
    /// <c>Unity.exe -batchmode -nographics -projectPath &lt;yol&gt; -executeMethod SweetSpot.SimEditor.SimCli.Run -quit
    /// -logFile &lt;log&gt; -simConfig &lt;yol&gt; [-simLevels &lt;klasör&gt;] [-simOut &lt;klasör&gt;]</c>.
    /// Yapılandırma dosyası <see cref="ExperimentConfig"/> biçimindedir. <c>-simLevels</c> ve <c>-simOut</c>, dosyadaki
    /// <c>levels</c> ve <c>out</c> değerlerini geçersiz kılar. Göreli yollar proje klasörüne göre çözülür.
    /// Çıktılar: <c>records.csv</c> (ham kayıt, §5 şeması) ve <c>summary.md</c> (özet). Hata olursa çıkış kodu 1.
    /// Yalnız rapor: <c>-simReport &lt;records.csv&gt; [-simLevels &lt;klasör&gt;] [-simOut &lt;klasör&gt;]</c> oyun koşturmadan mevcut ham kayıttan
    /// <c>summary.md</c> üretir (<c>-simLevels</c> verilirse seviye niyetleri S3 için kullanılır; <c>-simOut</c> yoksa CSV klasörü).
    /// </summary>
    public static class SimCli
    {
        public const string RecordsFileName = "records.csv";
        public const string SummaryFileName = "summary.md";
        public const string DefaultOutputDirectory = "TestResults/sim";
        public const string ConfigArg = "-simConfig";
        public const string LevelsArg = "-simLevels";
        public const string OutArg = "-simOut";
        public const string ReportArg = "-simReport";

        public const int ExitOk = 0;
        public const int ExitFailure = 1;

        /// <summary>Unity'nin <c>-executeMethod</c> hedefi.</summary>
        public static void Run()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, ".."));
            int code = Execute(Environment.GetCommandLineArgs(), projectRoot, UnityEngine.Debug.Log);
            if (code != ExitOk) EditorApplication.Exit(code);
        }

        /// <summary>Testlenebilir çekirdek: çıkış kodunu döner (0 = başarılı). Özel durum dışarı sızmaz, günlüğe yazılır.</summary>
        public static int Execute(IReadOnlyList<string> args, string baseDirectory, Action<string> log)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            if (log == null) throw new ArgumentNullException(nameof(log));
            try
            {
                string reportFrom = ArgValue(args, ReportArg);
                if (reportFrom != null) return ExecuteReport(args, baseDirectory, reportFrom, log);

                string configPath = ArgValue(args, ConfigArg);
                if (configPath == null) throw new ArgumentException(ConfigArg + " <yapılandırma dosyası> verilmedi");
                configPath = Resolve(baseDirectory, configPath);
                if (!File.Exists(configPath)) throw new FileNotFoundException("yapılandırma dosyası yok: " + configPath);

                ExperimentConfig config = ExperimentConfig.Parse(File.ReadAllText(configPath, Encoding.UTF8));
                string levelsDir = ArgValue(args, LevelsArg) ?? config.LevelsDirectory;
                string outDir = ArgValue(args, OutArg) ?? config.OutputDirectory;
                if (string.IsNullOrEmpty(levelsDir)) throw new ArgumentException("seviye klasörü verilmedi (" + LevelsArg + " ya da yapılandırmada 'levels')");
                if (string.IsNullOrEmpty(outDir)) outDir = DefaultOutputDirectory;
                levelsDir = Resolve(baseDirectory, levelsDir);
                outDir = Resolve(baseDirectory, outDir);

                PieceRegistry pieces = DefaultPieces.CreateRegistry();
                MaskedOracle.RegisterUnknown(pieces);
                BoosterRecipeRegistry recipes = DefaultPieces.CreateRecipes();
                IReadOnlyList<LevelDefinition> levels = LevelFolderLoader.Load(levelsDir, pieces);

                int total = levels.Count * config.Bots.Count * config.Previews.Count * config.Seeds;
                log("SIM-BASLA: " + Int(levels.Count) + " seviye, " + Int(config.Bots.Count) + " bot, " + Int(config.Previews.Count)
                    + " önizleme, " + Int(config.Seeds) + " tohum = " + Int(total) + " oyun");

                Stopwatch watch = Stopwatch.StartNew();
                int nextReport = Math.Max(1, total / 10);
                int reportAt = nextReport;
                HeadlessRunner runner = new HeadlessRunner(pieces, recipes);
                List<GameRecord> records = runner.Run(config, levels, (done, all) =>
                {
                    if (done >= reportAt)
                    {
                        log("SIM-ILERLEME: " + Int(done) + "/" + Int(all) + ", " + Int((int)(watch.ElapsedMilliseconds / 1000)) + " sn");
                        reportAt += nextReport;
                    }
                });
                watch.Stop();

                Directory.CreateDirectory(outDir);
                WriteUtf8(Path.Combine(outDir, RecordsFileName), CsvReportWriter.Write(records));
                WriteUtf8(Path.Combine(outDir, SummaryFileName), MarkdownReportWriter.Write(records, LevelFolderLoader.TiersOf(levels)));

                double perGame = total == 0 ? 0.0 : watch.Elapsed.TotalMilliseconds / total;
                log("SIM-BITTI: " + Int(total) + " oyun, " + Int((int)(watch.ElapsedMilliseconds / 1000)) + " sn, oyun başına "
                    + perGame.ToString("F2", CultureInfo.InvariantCulture) + " ms; çıktı: " + outDir);
                return ExitOk;
            }
            catch (Exception ex)
            {
                log("SIM-HATA: " + ex.GetType().Name + ": " + ex.Message);
                return ExitFailure;
            }
        }

        // Yalnız rapor: oyun koşturmadan mevcut records.csv'den summary.md üretir (records.csv'ye dokunmaz).
        private static int ExecuteReport(IReadOnlyList<string> args, string baseDirectory, string reportFrom, Action<string> log)
        {
            string recordsPath = Resolve(baseDirectory, reportFrom);
            if (!File.Exists(recordsPath)) throw new FileNotFoundException("ham kayıt dosyası yok: " + recordsPath);
            string outDir = ArgValue(args, OutArg);
            outDir = string.IsNullOrEmpty(outDir) ? Path.GetDirectoryName(recordsPath) : Resolve(baseDirectory, outDir);

            IReadOnlyDictionary<string, SweetSpot.Core.Levels.LevelTier> tiers = null;
            string levelsDir = ArgValue(args, LevelsArg);
            if (!string.IsNullOrEmpty(levelsDir))
            {
                PieceRegistry pieces = DefaultPieces.CreateRegistry();
                MaskedOracle.RegisterUnknown(pieces);
                tiers = LevelFolderLoader.TiersOf(LevelFolderLoader.Load(Resolve(baseDirectory, levelsDir), pieces));
            }

            List<GameRecord> records = CsvReportReader.Read(File.ReadAllText(recordsPath, Encoding.UTF8));
            if (records.Count == 0) throw new InvalidDataException("ham kayıt dosyasında oyun yok: " + recordsPath);
            Directory.CreateDirectory(outDir);
            WriteUtf8(Path.Combine(outDir, SummaryFileName), MarkdownReportWriter.Write(records, tiers));
            log("SIM-RAPOR-BITTI: " + Int(records.Count) + " kayıttan " + SummaryFileName + " üretildi (oyun koşulmadı); çıktı: " + outDir);
            return ExitOk;
        }

        private static string ArgValue(IReadOnlyList<string> args, string name)
        {
            for (int i = 0; i < args.Count - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.Ordinal)) return args[i + 1];
            }

            return null;
        }

        private static string Resolve(string baseDirectory, string path)
        {
            return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(baseDirectory, path));
        }

        private static void WriteUtf8(string path, string text)
        {
            File.WriteAllBytes(path, new UTF8Encoding(false).GetBytes(text));
        }

        private static string Int(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
