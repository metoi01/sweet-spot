using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Cohort kaynak dosyalarında yasak API taraması (§3 determinizm ve kültür kuralları) ve asmdef sözleşmesi.</summary>
    public sealed class SourceHygieneTests
    {
        private static string CohortDir()
        {
            return Path.Combine(Application.dataPath, "SweetSpot", "Cohort");
        }

        private static string[] CohortSources()
        {
            return Directory.GetFiles(CohortDir(), "*.cs", SearchOption.AllDirectories);
        }

        [Test]
        public void CohortSources_ContainNoEngineRandomClockOrGuid()
        {
            string[] files = CohortSources();
            Assert.GreaterOrEqual(files.Length, 10, "Cohort kaynakları bulunamadı");
            Regex forbidden = new Regex(@"UnityEngine|UnityEditor|System\.Random|new\s+Random\s*\(|DateTime|Guid|Stopwatch|TickCount|\bfloat\b|Math\.Round\s*\(");
            List<string> hits = new List<string>();
            for (int i = 0; i < files.Length; i++)
            {
                string[] lines = File.ReadAllLines(files[i]);
                for (int n = 0; n < lines.Length; n++)
                {
                    Match m = forbidden.Match(lines[n]);
                    if (m.Success) hits.Add(Path.GetFileName(files[i]) + ":" + (n + 1) + " -> " + m.Value);
                }
            }

            Assert.AreEqual(0, hits.Count, string.Join("; ", hits));
        }

        [Test]
        public void CohortSources_UseNoCultureSensitiveCalls()
        {
            string[] files = CohortSources();
            // Kültüre duyarlı çağrılar: parametresiz ToString() ile ToUpper()/ToLower() ve kültürsüz Parse. Çıktı yazımı InvariantCulture ya da Ordinal.
            Regex bad = new Regex(@"\.ToUpper\(\)|\.ToLower\(\)|\bint\.Parse\(|\bdouble\.Parse\(|\blong\.Parse\(|string\.Format\(|\.CompareTo\(|String\.Compare\(");
            List<string> hits = new List<string>();
            for (int i = 0; i < files.Length; i++)
            {
                string[] lines = File.ReadAllLines(files[i]);
                for (int n = 0; n < lines.Length; n++)
                {
                    Match m = bad.Match(lines[n]);
                    if (m.Success) hits.Add(Path.GetFileName(files[i]) + ":" + (n + 1) + " -> " + m.Value);
                }
            }

            Assert.AreEqual(0, hits.Count, string.Join("; ", hits));
        }

        [Test]
        public void CohortAsmdef_IsEngineFree_AndReferencesOnlyCore()
        {
            string text = File.ReadAllText(Path.Combine(CohortDir(), "SweetSpot.Cohort.asmdef"));
            StringAssert.Contains("\"noEngineReferences\": true", text);
            Regex references = new Regex(@"""references""\s*:\s*\[(?<items>[^\]]*)\]");
            Match m = references.Match(text);
            Assert.IsTrue(m.Success);
            string items = m.Groups["items"].Value.Replace("\"", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
            Assert.AreEqual("SweetSpot.Core", items, "Cohort yalnız SweetSpot.Core'a bağlı olmalı");
        }
    }
}
