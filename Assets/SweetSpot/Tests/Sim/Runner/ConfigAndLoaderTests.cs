using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Sim.Runner;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Runner
{
    [TestFixture]
    public sealed class ExperimentConfigTests
    {
        [Test]
        public void EmptyTextGivesTheDocumentedDefaults()
        {
            ExperimentConfig c = ExperimentConfig.Parse("# yalnız yorum\n\n");
            CollectionAssert.AreEqual(new[] { "random", "greedy" }, c.Bots);
            CollectionAssert.AreEqual(new[] { 0, 2 }, c.Previews);
            Assert.AreEqual(1000, c.Seeds, "hücre başına N = 1000 (VARSAYIM)");
            Assert.AreEqual(0L, c.FirstSeed);
            Assert.AreEqual(string.Empty, c.LevelsDirectory);
            Assert.AreEqual(string.Empty, c.OutputDirectory);
        }

        [Test]
        public void ParsesEveryKeyIncludingCommentsAndBom()
        {
            string text = "﻿levels: Assets/SweetSpot/Levels   # seviyeler\nout: TestResults/x\nbots: greedy, random\npreviews: 0, 1, 3\nseeds: 50\nfirstSeed: 7\n";
            ExperimentConfig c = ExperimentConfig.Parse(text.Replace("\n", "\r\n"));
            Assert.AreEqual("Assets/SweetSpot/Levels", c.LevelsDirectory);
            Assert.AreEqual("TestResults/x", c.OutputDirectory);
            CollectionAssert.AreEqual(new[] { "greedy", "random" }, c.Bots);
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, c.Previews);
            Assert.AreEqual(50, c.Seeds);
            Assert.AreEqual(7L, c.FirstSeed);
        }

        [Test]
        public void KeysAndBotNamesAreCaseInsensitiveEvenUnderTurkishCulture()
        {
            // Türkçe kültürde 'I'.ToLower() = 'ı': kimlik karşılaştırması invariant küçültmeyle yapılmalı.
            using (new CultureScope("tr-TR"))
            {
                ExperimentConfig c = ExperimentConfig.Parse("FIRSTSEED: 7\nSEEDS: 5\nBOTS: GREEDY\nPREVIEWS: 2\n");
                Assert.AreEqual(7L, c.FirstSeed);
                Assert.AreEqual(5, c.Seeds);
                CollectionAssert.AreEqual(new[] { "greedy" }, c.Bots);
            }
        }

        [TestCase("seeds: 0\n", 1)]
        [TestCase("seeds: -3\n", 1)]
        [TestCase("seeds: abc\n", 1)]
        [TestCase("previews: 6\n", 1)]
        [TestCase("previews: 2, 2\n", 1)]
        [TestCase("bots: lookahead\n", 1)]
        [TestCase("bots: random, random\n", 1)]
        [TestCase("bots:\n", 1)]
        [TestCase("firstSeed: -1\n", 1)]
        [TestCase("zzz: 1\n", 1)]
        [TestCase("sadece bir satir\n", 1)]
        [TestCase("seeds: 5\nseeds: 6\n", 2)]
        [TestCase("\n\nseeds: x\n", 3)]
        public void BadInputFailsWithTheLineNumber(string text, int line)
        {
            SimConfigException ex = Assert.Throws<SimConfigException>(() => ExperimentConfig.Parse(text));
            Assert.AreEqual(line, ex.Line);
            Assert.IsTrue(ex.Message.StartsWith("satır " + line + ":", StringComparison.Ordinal), ex.Message);
        }

        [Test]
        public void ConstructorValidates()
        {
            Assert.Throws<ArgumentException>(() => new ExperimentConfig("", "", new string[0], new[] { 0 }, 1, 0));
            Assert.Throws<ArgumentException>(() => new ExperimentConfig("", "", new[] { "random" }, new int[0], 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperimentConfig("", "", new[] { "random" }, new[] { 0 }, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperimentConfig("", "", new[] { "random" }, new[] { 0 }, 1, -1));
            Assert.Throws<ArgumentException>(() => new ExperimentConfig("", "", new[] { "nope" }, new[] { 0 }, 1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExperimentConfig("", "", new[] { "random" }, new[] { 9 }, 1, 0));
        }

        [Test]
        public void WithDirectoriesChangesOnlyThePaths()
        {
            ExperimentConfig c = ExperimentConfig.Parse("seeds: 9\nfirstSeed: 3\nbots: greedy\n").WithDirectories("a", "b");
            Assert.AreEqual("a", c.LevelsDirectory);
            Assert.AreEqual("b", c.OutputDirectory);
            Assert.AreEqual(9, c.Seeds);
            Assert.AreEqual(3L, c.FirstSeed);
            CollectionAssert.AreEqual(new[] { "greedy" }, c.Bots);
        }
    }

    [TestFixture]
    public sealed class LevelFolderLoaderTests
    {
        private string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "sweetspot-sim-levels-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        private static string LevelWithId(string id)
        {
            return SimFixtures.SyntheticOne.Replace("id: s1", "id: " + id);
        }

        [Test]
        public void LoadsLevelFilesInOrdinalFileNameOrderAndIgnoresOtherFiles()
        {
            File.WriteAllText(Path.Combine(dir, "a2.level.txt"), LevelWithId("third"));
            File.WriteAllText(Path.Combine(dir, "a10.level.txt"), LevelWithId("second"));
            File.WriteAllText(Path.Combine(dir, "a1.level.txt"), LevelWithId("first"));
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "seviye değil");
            File.WriteAllText(Path.Combine(dir, "b3.level.txtx"), "geçersiz içerik, yüklenmemeli");
            IReadOnlyList<LevelDefinition> levels = LevelFolderLoader.Load(dir, SimFixtures.NewRegistry());
            Assert.AreEqual(3, levels.Count);
            Assert.AreEqual("first", levels[0].Id);
            Assert.AreEqual("second", levels[1].Id, "ordinal: a10 < a2 (seviye dosyaları sıfır dolgulu adlandırılmalı)");
            Assert.AreEqual("third", levels[2].Id);
        }

        [Test]
        public void ParseErrorsNameTheFileAndTheLine()
        {
            File.WriteAllText(Path.Combine(dir, "bad.level.txt"), "id: x\nbilinmeyen: 1\n");
            InvalidDataException ex = Assert.Throws<InvalidDataException>(() => LevelFolderLoader.Load(dir, SimFixtures.NewRegistry()));
            StringAssert.Contains("bad.level.txt", ex.Message);
            StringAssert.Contains("satır 2", ex.Message);
        }

        [Test]
        public void DuplicateLevelIdsAreRejected()
        {
            File.WriteAllText(Path.Combine(dir, "a.level.txt"), LevelWithId("same"));
            File.WriteAllText(Path.Combine(dir, "b.level.txt"), LevelWithId("same"));
            InvalidDataException ex = Assert.Throws<InvalidDataException>(() => LevelFolderLoader.Load(dir, SimFixtures.NewRegistry()));
            StringAssert.Contains("b.level.txt", ex.Message);
        }

        [Test]
        public void MissingOrEmptyDirectoryAndBadArgumentsFail()
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            Assert.Throws<InvalidDataException>(() => LevelFolderLoader.Load(dir, pieces));
            Assert.Throws<DirectoryNotFoundException>(() => LevelFolderLoader.Load(Path.Combine(dir, "yok"), pieces));
            Assert.Throws<ArgumentException>(() => LevelFolderLoader.Load(string.Empty, pieces));
            Assert.Throws<ArgumentNullException>(() => LevelFolderLoader.Load(dir, null));
        }
    }
}
