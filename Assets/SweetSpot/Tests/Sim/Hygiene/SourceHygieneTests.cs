using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace SweetSpot.Sim.Tests.Hygiene
{
    /// <summary>
    /// Mimari kurallar (tasarım belgesi §3): Sim motor bağımsızdır ve belirlenimlidir; asmdef'ler doğru kurulmuştur.
    /// Testler kaynak dosyaları okur; <c>Sim</c> klasörüne UnityEngine, float, saat, System.Random ya da kültüre duyarlı çağrı sızarsa kırılır.
    /// </summary>
    [TestFixture]
    public sealed class SourceHygieneTests
    {
        [Serializable]
        private sealed class AsmdefData
        {
            public string name = string.Empty;
            public string[] references = new string[0];
            public string[] includePlatforms = new string[0];
            public bool noEngineReferences;
        }

        private static string SweetSpotRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "SweetSpot"));
        }

        private static AsmdefData ReadAsmdef(string relativePath)
        {
            string path = Path.Combine(SweetSpotRoot(), relativePath);
            Assert.IsTrue(File.Exists(path), "asmdef yok: " + path);
            return JsonUtility.FromJson<AsmdefData>(File.ReadAllText(path));
        }

        [Test]
        public void SimAssemblyIsEngineFreeAndReferencesOnlyCore()
        {
            AsmdefData sim = ReadAsmdef("Sim/SweetSpot.Sim.asmdef");
            Assert.AreEqual("SweetSpot.Sim", sim.name);
            Assert.IsTrue(sim.noEngineReferences, "noEngineReferences: true olmalı");
            CollectionAssert.AreEqual(new[] { "SweetSpot.Core" }, sim.references);
            Assert.AreEqual(0, sim.includePlatforms.Length, "Sim yalnız Editor değil, her platformda derlenir");
        }

        [Test]
        public void EditorAssemblyIsEditorOnlyAndTestAssemblyHasTheAgreedName()
        {
            AsmdefData editor = ReadAsmdef("Editor/Sim/SweetSpot.Sim.Editor.asmdef");
            Assert.AreEqual("SweetSpot.Sim.Editor", editor.name);
            CollectionAssert.AreEqual(new[] { "Editor" }, editor.includePlatforms);
            CollectionAssert.Contains(editor.references, "SweetSpot.Sim");
            CollectionAssert.Contains(editor.references, "SweetSpot.Core");
            Assert.AreEqual("SweetSpot.Sim.Tests", ReadAsmdef("Tests/Sim/SweetSpot.Sim.Tests.asmdef").name);
        }

        private static List<KeyValuePair<string, string>> SimSources()
        {
            List<KeyValuePair<string, string>> sources = new List<KeyValuePair<string, string>>();
            foreach (string path in Directory.GetFiles(Path.Combine(SweetSpotRoot(), "Sim"), "*.cs", SearchOption.AllDirectories))
                sources.Add(new KeyValuePair<string, string>(path, File.ReadAllText(path)));
            return sources;
        }

        [Test]
        public void SimSourcesHaveSources()
        {
            Assert.GreaterOrEqual(SimSources().Count, 15);
        }

        [TestCase("UnityEngine")]
        [TestCase("UnityEditor")]
        [TestCase(@"\bfloat\b")]
        [TestCase(@"\bDateTime\b")]
        [TestCase(@"System\.Random\b")]
        [TestCase(@"\bnew Random\(")]
        [TestCase(@"\bGuid\b")]
        [TestCase(@"Environment\.TickCount")]
        [TestCase(@"Environment\.NewLine")]
        [TestCase(@"\bStopwatch\b")]
        [TestCase(@"\.ToLower\(\)")]
        [TestCase(@"\.ToUpper\(\)")]
        [TestCase(@"StringComparison\.CurrentCulture")]
        [TestCase(@"StringComparer\.CurrentCulture")]
        public void SimSourcesDoNotContainForbiddenTokens(string pattern)
        {
            Regex regex = new Regex(pattern);
            foreach (KeyValuePair<string, string> source in SimSources())
            {
                Assert.IsFalse(regex.IsMatch(source.Value), Path.GetFileName(source.Key) + " yasak kalıp içeriyor: " + pattern);
            }
        }
    }
}
