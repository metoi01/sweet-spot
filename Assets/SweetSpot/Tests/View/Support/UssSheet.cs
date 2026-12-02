using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SweetSpot.View.Tests.Support
{
    /// <summary>
    /// Theme.uss'i düz metin olarak okuyan küçük ayrıştırıcı (testler için): seçici → özellikler, tema token'larının çözümü
    /// (açık = ".screen", koyu = ".screen" + ".screen.theme-dark") ve renk/uzunluk okuma. Panel gerektirmez.
    /// </summary>
    public sealed class UssSheet
    {
        public const string ThemePath = "Assets/SweetSpot/View/Layout/Theme.uss";

        private static readonly Regex Block = new Regex(@"([^{}]+)\{([^}]*)\}", RegexOptions.Singleline);
        private static readonly Regex Declaration = new Regex(@"([-\w]+)\s*:\s*([^;]+);");
        private static readonly Regex Var = new Regex(@"^var\(\s*(--[-\w]+)\s*\)$");

        private readonly List<KeyValuePair<string, Dictionary<string, string>>> rules = new List<KeyValuePair<string, Dictionary<string, string>>>();

        public UssSheet(string text)
        {
            text = Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            foreach (Match block in Block.Matches(text))
            {
                Dictionary<string, string> props = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (Match d in Declaration.Matches(block.Groups[2].Value)) props[d.Groups[1].Value.Trim()] = d.Groups[2].Value.Trim();
                foreach (string selector in block.Groups[1].Value.Split(','))
                {
                    rules.Add(new KeyValuePair<string, Dictionary<string, string>>(Normalize(selector), props));
                }
            }
        }

        public static UssSheet LoadTheme()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ThemePath));
            return new UssSheet(File.ReadAllText(path));
        }

        public IEnumerable<KeyValuePair<string, Dictionary<string, string>>> Rules => rules;

        /// <summary>Seçicinin özelliği (aynı seçici birden çok kez varsa sonuncusu); yoksa null.</summary>
        public string Get(string selector, string property)
        {
            string key = Normalize(selector);
            string value = null;
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in rules)
            {
                string v;
                if (rule.Key == key && rule.Value.TryGetValue(property, out v)) value = v;
            }

            return value;
        }

        /// <summary>Seçiciler sırasıyla denenir, ilk bulunan değer döner (en özgül önce verilir).</summary>
        public string First(string property, params string[] selectors)
        {
            foreach (string s in selectors)
            {
                string v = Get(s, property);
                if (v != null) return v;
            }

            return null;
        }

        /// <summary>Temanın token tablosu: açık tema ".screen", koyu tema bunun üstüne ".screen.theme-dark".</summary>
        public Dictionary<string, string> Tokens(bool dark)
        {
            Dictionary<string, string> tokens = new Dictionary<string, string>(StringComparer.Ordinal);
            Collect(".screen", tokens);
            if (dark) Collect(".screen.theme-dark", tokens);
            return tokens;
        }

        private void Collect(string selector, Dictionary<string, string> into)
        {
            string key = Normalize(selector);
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in rules)
            {
                if (rule.Key != key) continue;
                foreach (KeyValuePair<string, string> p in rule.Value)
                {
                    if (p.Key.StartsWith("--", StringComparison.Ordinal)) into[p.Key] = p.Value;
                }
            }
        }

        /// <summary>Değerdeki var(--x) zincirini token tablosuyla çözer.</summary>
        public static string Resolve(string value, Dictionary<string, string> tokens)
        {
            for (int guard = 0; value != null && guard < 8; guard++)
            {
                Match m = Var.Match(value.Trim());
                if (!m.Success) return value.Trim();
                string next;
                if (!tokens.TryGetValue(m.Groups[1].Value, out next)) throw new InvalidOperationException("tanımsız token: " + m.Groups[1].Value);
                value = next;
            }

            return value;
        }

        /// <summary>#RRGGBB ya da rgba(r, g, b, a) rengi.</summary>
        public static Color ParseColor(string value)
        {
            value = value.Trim();
            if (value.StartsWith("#", StringComparison.Ordinal) && value.Length == 7)
            {
                int rgb = int.Parse(value.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
            }

            Match m = Regex.Match(value, @"^rgba?\(\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)\s*(?:,\s*([\d.]+)\s*)?\)$");
            if (!m.Success) throw new FormatException("renk okunamadı: " + value);
            float a = m.Groups[4].Success ? float.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture) : 1f;
            return new Color(float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) / 255f,
                float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) / 255f,
                float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture) / 255f, a);
        }

        /// <summary>"17px" → 17.</summary>
        public static float ParsePx(string value)
        {
            value = value.Trim();
            if (value.EndsWith("px", StringComparison.Ordinal)) value = value.Substring(0, value.Length - 2);
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        private static string Normalize(string selector)
        {
            return Regex.Replace(selector.Trim(), @"\s+", " ");
        }
    }

    /// <summary>WCAG 2.x göreli parlaklık ve kontrast oranı.</summary>
    public static class Contrast
    {
        public static double Luminance(Color c)
        {
            return 0.2126 * Channel(c.r) + 0.7152 * Channel(c.g) + 0.0722 * Channel(c.b);
        }

        public static double Ratio(Color a, Color b)
        {
            double la = Luminance(a);
            double lb = Luminance(b);
            double hi = Math.Max(la, lb);
            double lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        /// <summary>Yarı saydam rengi zeminin üstüne bindirir (görünen renk).</summary>
        public static Color Over(Color top, Color under)
        {
            float a = top.a;
            return new Color(top.r * a + under.r * (1f - a), top.g * a + under.g * (1f - a), top.b * a + under.b * (1f - a), 1f);
        }

        private static double Channel(float v)
        {
            double c = v;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
