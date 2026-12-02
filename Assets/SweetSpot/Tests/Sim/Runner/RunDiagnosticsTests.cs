using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Metrics;
using SweetSpot.Sim.Report;
using SweetSpot.Sim.Runner;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Runner
{
    [TestFixture]
    public sealed class RunDiagnosticsAndImmutabilityTests
    {
        [Test]
        public void AFailingGameReportsLevelBotPreviewAndSeed()
        {
            // Seviye bilinmeyen taşı ('?') içerir; koşucunun kaydında o taş yoksa oturum kurulamaz.
            PieceRegistry withUnknown = SimFixtures.NewRegistry();
            string text = SimFixtures.SyntheticOne.Replace("id: s1", "id: boom").Replace(". . . . . .\n", "? . . . . .\n");
            LevelDefinition level = LevelTextParser.Parse(text, withUnknown);
            HeadlessRunner runner = new HeadlessRunner(DefaultPieces.CreateRegistry(), DefaultPieces.CreateRecipes());
            ExperimentConfig config = new ExperimentConfig(string.Empty, string.Empty, new[] { "random" }, new[] { 0 }, 3, 10);
            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => runner.Run(config, new[] { level }, null));
            StringAssert.Contains("seviye boom", ex.Message);
            StringAssert.Contains("bot random", ex.Message);
            StringAssert.Contains("önizleme 0", ex.Message);
            StringAssert.Contains("tohum 10", ex.Message);
            Assert.IsNotNull(ex.InnerException);
        }

        private static void AssertReadOnly<T>(IReadOnlyList<T> list, string what)
        {
            Assert.IsNotInstanceOf<T[]>(list, what + " dizi olarak dışarı verilmiş (cast ile değiştirilebilir)");
            IList<T> asList = list as IList<T>;
            if (asList != null)
            {
                Assert.IsTrue(asList.IsReadOnly, what);
                Assert.Throws<NotSupportedException>(() => asList[0] = default(T), what);
            }
        }

        [Test]
        public void PublicListsCannotBeMutatedThroughACast()
        {
            AssertReadOnly(CsvReportWriter.Columns, "CsvReportWriter.Columns");
            AssertReadOnly(LevelMetrics.LossBucketLabels, "LevelMetrics.LossBucketLabels");
            AssertReadOnly(BotFactory.KnownNames, "BotFactory.KnownNames");
            ExperimentConfig config = ExperimentConfig.Parse("seeds: 1\n");
            AssertReadOnly(config.Bots, "ExperimentConfig.Bots");
            AssertReadOnly(config.Previews, "ExperimentConfig.Previews");
            GameRecord record = new GameRecord("a", "random", 0, 1, false, 1, 0, 2, 5, 1, new[] { 2, 0 }, 1, 0, new[] { 0, 1 }, new[] { 0, 0 });
            AssertReadOnly(record.RemainingByExtra, "GameRecord.RemainingByExtra");
            AssertReadOnly(record.MaxCascadeDepthByExtra, "GameRecord.MaxCascadeDepthByExtra");
            AssertReadOnly(record.BoostersActivatedByExtra, "GameRecord.BoostersActivatedByExtra");
            AssertReadOnly(MetricsAggregator.Compute(new[] { record }).LossHistogram, "LevelMetrics.LossHistogram");
        }
    }
}
