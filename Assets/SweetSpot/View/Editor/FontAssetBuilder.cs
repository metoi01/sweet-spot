using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace SweetSpot.ViewEditor
{
    /// <summary>
    /// Oyunun yazı tipi varlıklarını (UI Toolkit FontAsset, SDF atlas) Fredoka'dan üretir.
    ///
    /// Ağırlık: Fredoka değişken (variable) bir fonttur ve varsayılan örneği Light'tır. Unity eksen değeri seçtirmez ama FreeType'ın
    /// "adlandırılmış örnek" yüz numarasını (örnek &lt;&lt; 16) geçirir: 3 = Medium, 4 = SemiBold (yoklama ile doğrulandı, 2026-11-30).
    /// Böylece statik dosya üretmeden gerçek ağırlıklar kullanılır. Medium gövde yazısıdır; "-unity-font-style: bold" Medium varlığının
    /// ağırlık tablosundaki 700 girişinden SemiBold'u alır (sentetik kalınlaştırma yok).
    ///
    /// Türkçe: Fredoka'da ç ö ü ı â î û vardır ama ğ Ğ ş Ş İ YOKTUR (cmap'te yok; Unity de eksik raporlar). Bu beş harf, fontun kendi
    /// parçalarından atlasta birleştirilir: ğ = g + ˘, Ğ = G + ˘, ş = s + ¸, Ş = S + ¸, İ = I + ˙ (işaretler fontun U+02D8, U+00B8,
    /// U+02D9 glyph'leri). SDF'de iki şeklin birleşimi uzaklık değerlerinin büyüğüdür (max), bu yüzden kenarlar bozulmaz. Büyük harf
    /// üstündeki işaret, fontun kendi Ü ile ü noktaları arasındaki yükseklik farkı kadar yukarı alınır.
    /// Birleştirilmiş glyph'ler atlasın paketleyicisine kayıtlı olmadığından varlık en sonda Statik'e çevrilir (sonradan eklenen bir
    /// karakter onların üstüne yazılmasın); oyunun bütün metin karakterleri atlasta olduğu için bu yeterlidir (FontTests sınar).
    /// Komut: Unity -batchmode -projectPath ... -executeMethod SweetSpot.ViewEditor.FontAssetBuilder.BuildBatch
    /// </summary>
    public static class FontAssetBuilder
    {
        public const string FontPath = "Assets/SweetSpot/View/Fonts/Fredoka-Variable.ttf";
        public const string MediumPath = "Assets/SweetSpot/View/Fonts/Fredoka-Medium.asset";
        public const string SemiBoldPath = "Assets/SweetSpot/View/Fonts/Fredoka-SemiBold.asset";
        public const int MediumInstance = 3;
        public const int SemiBoldInstance = 4;
        public const int SamplingPointSize = 64;
        public const int AtlasPadding = 7;
        public const int AtlasSize = 1024;

        /// <summary>Birleştirilen glyph'lerin numaraları fontun kendi glyph sayısının (≈ 330) çok üstünden başlar.</summary>
        public const uint CompositeGlyphBase = 0xF000;

        private const char Breve = '˘';
        private const char Cedilla = '¸';
        private const char DotAbove = '˙';

        /// <summary>Fontta olmayan Türkçe harfler: (harf, taban, işaret, büyük harf mi).</summary>
        public static readonly (char Target, char Base, char Mark, bool Capital)[] Composites =
        {
            ('ğ', 'g', Breve, false),
            ('Ğ', 'G', Breve, true),
            ('ş', 's', Cedilla, false),
            ('Ş', 'S', Cedilla, false),
            ('İ', 'I', DotAbove, true)
        };

        /// <summary>Atlasa çizilen karakterler: yazdırılabilir ASCII, Türkçe harfler (şapkalılar dahil) ve arayüzün özel işaretleri.</summary>
        public static string Charset()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (char c = (char)32; c < (char)127; c++) sb.Append(c);
            sb.Append("çÇğĞıİöÖşŞüÜâÂîÎûÛ×·–’…");
            return sb.ToString();
        }

        public static void BuildBatch()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("SweetSpot/Build Font Assets")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) throw new InvalidOperationException("Yazı tipi yüklenemedi: " + FontPath);
            FontAsset semiBold = Create(font, SemiBoldInstance, SemiBoldPath);
            FontAsset medium = Create(font, MediumInstance, MediumPath);
            // Dizi varlığın kendi alanıdır (salt okunur özellik aynı diziyi döner): öğe yerinde değişir.
            medium.fontWeightTable[7].regularTypeface = semiBold;
            EditorUtility.SetDirty(medium);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static FontAsset Create(Font font, int instance, string path)
        {
            MethodInfo create = typeof(FontAsset).GetMethod("CreateFontAsset", BindingFlags.NonPublic | BindingFlags.Static, null,
                new[] { typeof(Font), typeof(int), typeof(int), typeof(int), typeof(GlyphRenderMode), typeof(int), typeof(int), typeof(AtlasPopulationMode), typeof(bool) },
                null);
            if (create == null) throw new InvalidOperationException("FontAsset.CreateFontAsset(Font, faceIndex, ...) bulunamadı (Unity sürümü değişti mi?)");
            FontAsset asset = (FontAsset)create.Invoke(null, new object[]
            {
                font, instance << 16, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false
            });
            if (asset == null) throw new InvalidOperationException("FontAsset üretilemedi: " + path);
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            // Önce varlık ve alt varlıklar diske yazılır, sonra karakterler eklenir (eklenenler kayıtta kalsın).
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            SerializedObject so = new SerializedObject(asset);
            SerializedProperty clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null)
            {
                clear.boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Texture2D atlas = asset.atlasTexture;
            atlas.name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            Material material = asset.material;
            material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(material, asset);

            string wanted = Charset() + Breve + Cedilla + DotAbove;
            string missing;
            asset.TryAddCharacters(wanted, out missing);
            Debug.Log("FONTBUILD " + asset.name + ": yüz=" + asset.faceInfo.styleName + " karakter=" + asset.characterTable.Count
                + " fontta olmayan: " + (string.IsNullOrEmpty(missing) ? "-" : missing));

            Compose(asset);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(asset.atlasTexture);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            uint[] left;
            bool complete = asset.HasCharacters(Charset(), out left, false, false);
            string after = string.Empty;
            if (left != null) foreach (uint u in left) after += (char)u;
            Debug.Log("FONTBUILD " + asset.name + ": birleştirmeden sonra eksik: " + (complete ? "-" : after));
            return asset;
        }

        private static Glyph GlyphOf(FontAsset asset, char c)
        {
            Character ch;
            if (!asset.characterLookupTable.TryGetValue(c, out ch) || ch.glyph == null)
                throw new InvalidOperationException(asset.name + ": birleştirme kaynağı yok: U+" + ((int)c).ToString("X4"));
            return ch.glyph;
        }

        /// <summary>Eksik Türkçe harfleri taban + işaret glyph'lerinden SDF birleşimi (max) ile atlasa çizer ve tablolara ekler.</summary>
        private static void Compose(FontAsset asset)
        {
            Texture2D atlas = asset.atlasTexture;
            if (atlas.format != TextureFormat.Alpha8) throw new InvalidOperationException("atlas biçimi Alpha8 bekleniyordu: " + atlas.format);
            int size = atlas.width;
            byte[] data = atlas.GetRawTextureData();
            int p = asset.atlasPadding;

            // Büyük harf üstündeki işaretin yükselmesi: fontun kendi Ü ve ü glyph'lerinin üst kenarları farkı.
            float capitalLift = GlyphOf(asset, 'Ü').metrics.horizontalBearingY - GlyphOf(asset, 'ü').metrics.horizontalBearingY;

            // Doluluk haritası: her glyph'in dolgulu bloğu (paketleyici atlasın her yerine yerleştirir).
            bool[] used = new bool[size * size];
            foreach (Glyph g in asset.glyphTable) Mark(used, size, g.glyphRect.x - p, g.glyphRect.y - p, g.glyphRect.width + 2 * p, g.glyphRect.height + 2 * p);

            MethodInfo read = typeof(FontAsset).GetMethod("ReadFontAssetDefinition", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            ConstructorInfo makeChar = typeof(Character).GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new[] { typeof(uint), typeof(FontAsset), typeof(Glyph) }, null);
            if (read == null || makeChar == null) throw new InvalidOperationException("FontAsset/Character API'si bulunamadı");

            for (int k = 0; k < Composites.Length; k++)
            {
                var c = Composites[k];
                if (asset.characterLookupTable.ContainsKey(c.Target)) continue; // font bir gün bu harfi kendisi taşırsa ona dokunma
                Glyph b = GlyphOf(asset, c.Base);
                Glyph m = GlyphOf(asset, c.Mark);
                GlyphMetrics bm = b.metrics;
                GlyphMetrics mm = m.metrics;

                // Glyph uzayı (taban çizgisi y = 0, yukarı +): işaretin mürekkep merkezi tabanın mürekkep merkezine hizalanır.
                float markLeft = bm.horizontalBearingX + bm.width * 0.5f - mm.width * 0.5f;
                float markTop = mm.horizontalBearingY + (c.Capital ? capitalLift : 0f);
                int left = Mathf.FloorToInt(Mathf.Min(bm.horizontalBearingX, markLeft));
                int right = Mathf.CeilToInt(Mathf.Max(bm.horizontalBearingX + bm.width, markLeft + mm.width));
                int top = Mathf.CeilToInt(Mathf.Max(bm.horizontalBearingY, markTop));
                int bottom = Mathf.FloorToInt(Mathf.Min(bm.horizontalBearingY - bm.height, markTop - mm.height));
                int w = right - left;
                int h = top - bottom;

                int ox, oy;
                if (!FindFree(used, size, w + 2 * p + 2, h + 2 * p + 2, out ox, out oy)) throw new InvalidOperationException("atlasta birleştirme için yer kalmadı");
                Mark(used, size, ox, oy, w + 2 * p + 2, h + 2 * p + 2);
                ox += p + 1;
                oy += p + 1;

                // Hedef bloğu temizle (atlas sıfırdır ama emin ol), sonra iki kaynağı max ile yaz.
                for (int y = -p; y < h + p; y++)
                {
                    for (int x = -p; x < w + p; x++) data[(oy + y) * size + ox + x] = 0;
                }

                Blit(data, size, p, b.glyphRect, Mathf.RoundToInt(bm.horizontalBearingX) - left, Mathf.RoundToInt(bm.horizontalBearingY - bm.height) - bottom, ox, oy, w, h);
                Blit(data, size, p, m.glyphRect, Mathf.RoundToInt(markLeft) - left, Mathf.RoundToInt(markTop - mm.height) - bottom, ox, oy, w, h);

                GlyphMetrics metrics = new GlyphMetrics(w, h, left, top, bm.horizontalAdvance);
                Glyph glyph = new Glyph(CompositeGlyphBase + (uint)k, metrics, new GlyphRect(ox, oy, w, h), 1f, 0);
                asset.glyphTable.Add(glyph);
                asset.characterTable.Add((Character)makeChar.Invoke(new object[] { (uint)c.Target, asset, glyph }));
            }

            atlas.LoadRawTextureData(data);
            atlas.Apply(false, false);
            read.Invoke(asset, null);
        }

        private static void Mark(bool[] used, int size, int x0, int y0, int w, int h)
        {
            for (int y = Math.Max(0, y0); y < Math.Min(size, y0 + h); y++)
            {
                for (int x = Math.Max(0, x0); x < Math.Min(size, x0 + w); x++) used[y * size + x] = true;
            }
        }

        /// <summary>Atlasta w x h boş blok arar (soldan sağa, alttan üste): toplam alan tablosuyla her konum O(1) sınanır.</summary>
        private static bool FindFree(bool[] used, int size, int w, int h, out int fx, out int fy)
        {
            int n = size + 1;
            int[] sum = new int[n * n];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    sum[(y + 1) * n + x + 1] = (used[y * size + x] ? 1 : 0) + sum[y * n + x + 1] + sum[(y + 1) * n + x] - sum[y * n + x];
                }
            }

            for (int y = 0; y + h <= size; y++)
            {
                for (int x = 0; x + w <= size; x++)
                {
                    int count = sum[(y + h) * n + x + w] - sum[y * n + x + w] - sum[(y + h) * n + x] + sum[y * n + x];
                    if (count != 0) continue;
                    fx = x;
                    fy = y;
                    return true;
                }
            }

            fx = fy = 0;
            return false;
        }

        /// <summary>Kaynak glyph'in dolgulu bloğunu hedef bloğa (dx, dy mürekkep kayması) max ile yazar.</summary>
        private static void Blit(byte[] data, int size, int p, GlyphRect src, int dx, int dy, int ox, int oy, int w, int h)
        {
            for (int sy = -p; sy < src.height + p; sy++)
            {
                for (int sx = -p; sx < src.width + p; sx++)
                {
                    int tx = dx + sx;
                    int ty = dy + sy;
                    if (tx < -p || ty < -p || tx >= w + p || ty >= h + p) continue;
                    int ax = src.x + sx;
                    int ay = src.y + sy;
                    if (ax < 0 || ay < 0 || ax >= size || ay >= size) continue;
                    byte v = data[ay * size + ax];
                    int ti = (oy + ty) * size + ox + tx;
                    if (v > data[ti]) data[ti] = v;
                }
            }
        }
    }
}
