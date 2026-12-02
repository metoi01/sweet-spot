using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Support
{
    /// <summary>
    /// Metin genişliği, oyunun gerçek yazı tipinden ÖLÇÜLÜR: Fredoka FontAsset'lerinin glyph ilerlemeleri (horizontalAdvance) toplanır ve
    /// yazı boyuna ölçeklenir. Neden UI Toolkit'in kendi ölçümü değil: tools\run-tests.ps1 Unity'yi -nographics ile koşar ve testlerdeki
    /// arayüz ağacı panele bağlı değildir; TextElement.MeasureTextSize panel ister. Glyph tablosu ise varlıkta kayıtlıdır ve grafik istemez.
    /// Kalın yazı (-unity-font-style: bold) gerçek SemiBold varlığıyla ölçülür (Medium'un ağırlık tablosu onu seçer). Kerning yok sayılır
    /// (Fredoka'da çiftler çoğunlukla daraltır: ölçüm temkinli kalır) ve %3 güvenlik payı eklenir.
    /// </summary>
    public static class TextBudget
    {
        public const float Safety = 1.03f;

        private static FontAsset medium;
        private static FontAsset semiBold;

        public static FontAsset Medium => medium != null ? medium : medium = Load(FontAssetBuilder.MediumPath);

        public static FontAsset SemiBold => semiBold != null ? semiBold : semiBold = Load(FontAssetBuilder.SemiBoldPath);

        private static FontAsset Load(string path)
        {
            FontAsset asset = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            if (asset == null) throw new InvalidOperationException("yazı tipi varlığı yüklenemedi: " + path);
            return asset;
        }

        /// <summary>Metnin genişliği (mantıksal px). Atlasta olmayan karakter istisna atar (sessizce sistem fontuna düşülmesin).</summary>
        public static float Width(string text, float fontSize, bool bold = true)
        {
            FontAsset font = bold ? SemiBold : Medium;
            float pointSize = font.faceInfo.pointSize;
            float sum = 0f;
            foreach (char c in text)
            {
                Character ch;
                if (!font.characterLookupTable.TryGetValue(c, out ch) || ch.glyph == null)
                    throw new InvalidOperationException(font.name + " atlasında yok: '" + c + "' (U+" + ((int)c).ToString("X4") + ") \"" + text + "\"");
                sum += ch.glyph.metrics.horizontalAdvance;
            }

            return sum * fontSize / pointSize * Safety;
        }

        /// <summary>Satır yüksekliği (mantıksal px): yazı tipinin üst ve alt çizgileri arası.</summary>
        public static float LineHeight(float fontSize, bool bold = false)
        {
            FaceInfo face = (bold ? SemiBold : Medium).faceInfo;
            return (face.ascentLine - face.descentLine) / face.pointSize * fontSize;
        }

        /// <summary>Açgözlü kelime kırma (UI Toolkit white-space: normal gibi): satırları döner.</summary>
        public static List<string> Wrap(string text, float fontSize, float maxWidth, bool bold = false)
        {
            List<string> lines = new List<string>();
            string line = string.Empty;
            foreach (string word in text.Split(' '))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && Width(candidate, fontSize, bold) > maxWidth)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
