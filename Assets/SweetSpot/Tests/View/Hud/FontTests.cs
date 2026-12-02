using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Oyunun yazı tipi Fredoka: bütün metin stilleri ona bağlı mı (sistem fontuna düşen stil yok), gerçek ağırlıklar mı (Medium gövde,
    /// SemiBold kalın), Türkçe harfler ve arayüzün her karakteri atlasa gerçekten çizilmiş mi, lisans dosyaları yerinde mi.
    /// </summary>
    public class FontTests
    {
        public const string Turkish = "çÇğĞıİöÖşŞüÜâÂîÎûÛ";

        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static FontAsset Medium => TextBudget.Medium;

        private static FontAsset SemiBold => TextBudget.SemiBold;

        [Test]
        public void TheScreen_UsesTheFredokaFontAsset_AndNoOtherRuleOrCodeChangesTheFont()
        {
            UssSheet uss = UssSheet.LoadTheme();
            string def = uss.Get(".screen", "-unity-font-definition");
            Assert.That(def, Is.Not.Null, ".screen yazı tipini tanımlamalı");
            Match m = Regex.Match(def, @"url\(""(?<p>[^""]+)""\)");
            Assert.That(m.Success, Is.True, def);
            string assetPath = Path.GetFullPath(Path.Combine(Root, "Assets/SweetSpot/View/Layout", m.Groups["p"].Value));
            Assert.That(assetPath.Replace('\\', '/'), Does.EndWith(FontAssetBuilder.MediumPath), "tema Fredoka Medium varlığını göstermeli");
            Assert.That(AssetDatabase.LoadAssetAtPath<FontAsset>(FontAssetBuilder.MediumPath), Is.Not.Null);

            // Yazı tipi kalıtılır: başka hiçbir kural yazı tipini değiştirmez (sistem fontuna dönen stil olmasın).
            int fontRules = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in uss.Rules)
            {
                foreach (string prop in new[] { "-unity-font", "-unity-font-definition" })
                {
                    if (!rule.Value.ContainsKey(prop)) continue;
                    fontRules++;
                    Assert.That(rule.Key, Is.EqualTo(".screen"), "yazı tipi yalnız .screen'de: " + rule.Key + " " + prop);
                }
            }

            Assert.That(fontRules, Is.EqualTo(1));
            string uxml = File.ReadAllText(Path.Combine(Root, SceneBuilder.LayoutPath));
            Assert.That(uxml, Does.Not.Contain("-unity-font"), "UXML satır içi yazı tipi yok");
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/SweetSpot/View"), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Editor/")) continue;
                string text = File.ReadAllText(file);
                Assert.That(text, Does.Not.Contain("unityFont"), "kod yazı tipini değiştirmemeli: " + file);
                Assert.That(text, Does.Not.Contain("CreateDynamicFontFromOSFont"), "sistem fontu yok: " + file);
            }
        }

        [Test]
        public void EveryLayer_LivesInsideTheScreen_SoEveryTextInheritsTheFont()
        {
            UnityEngine.UIElements.VisualElement root = ViewFixtures.NewRoot();
            Assert.That(root.childCount, Is.EqualTo(1), "kökte tek öğe: screen");
            Assert.That(root[0].name, Is.EqualTo("screen"));
            foreach (string layer in new[] { "column", "home", "tutorial", "settings-layer", "sheet-layer", "veil" })
                Assert.That(root.Q(layer).parent, Is.SameAs(root[0]), layer + " screen'in içinde");
        }

        [Test]
        public void TheFonts_AreRealFredokaWeights_MediumBody_SemiBoldForBold()
        {
            Assert.That(Medium.faceInfo.familyName, Is.EqualTo("Fredoka"));
            Assert.That(Medium.faceInfo.styleName, Is.EqualTo("Medium"));
            Assert.That(SemiBold.faceInfo.styleName, Is.EqualTo("SemiBold"));
            Assert.That(Medium.fontWeightTable[7].regularTypeface, Is.SameAs(SemiBold), "kalın yazı gerçek SemiBold'u seçmeli (sentetik değil)");
            Assert.That(Medium.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static), "birleştirilmiş glyph'ler paketleyicinin dışında: atlas statik");
            Font source = AssetDatabase.LoadAssetAtPath<Font>(FontAssetBuilder.FontPath);
            Assert.That(source, Is.Not.Null);
            // Statik atlas kaynak dosyaya başvuruyu düşürür ama GUID'ini saklar: atlas Fredoka dosyasından üretildi.
            string guid = new SerializedObject(Medium).FindProperty("m_SourceFontFileGUID").stringValue;
            Assert.That(guid, Is.EqualTo(AssetDatabase.AssetPathToGUID(FontAssetBuilder.FontPath)), "atlas Fredoka dosyasından");
            Assert.That(new SerializedObject(Medium).FindProperty("m_FaceInfo.m_FaceIndex").intValue, Is.EqualTo(FontAssetBuilder.MediumInstance << 16), "adlandırılmış Medium örneği");
        }

        /// <summary>Arayüzün bütün sabit metinleri ve örnek değerlerle kurulan dinamik metinleri.</summary>
        private static IEnumerable<string> AllUiTexts()
        {
            foreach (FieldInfo f in typeof(Strings).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (f.FieldType == typeof(string)) yield return (string)f.GetValue(null);
            }

            yield return Strings.FreeRescue(3);
            yield return Strings.AdRescue(3);
            yield return Strings.Continue(5);
            yield return Strings.Chain(3);
            yield return Strings.Bonus(5);
            yield return Strings.GoalCount(14);
            yield return Strings.MovesLeft(12);
            yield return Strings.TutorialStrip(2);
            yield return Strings.TutorialStripAfter(2, 3);
            yield return Strings.TutorialMovesAfter(17, true);
            yield return Strings.TutorialMovesAfter(17, false);
            foreach (string id in new[] { "red", "green", "blue", "yellow", "purple", "box", "x" })
                yield return Strings.TutorialGoalsAfter(id, id == "box", 3, 11);
            yield return "Sweet Spot";
            yield return "2 kayıp üst üste; hedefe 3 kaldı: ücretsiz +3 hamle";
            yield return "0123456789";
            yield return Turkish;
        }

        [Test]
        public void EveryCharacterOfEveryUiText_AndAllTurkishLetters_AreInBothAtlases()
        {
            foreach (FontAsset font in new[] { Medium, SemiBold })
            {
                foreach (string text in AllUiTexts())
                {
                    uint[] missing;
                    bool all = font.HasCharacters(text, out missing, false, false);
                    string list = missing == null ? "" : string.Join(" ", Array.ConvertAll(missing, u => ((char)u) + "(U+" + u.ToString("X4") + ")"));
                    Assert.That(all, Is.True, font.name + " eksik: " + list + " -> \"" + text + "\"");
                }
            }
        }

        private static float MaxAlpha(Texture2D atlas, GlyphRect r)
        {
            float max = 0f;
            for (int y = r.y; y < r.y + r.height; y++)
            {
                for (int x = r.x; x < r.x + r.width; x++) max = Mathf.Max(max, atlas.GetPixel(x, y).a);
            }

            return max;
        }

        [Test]
        public void TheTurkishLetters_AreReallyDrawnInTheAtlas_AndTheBuiltOnesCarryTheirMark()
        {
            foreach (FontAsset font in new[] { Medium, SemiBold })
            {
                Texture2D atlas = font.atlasTexture;
                Assert.That(atlas.isReadable, Is.True, "atlas okunabilir olmalı (ölçüm için)");
                Assert.That(atlas.width, Is.EqualTo(FontAssetBuilder.AtlasSize));
                foreach (char c in Turkish)
                {
                    Character ch = font.characterLookupTable[c];
                    Assert.That(ch.glyph.metrics.width, Is.GreaterThan(1f), font.name + " " + c + " boş");
                    Assert.That(MaxAlpha(atlas, ch.glyph.glyphRect), Is.GreaterThan(0.45f), font.name + " " + c + " atlasta çizilmemiş");
                }

                // Fontta olmayan beş harf taban + işaretten kurulur: kurulan glyph tabandan yüksektir (işaret eklenmiş) ve işaretin
                // bulunduğu şeritte mürekkep vardır.
                foreach (var comp in FontAssetBuilder.Composites)
                {
                    Glyph built = font.characterLookupTable[comp.Target].glyph;
                    Glyph basis = font.characterLookupTable[comp.Base].glyph;
                    Assert.That(built.metrics.height, Is.GreaterThan(basis.metrics.height + 3f), font.name + " " + comp.Target + " işaretsiz");
                    Assert.That(built.metrics.horizontalAdvance, Is.EqualTo(basis.metrics.horizontalAdvance), comp.Target + " ilerlemesi tabanınki");
                    bool markAbove = built.metrics.horizontalBearingY > basis.metrics.horizontalBearingY + 1f;
                    GlyphRect r = built.glyphRect;
                    int band = Mathf.Max(2, Mathf.RoundToInt(built.metrics.height - basis.metrics.height) - 2);
                    GlyphRect markBand = markAbove ? new GlyphRect(r.x, r.y + r.height - band, r.width, band) : new GlyphRect(r.x, r.y, r.width, band);
                    Assert.That(MaxAlpha(atlas, markBand), Is.GreaterThan(0.45f), font.name + " " + comp.Target + " işaret şeridi boş");
                }
            }
        }

        [Test]
        public void TheLicence_TravelsWithTheFont_AndIsCredited()
        {
            string ofl = Path.Combine(Root, "Assets/SweetSpot/View/Fonts/OFL.txt");
            Assert.That(File.Exists(ofl), Is.True, "OFL.txt fontun yanında");
            string licence = File.ReadAllText(ofl);
            Assert.That(licence, Does.Contain("SIL Open Font License"));
            string copyright = licence.Split('\n')[0].Trim();
            Assert.That(copyright, Does.StartWith("Copyright"));
            string notices = File.ReadAllText(Path.Combine(Root, "THIRD_PARTY_NOTICES.md"));
            Assert.That(notices, Does.Contain(copyright), "telif satırı THIRD_PARTY_NOTICES.md'de");
            Assert.That(notices, Does.Contain("SIL Open Font License"));
            Assert.That(File.ReadAllText(Path.Combine(Root, "README.md")), Does.Contain("Fredoka"), "README'de yazı tipi kredisi");
        }
    }
}
