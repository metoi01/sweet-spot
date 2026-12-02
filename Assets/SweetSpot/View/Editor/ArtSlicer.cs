using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SweetSpot.View;

namespace SweetSpot.ViewEditor
{
    /// <summary>Üstten alta, soldan sağa sıralı RGBA (düz alfa) görüntü. Kesici Unity'nin dönüşlerinden bağımsız çalışsın diye kendi dizisini taşır.</summary>
    public sealed class Raster
    {
        public readonly int Width;
        public readonly int Height;
        public readonly byte[] Data;

        public Raster(int width, int height)
        {
            Width = width;
            Height = height;
            Data = new byte[width * height * 4];
        }

        public int Index(int x, int y)
        {
            return (y * Width + x) * 4;
        }

        public void Set(int x, int y, byte r, byte g, byte b, byte a)
        {
            int i = Index(x, y);
            Data[i] = r;
            Data[i + 1] = g;
            Data[i + 2] = b;
            Data[i + 3] = a;
        }
    }

    /// <summary>Düz zeminden ayrılmış görüntü: alfa eklenmiş RGBA ve "silüet" (nesnenin kendisi, gölge hariç) maskesi.</summary>
    public sealed class MatteResult
    {
        public Raster Image;
        public bool[] Silhouette;
        public Vector3 ShadowDirection;
    }

    /// <summary>
    /// Görsel kesici (tekrar üretilebilir): art-source/ altındaki üretilmiş görsellerden oyunun kullandığı sprite'ları üretir.
    /// Komut satırı: Unity -batchmode -projectPath ... -executeMethod SweetSpot.ViewEditor.ArtSlicer.RunBatch  (menü: SweetSpot/Slice Art).
    ///
    /// Zemin kaldırma ("color to alpha" + silüet): her piksel için zemine göre en küçük alfa bulunur, öyle ki piksel =
    /// alfa·renk + (1−alfa)·zemin olsun (renk 0..1 aralığında kalsın); kenarda renk böylece zeminle karışmadan çözülür (un-premultiply),
    /// lavanta kenar halesi kalmaz. Nesnenin iç kısmı (silüetin 2 piksel içi, delikleri doldurulmuş) tam opaktır. Nesnenin altındaki yumuşak
    /// gölge zemin çizgisi doğrultusunda koyulaşma olarak tanınır ve yarı saydam koyu gölge olarak kalır.
    /// Son işlem (<see cref="Finish"/>): opak kenarın dışındaki yarı saydam gölge/parıltı nötr koyu kakao rengine çekilir (alfa korunur;
    /// koyu temada macenta hale kalmaz). Düğme plakalarının halkası alt sayfa yüzeyine karşı 3,2:1 kontrast tabanına koyulaştırılır
    /// (<see cref="NormalizeRing"/>). Kaynak PNG'ler hiç değişmez; aynı girdiden iki koşu bayt düzeyinde aynı çıktıyı verir.
    /// </summary>
    public static class ArtSlicer
    {
        public const string SheetSource = "art-source/tiles-sheet.png";
        public const string FrameSource = "art-source/board-frame.png";
        public const string BackgroundSource = "art-source/background.png";
        public const string TilesFolder = "Assets/SweetSpot/View/Resources/Art/Tiles";
        public const string FrameFolder = "Assets/SweetSpot/View/Resources/Art/Frame";
        public const string BackgroundFolder = "Assets/SweetSpot/View/Resources/Art/Background";
        public const string FramePng = FrameFolder + "/board-frame.png";
        public const string FrameInsetJson = FrameFolder + "/frame-inset.json";
        public const string BackgroundPng = BackgroundFolder + "/candy-sky.png";
        public const string UiSheetSource = "art-source/ui-kit-sheet.png";
        public const string LogoSource = "art-source/sweet-spot-logo.png";
        public const string UiFolder = "Assets/SweetSpot/View/Resources/Art/Ui";
        public const string UiMetricsJson = UiFolder + "/ui-metrics.json";

        /// <summary>Arayüz kiti sırası: satır 1 (çip, düğme A, düğme A basılı), satır 2 (düğme B, düğme B basılı), satır 3 (alt sayfa, şerit, ipucu, jeton).</summary>
        public static readonly string[] UiNames =
        {
            "hud-chip", "btn-free", "btn-free-pressed",
            "btn-plain", "btn-plain-pressed",
            "sheet-panel", "preview-bar", "hint-plaque", "coin"
        };

        /// <summary>Plakanın içinde düz sayılan sütun/satır farkı (kanal başına ortalama mutlak fark, 0..255).</summary>
        public const float FlatTolerance = 3f;

        /// <summary>Bu ölçüyle bulunan dilimlere eklenen pay (piksel).</summary>
        public const int SlicePadding = 2;

        public const int UiPadding = 8;

        /// <summary>Sayfa sırası: üst satır soldan sağa, sonra alt satır.</summary>
        public static readonly string[] TileNames =
        {
            "cherry", "crystal", "lemon", "jelly", "mint",
            "gift", "gift-cracked", "rocket-h", "rocket-v", "hole"
        };

        /// <summary>Piksel, zemine bu uzaklıktan (RGB, 0..255) yakınsa "zemin" sayılır (nesne maskesine girmez).</summary>
        public const float ObjectDistance = 6f;

        /// <summary>Bundan küçük alfa sıfırlanır (zemin gürültüsü).</summary>
        public const float AlphaFloor = 0.02f;

        /// <summary>Silüet kenar bandında (içeri 2 piksel) alfanın alt sınırı: en dıştaki piksel de kaybolmasın.</summary>
        public const float BandMinAlpha = 0.3f;

        /// <summary>Alt sınır yalnız zemine bu kadar uzak (açıkça nesne) band pikselleri için; soluk pikseller gölge gibi yarı saydam kalır.</summary>
        public const float BandMinDistance = 40f;

        /// <summary>Soluk kenar pikselleri bu uzaklıktan başlayarak BandMinDistance'a dek yumuşakça görünür olur (altı tamamen şeffaf).</summary>
        public const float HaloFadeFrom = 10f;

        /// <summary>Alfası bunun altında ve (sRGB) parlaklığı <see cref="PaleFringeLuma"/> üstünde olan soluk piksel hale sayılır, atılır.</summary>
        public const float PaleFringeAlpha = 0.35f;

        public const float PaleFringeLuma = 0.62f;

        /// <summary>Gölge çizgisinden dik uzaklık payı: sabit + oran·boylamsal uzaklık.</summary>
        public const float ShadowPerpBase = 3.5f;

        /// <summary>Nesne maskesinde bundan küçük bağlı parça nesne sayılmaz (piksel).</summary>
        public const int MinObjectArea = 400;

        public const float ShadowPerpRatio = 0.12f;

        /// <summary>Gölgenin en koyu hâli (zemine uzaklık); üstü nesne sayılır.</summary>
        public const float ShadowMaxDistance = 140f;

        /// <summary>Tuvalde nesnenin çevresinde bırakılan boşluk (piksel).</summary>
        public const int CanvasPadding = 10;

        /// <summary>Çerçevenin iç krem alanını ortadan doldururken renk toleransı (RGB uzaklığı).</summary>
        public const float InteriorTolerance = 36f;

        /// <summary>
        /// Arayüz kitinde "renkli gölge" sınırı: zeminden her kanalda koyu (ya da eşit) ve zemine bu uzaklıktan (RGB) yakın piksel, gölge
        /// doğrultusuna uymasa da gölge sayılır. Plakaların altındaki pembe/mor yansıma ve kenardaki soluk lavanta kıymıklar böylece nesneye
        /// (opak silüete) girmez. Daha uzak (doygun) koyu pikseller (halka, koyu dolgu) nesne kalır.
        /// </summary>
        public const float TintedShadowDistance = 60f;

        /// <summary>
        /// Gölge mürekkebi: gölge bölgesindeki yarı saydam piksellerin rengi (alfa korunur). Nötr koyu kakao: color-to-alpha'nın lavanta zeminden
        /// çözdüğü doygun macenta/mor renk yerine; koyu temada parıltı, açık temada renkli leke bırakmaz.
        /// </summary>
        public static readonly Color32 ShadowInk = new Color32(36, 26, 24, 255);

        /// <summary>Düğme halkası kontrast tabanı: halka pikselleri alt sayfa yüzeyine karşı en az bu orana koyulaştırılır (WCAG 1.4.11 için 3:1 + pay).</summary>
        public const double RingTargetContrast = 3.2;

        /// <summary>Halka pikseli sayılmak için en az renklilik (max−min kanal, 0..255): beyaz parlama ve krem dolgu dokunulmaz.</summary>
        public const int RingMinChroma = 60;

        /// <summary>Halkası kontrast-normalleştirilen plakalar: telafi sayfasının üç düğmesinin normal ve basılı plakaları (hepsine aynı kural).</summary>
        public static readonly string[] RingPlates = { "btn-free", "btn-free-pressed", "btn-plain", "btn-plain-pressed" };

        private static readonly Vector3 DefaultShadowDirection = new Vector3(-0.424f, -0.72f, -0.55f).normalized;

        // ---- giriş noktaları ----

        [MenuItem("SweetSpot/Slice Art")]
        public static void Run()
        {
            string root = ProjectRoot();
            SliceTiles(root);
            SliceFrame(root);
            CopyBackground(root);
            SliceUi(root);
            AssetDatabase.Refresh();
        }

        /// <summary>-executeMethod girişi: hata olursa çıkış kodu 1.</summary>
        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[ArtSlicer] " + e);
                EditorApplication.Exit(1);
            }
        }

        public static string ProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        // ---- PNG okuma ve yazma ----

        public static Raster Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(tex, bytes, false)) throw new InvalidOperationException("PNG okunamadı: " + path);
                Color32[] px = tex.GetPixels32();
                Raster raster = new Raster(tex.width, tex.height);
                for (int y = 0; y < tex.height; y++)
                {
                    int srcRow = (tex.height - 1 - y) * tex.width;
                    for (int x = 0; x < tex.width; x++)
                    {
                        Color32 c = px[srcRow + x];
                        raster.Set(x, y, c.r, c.g, c.b, c.a);
                    }
                }

                return raster;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        public static void SavePng(Raster raster, string path)
        {
            Color32[] px = new Color32[raster.Width * raster.Height];
            for (int y = 0; y < raster.Height; y++)
            {
                int dstRow = (raster.Height - 1 - y) * raster.Width;
                for (int x = 0; x < raster.Width; x++)
                {
                    int i = raster.Index(x, y);
                    px[dstRow + x] = new Color32(raster.Data[i], raster.Data[i + 1], raster.Data[i + 2], raster.Data[i + 3]);
                }
            }

            Texture2D tex = new Texture2D(raster.Width, raster.Height, TextureFormat.RGBA32, false);
            try
            {
                tex.SetPixels32(px);
                tex.Apply(false);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // ---- zemin kaldırma çekirdeği (saf; testlenir) ----

        /// <summary>
        /// Tek renk zeminden nesneyi ayırır. <paramref name="bg"/> zemin rengi (0..255). Dönüşte her piksel için alfa ve zeminle
        /// karışmamış renk vardır; silüet nesnenin kendisidir (gölge dışarıda kalır).
        /// </summary>
        /// <param name="tintedShadows">true: zeminden her kanalda koyu ve <see cref="TintedShadowDistance"/> içindeki pikseller de gölge sayılır (arayüz kiti).</param>
        /// <param name="objectDistance">Nesne maskesine girme uzaklığı (varsayılan <see cref="ObjectDistance"/>; testler farkı sınar).</param>
        public static MatteResult Matte(Raster src, Color32 bg, bool tintedShadows = false, float objectDistance = ObjectDistance)
        {
            int w = src.Width;
            int h = src.Height;
            int n = w * h;
            byte[] p = src.Data;
            float[] dist = new float[n];
            for (int i = 0; i < n; i++)
            {
                float dr = p[i * 4] - bg.r;
                float dg = p[i * 4 + 1] - bg.g;
                float db = p[i * 4 + 2] - bg.b;
                dist[i] = Mathf.Sqrt(dr * dr + dg * dg + db * db);
            }

            Vector3 u = EstimateShadowDirection(src, bg, dist);
            bool[] obj = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (dist[i] <= objectDistance) continue;
                obj[i] = !IsShadowLike(p, i, bg, u, dist[i]) && !(tintedShadows && IsTintedShadow(p, i, bg, dist[i]));
            }

            RemoveSmallIslands(obj, w, h, MinObjectArea);

            // Silüet: kenardan 4 komşulukla erişilemeyen her şey (nesne + kapalı delikler).
            bool[] outside = new bool[n];
            int[] stack = new int[n];
            int top = 0;
            for (int x = 0; x < w; x++)
            {
                Seed(obj, outside, stack, ref top, x);
                Seed(obj, outside, stack, ref top, (h - 1) * w + x);
            }

            for (int y = 0; y < h; y++)
            {
                Seed(obj, outside, stack, ref top, y * w);
                Seed(obj, outside, stack, ref top, y * w + w - 1);
            }

            while (top > 0)
            {
                int i = stack[--top];
                int x = i % w;
                int y = i / w;
                if (x > 0) Seed(obj, outside, stack, ref top, i - 1);
                if (x < w - 1) Seed(obj, outside, stack, ref top, i + 1);
                if (y > 0) Seed(obj, outside, stack, ref top, i - w);
                if (y < h - 1) Seed(obj, outside, stack, ref top, i + w);
            }

            bool[] silhouette = new bool[n];
            for (int i = 0; i < n; i++) silhouette[i] = !outside[i];
            bool[] inner = Erode(Erode(silhouette, w, h), w, h);

            Raster result = new Raster(w, h);
            for (int i = 0; i < n; i++)
            {
                float pr = p[i * 4] / 255f;
                float pg = p[i * 4 + 1] / 255f;
                float pb = p[i * 4 + 2] / 255f;
                float a;
                float fr;
                float fg;
                float fb;
                if (inner[i])
                {
                    a = 1f;
                    fr = pr;
                    fg = pg;
                    fb = pb;
                }
                else
                {
                    ColorToAlpha(pr, pg, pb, bg.r / 255f, bg.g / 255f, bg.b / 255f, silhouette[i] && dist[i] >= BandMinDistance ? BandMinAlpha : 0f, out a, out fr, out fg, out fb);
                    // Silüet kenar bandındaki soluk pikseller (zemine yakın, parıltı/hale artığı) yumuşakça söner: kenarda ışıklı çizgi kalmaz.
                    if (silhouette[i] && dist[i] < BandMinDistance) a *= Mathf.Clamp01((dist[i] - HaloFadeFrom) / (BandMinDistance - HaloFadeFrom));
                    if (a < AlphaFloor) a = 0f;

                    // Soluk ve açık renkli, düşük alfalı kalıntı (parıltı/hale): koyu zeminde ışıklı çizgi olur, atılır. Koyu gölge kalır.
                    if (a < PaleFringeAlpha && 0.2126f * fr + 0.7152f * fg + 0.0722f * fb > PaleFringeLuma) a = 0f;
                }

                int o = i * 4;
                result.Data[o] = ToByte(fr);
                result.Data[o + 1] = ToByte(fg);
                result.Data[o + 2] = ToByte(fb);
                result.Data[o + 3] = ToByte(a);
            }

            return new MatteResult { Image = result, Silhouette = silhouette, ShadowDirection = u };
        }

        /// <summary>
        /// Color-to-alpha: piksel = a·F + (1−a)·B koşulunu sağlayan en küçük a (F her kanalda 0..1). Renk bu en küçük a'dan çözülür
        /// (zeminle karışmamış, saf nesne rengi); <paramref name="minAlpha"/> yalnız alfayı yükseltir (kenar pikseli kaybolmasın), rengi değiştirmez.
        /// </summary>
        public static void ColorToAlpha(float pr, float pg, float pb, float br, float bgc, float bb, float minAlpha,
            out float a, out float fr, out float fg, out float fb)
        {
            float raw = Mathf.Max(Need(pr, br), Mathf.Max(Need(pg, bgc), Need(pb, bb)));
            if (raw <= 1e-4f)
            {
                a = 0f;
                fr = br;
                fg = bgc;
                fb = bb;
                return;
            }

            fr = Mathf.Clamp01(br + (pr - br) / raw);
            fg = Mathf.Clamp01(bgc + (pg - bgc) / raw);
            fb = Mathf.Clamp01(bb + (pb - bb) / raw);
            a = Mathf.Max(raw, minAlpha);
        }

        private static float Need(float p, float b)
        {
            if (p > b) return b >= 1f ? 0f : (p - b) / (1f - b);
            if (p < b) return b <= 0f ? 0f : (b - p) / b;
            return 0f;
        }

        private static byte ToByte(float v)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        }

        /// <summary>Küçük, kopuk "nesne" benekleri (gölge kuyruğunun sınırdaki gürültüsü) nesne sayılmaz; 8 komşuluklu bileşen alanı eşiğin altındaysa silinir.</summary>
        private static void RemoveSmallIslands(bool[] mask, int w, int h, int minArea)
        {
            int n = w * h;
            bool[] seen = new bool[n];
            int[] stack = new int[n];
            List<int> members = new List<int>();
            for (int start = 0; start < n; start++)
            {
                if (!mask[start] || seen[start]) continue;
                members.Clear();
                int top = 0;
                stack[top++] = start;
                seen[start] = true;
                while (top > 0)
                {
                    int i = stack[--top];
                    members.Add(i);
                    int x = i % w;
                    int y = i / w;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int j = ny * w + nx;
                            if (!mask[j] || seen[j]) continue;
                            seen[j] = true;
                            stack[top++] = j;
                        }
                    }
                }

                if (members.Count >= minArea) continue;
                for (int k = 0; k < members.Count; k++) mask[members[k]] = false;
            }
        }

        private static void Seed(bool[] obj, bool[] outside, int[] stack, ref int top, int i)
        {
            if (obj[i] || outside[i]) return;
            outside[i] = true;
            stack[top++] = i;
        }

        private static bool[] Erode(bool[] mask, int w, int h)
        {
            bool[] result = new bool[mask.Length];
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (!mask[i]) continue;
                    result[i] = mask[i - 1] && mask[i + 1] && mask[i - w] && mask[i + w]
                        && mask[i - w - 1] && mask[i - w + 1] && mask[i + w - 1] && mask[i + w + 1];
                }
            }

            return result;
        }

        /// <summary>
        /// Gölge doğrultusu: nesnelerin altında zemine göre her kanalda koyulaşmış, yumuşak (komşusuna çok benzeyen) piksellerin ortalama
        /// birim vektörü. Yeterli örnek yoksa ölçülmüş varsayılan (sayfadaki vişnenin gölgesi).
        /// </summary>
        public static Vector3 EstimateShadowDirection(Raster src, Color32 bg, float[] dist)
        {
            int w = src.Width;
            int h = src.Height;
            byte[] p = src.Data;
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int y = 0; y < h - 1; y++)
            {
                for (int x = 0; x < w - 1; x++)
                {
                    int i = y * w + x;
                    float d = dist[i];
                    if (d < 12f || d > 45f) continue;
                    int o = i * 4;
                    float dr = p[o] - bg.r;
                    float dg = p[o + 1] - bg.g;
                    float db = p[o + 2] - bg.b;
                    if (dr > -2f || dg > -2f || db > -2f) continue;
                    int right = o + 4;
                    int down = o + w * 4;
                    float grad = Mathf.Abs(p[o] - p[right]) + Mathf.Abs(p[o + 1] - p[right + 1]) + Mathf.Abs(p[o + 2] - p[right + 2])
                        + Mathf.Abs(p[o] - p[down]) + Mathf.Abs(p[o + 1] - p[down + 1]) + Mathf.Abs(p[o + 2] - p[down + 2]);
                    if (grad > 8f) continue;
                    sum += new Vector3(dr, dg, db) / d;
                    count++;
                }
            }

            if (count < 300) return DefaultShadowDirection;
            return sum.normalized;
        }

        private static bool IsShadowLike(byte[] p, int i, Color32 bg, Vector3 u, float d)
        {
            if (d > ShadowMaxDistance) return false;
            int o = i * 4;
            float dr = p[o] - bg.r;
            float dg = p[o + 1] - bg.g;
            float db = p[o + 2] - bg.b;
            if (dr > 1.5f || dg > 1.5f || db > 1.5f) return false;
            Vector3 v = new Vector3(dr, dg, db);
            float par = Vector3.Dot(v, u);
            if (par <= 0f) return false;
            float perp = (v - par * u).magnitude;
            return perp <= ShadowPerpBase + ShadowPerpRatio * par;
        }

        private static bool IsTintedShadow(byte[] p, int i, Color32 bg, float d)
        {
            if (d > TintedShadowDistance) return false;
            int o = i * 4;
            return p[o] - bg.r <= 1.5f && p[o + 1] - bg.g <= 1.5f && p[o + 2] - bg.b <= 1.5f;
        }

        // ---- son işlem: gölge nötrleştirme, halka kontrastı ----

        /// <summary>
        /// Gölge bölgesini nötrleştirir. Gölge bölgesi = yarı saydam (0 &lt; alfa &lt; 255) olup 8 komşusunda hiç TAM OPAK piksel bulunmayan
        /// pikseller: nesnenin kendi kenar yumuşatması (opak pikselin hemen yanındaki tek piksel bant) dokunulmadan kalır, ondan dışarıdaki
        /// yumuşak gölge/yansıma/parıltı <see cref="ShadowInk"/> rengini alır (alfa aynen korunur). Sebep: color-to-alpha gölgeyi lavanta
        /// zeminden çözerken rengi doygun macentaya iter (yarı saydam piksellerin ortalaması #94008E gibi); koyu temada mor parıltı olur.
        /// Saf ve deterministik.
        /// </summary>
        public static void NeutralizeShadows(Raster r)
        {
            int w = r.Width;
            int h = r.Height;
            byte[] d = r.Data;
            List<int> targets = new List<int>();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte a = d[i * 4 + 3];
                    if (a == 0 || a == 255) continue;
                    bool nearOpaque = false;
                    for (int dy = -1; dy <= 1 && !nearOpaque; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            if (d[(ny * w + nx) * 4 + 3] == 255)
                            {
                                nearOpaque = true;
                                break;
                            }
                        }
                    }

                    if (!nearOpaque) targets.Add(i);
                }
            }

            foreach (int i in targets)
            {
                d[i * 4] = ShadowInk.r;
                d[i * 4 + 1] = ShadowInk.g;
                d[i * 4 + 2] = ShadowInk.b;
            }
        }

        /// <summary>Kesilmiş parçanın ortak son işlemi: gölge nötrleştirme, ardından saydam piksellere renk taşıma (bleed).</summary>
        public static void Finish(Raster r, int bleedPasses)
        {
            NeutralizeShadows(r);
            Bleed(r, bleedPasses);
        }

        /// <summary>
        /// Düğme halkası kontrast tabanı (kaynak PNG değişmez; yalnız çıktı): tam opak ve renkli (max−min ≥ <see cref="RingMinChroma"/>)
        /// her piksel, <paramref name="surface"/> rengine karşı kontrastı <see cref="RingTargetContrast"/>'in altındaysa AYNI renk tonunda
        /// koyulaştırılır: doğrusal RGB üç kanalda aynı oranla küçültülür, böylece göreli parlaklık hedefe iner (ton ve doygunluk oranı
        /// korunur). Beyaz parlama çizgileri ve krem/nane dolgu renkli olmadığından dokunulmaz; zaten yeterince koyu pikseller değişmez.
        /// Üç düğmenin bütün plakalarına aynı kural uygulanır (<see cref="RingPlates"/>). Değişen piksel sayısını döner.
        /// </summary>
        public static int NormalizeRing(Raster r, Color32 surface)
        {
            double ls = Luminance(surface.r, surface.g, surface.b);
            double target = (ls + 0.05) / RingTargetContrast - 0.05;
            int changed = 0;
            byte[] d = r.Data;
            bool[] fill = FillRegion(r);
            for (int i = 0; i < r.Width * r.Height; i++)
            {
                int o = i * 4;
                if (d[o + 3] != 255 || fill[i]) continue;
                int max = Math.Max(d[o], Math.Max(d[o + 1], d[o + 2]));
                int min = Math.Min(d[o], Math.Min(d[o + 1], d[o + 2]));
                if (max - min < RingMinChroma) continue;
                double l = Luminance(d[o], d[o + 1], d[o + 2]);
                if (l <= target) continue;
                double k = target / l;
                for (int c = 0; c < 3; c++)
                {
                    double lin = Linear(d[o + c]) * k;
                    d[o + c] = (byte)Math.Max(0, Math.Min(255, (int)Math.Floor(Srgb(lin) * 255.0)));
                }

                changed++;
            }

            return changed;
        }

        /// <summary>Dolgu taşmasında komşu iki piksel arasındaki en büyük RGB farkı (yumuşak degrade izlenir, halkaya geçişteki sıçrama durdurur).</summary>
        public const float FillStep = 10f;

        /// <summary>
        /// Plakanın dolgusu: merkezden 4 komşulu taşma; komşuya ancak tam opaksa ve rengi bulunduğu pikselden en çok <see cref="FillStep"/>
        /// (RGB) farklıysa ve merkez renginden en çok <see cref="FillReach"/> uzaktaysa geçilir. Dolgunun yumuşak degradesini izler, halkadaki
        /// ya da parlamadaki renk sıçramasında (ve degrade halkaya doğru çok uzaklaşınca) durur.
        /// Basılı nane plakasının koyu yeşil dolgusu renkli olduğu halde halka sayılmasın diye <see cref="NormalizeRing"/> bunu dışarıda bırakır.
        /// </summary>
        public static bool[] FillRegion(Raster r)
        {
            int w = r.Width;
            int h = r.Height;
            byte[] d = r.Data;
            bool[] seen = new bool[w * h];
            int[] stack = new int[w * h];
            int top = 0;
            int start = (h / 2) * w + w / 2;
            if (d[start * 4 + 3] != 255) return seen;
            seen[start] = true;
            stack[top++] = start;
            float step2 = FillStep * FillStep;
            float reach2 = FillReach * FillReach;
            while (top > 0)
            {
                int i = stack[--top];
                int x = i % w;
                int y = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                    int ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx;
                    if (seen[j] || d[j * 4 + 3] != 255) continue;
                    float dr = d[j * 4] - d[i * 4];
                    float dg = d[j * 4 + 1] - d[i * 4 + 1];
                    float db = d[j * 4 + 2] - d[i * 4 + 2];
                    if (dr * dr + dg * dg + db * db > step2) continue;
                    float cr = d[j * 4] - d[start * 4];
                    float cg = d[j * 4 + 1] - d[start * 4 + 1];
                    float cb = d[j * 4 + 2] - d[start * 4 + 2];
                    if (cr * cr + cg * cg + cb * cb > reach2) continue;
                    seen[j] = true;
                    stack[top++] = j;
                }
            }

            return seen;
        }

        /// <summary>Dolgu taşmasının merkez renginden en çok uzaklaşabileceği RGB uzaklığı (yavaş degradeyle halkaya sızmasın).</summary>
        public const float FillReach = 70f;

        /// <summary>WCAG göreli parlaklık (sRGB 0..255).</summary>
        public static double Luminance(byte r, byte g, byte b)
        {
            return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);
        }

        private static double Linear(byte v)
        {
            double c = v / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        private static double Srgb(double lin)
        {
            return lin <= 0.0031308 ? lin * 12.92 : 1.055 * Math.Pow(lin, 1.0 / 2.4) - 0.055;
        }

        // ---- taş seti ----

        /// <summary>Sprite sayfasını keser: 10 bağlı bileşen, ortak kare tuval, şeffaf zemin.</summary>
        public static void SliceTiles(string root)
        {
            Raster sheet = Load(Path.Combine(root, SheetSource));
            Color32 bg = CornerColor(sheet);
            MatteResult matte = Matte(sheet, bg);
            List<Component> parts = FindComponents(matte.Image);
            if (parts.Count != TileNames.Length)
            {
                throw new InvalidOperationException("sayfada " + TileNames.Length + " nesne beklenirdi, " + parts.Count + " bulundu");
            }

            List<Component> top = parts.FindAll(c => c.CenterY < sheet.Height / 2);
            List<Component> bottom = parts.FindAll(c => c.CenterY >= sheet.Height / 2);
            if (top.Count != 5 || bottom.Count != 5) throw new InvalidOperationException("2 satır x 5 nesne bekleniyordu: " + top.Count + " + " + bottom.Count);
            top.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));
            bottom.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));
            List<Component> ordered = new List<Component>(top);
            ordered.AddRange(bottom);

            // Silüet kutusu (nesnenin kendisi) tuvalin merkezine oturur; gölge aşağıya taşabilir.
            int half = 0;
            int[] cx = new int[ordered.Count];
            int[] cy = new int[ordered.Count];
            for (int k = 0; k < ordered.Count; k++)
            {
                RectInt sil = SilhouetteBox(matte.Silhouette, sheet.Width, ordered[k].Box);
                cx[k] = sil.x + sil.width / 2;
                cy[k] = sil.y + sil.height / 2;
                RectInt b = ordered[k].Box;
                half = Mathf.Max(half, Mathf.Max(cx[k] - b.xMin, b.xMax - cx[k]));
                half = Mathf.Max(half, Mathf.Max(cy[k] - b.yMin, b.yMax - cy[k]));
            }

            int canvas = (half + CanvasPadding) * 2;
            canvas = (canvas + 15) / 16 * 16;
            Debug.Log("[ArtSlicer] tuval " + canvas + "x" + canvas + ", gölge yönü " + matte.ShadowDirection.ToString("F3"));

            Directory.CreateDirectory(Path.Combine(root, TilesFolder));
            for (int k = 0; k < ordered.Count; k++)
            {
                Raster tile = new Raster(canvas, canvas);
                int offX = cx[k] - canvas / 2;
                int offY = cy[k] - canvas / 2;
                RectInt b = ordered[k].Box;
                for (int y = b.yMin; y < b.yMax; y++)
                {
                    for (int x = b.xMin; x < b.xMax; x++)
                    {
                        int dx = x - offX;
                        int dy = y - offY;
                        if (dx < 0 || dy < 0 || dx >= canvas || dy >= canvas) continue;
                        int s = matte.Image.Index(x, y);
                        if (matte.Image.Data[s + 3] == 0) continue;
                        tile.Set(dx, dy, matte.Image.Data[s], matte.Image.Data[s + 1], matte.Image.Data[s + 2], matte.Image.Data[s + 3]);
                    }
                }

                Finish(tile, 8);
                string path = Path.Combine(root, TilesFolder, TileNames[k] + ".png");
                SavePng(tile, path);
                Debug.Log("[ArtSlicer] " + TileNames[k] + ": kutu " + b + ", silüet merkezi (" + cx[k] + "," + cy[k] + ")");
            }

            AssetDatabase.Refresh();
        }

        /// <summary>Bir nesnenin alfa maskesindeki bağlı bileşeni (küçük kopuk parçalar en yakın büyük bileşene katılır).</summary>
        public sealed class Component
        {
            public RectInt Box;
            public int Area;
            public float CenterX => Box.x + Box.width * 0.5f;
            public float CenterY => Box.y + Box.height * 0.5f;
        }

        /// <summary>Alfa &gt;= 10 piksellerinin 8 komşuluklu bileşenleri; alanı 4000 pikselden küçükler en yakın büyüğe (60 piksel içindeyse) katılır, yoksa atılır.</summary>
        public static List<Component> FindComponents(Raster matte)
        {
            int w = matte.Width;
            int h = matte.Height;
            int[] label = new int[w * h];
            List<Component> all = new List<Component>();
            int[] stack = new int[w * h];
            for (int start = 0; start < label.Length; start++)
            {
                if (label[start] != 0 || matte.Data[start * 4 + 3] < 10) continue;
                int id = all.Count + 1;
                int top = 0;
                stack[top++] = start;
                label[start] = id;
                int minX = w;
                int minY = h;
                int maxX = -1;
                int maxY = -1;
                int area = 0;
                while (top > 0)
                {
                    int i = stack[--top];
                    int x = i % w;
                    int y = i / w;
                    area++;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            int j = ny * w + nx;
                            if (label[j] != 0 || matte.Data[j * 4 + 3] < 10) continue;
                            label[j] = id;
                            stack[top++] = j;
                        }
                    }
                }

                all.Add(new Component { Box = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1), Area = area });
            }

            List<Component> big = all.FindAll(c => c.Area >= 4000);
            foreach (Component small in all)
            {
                if (small.Area >= 4000 || small.Area < 20) continue;
                Component nearest = null;
                float best = 60f;
                foreach (Component b in big)
                {
                    float gapX = Mathf.Max(0, Mathf.Max(b.Box.xMin - small.Box.xMax, small.Box.xMin - b.Box.xMax));
                    float gapY = Mathf.Max(0, Mathf.Max(b.Box.yMin - small.Box.yMax, small.Box.yMin - b.Box.yMax));
                    float gap = Mathf.Max(gapX, gapY);
                    if (gap < best)
                    {
                        best = gap;
                        nearest = b;
                    }
                }

                if (nearest == null) continue;
                int x0 = Mathf.Min(nearest.Box.xMin, small.Box.xMin);
                int y0 = Mathf.Min(nearest.Box.yMin, small.Box.yMin);
                int x1 = Mathf.Max(nearest.Box.xMax, small.Box.xMax);
                int y1 = Mathf.Max(nearest.Box.yMax, small.Box.yMax);
                nearest.Box = new RectInt(x0, y0, x1 - x0, y1 - y0);
            }

            return big;
        }

        private static RectInt SilhouetteBox(bool[] silhouette, int width, RectInt within)
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = -1;
            int maxY = -1;
            for (int y = within.yMin; y < within.yMax; y++)
            {
                for (int x = within.xMin; x < within.xMax; x++)
                {
                    if (!silhouette[y * width + x]) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < 0) return within;
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>
        /// Saydam piksellerin RGB'sini en yakın dolu pikselin rengine taşır (alfa değişmez): çift doğrusal örneklemede kenarlar
        /// siyaha çalmasın.
        /// </summary>
        public static void Bleed(Raster r, int passes)
        {
            int w = r.Width;
            int h = r.Height;
            bool[] filled = new bool[w * h];
            for (int i = 0; i < filled.Length; i++) filled[i] = r.Data[i * 4 + 3] > 0;
            for (int pass = 0; pass < passes; pass++)
            {
                List<int> added = new List<int>();
                List<byte[]> colors = new List<byte[]>();
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (filled[i]) continue;
                        int sr = 0;
                        int sg = 0;
                        int sb = 0;
                        int c = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                                int j = ny * w + nx;
                                if (!filled[j]) continue;
                                sr += r.Data[j * 4];
                                sg += r.Data[j * 4 + 1];
                                sb += r.Data[j * 4 + 2];
                                c++;
                            }
                        }

                        if (c == 0) continue;
                        added.Add(i);
                        colors.Add(new[] { (byte)(sr / c), (byte)(sg / c), (byte)(sb / c) });
                    }
                }

                for (int k = 0; k < added.Count; k++)
                {
                    int i = added[k];
                    r.Data[i * 4] = colors[k][0];
                    r.Data[i * 4 + 1] = colors[k][1];
                    r.Data[i * 4 + 2] = colors[k][2];
                    filled[i] = true;
                }
            }
        }

        // ---- tahta çerçevesi ----

        public static void SliceFrame(string root)
        {
            Raster src = Load(Path.Combine(root, FrameSource));
            Color32 bg = CornerColor(src);
            MatteResult matte = Matte(src, bg);
            Raster img = matte.Image;
            int w = img.Width;
            int h = img.Height;

            // Ortadaki düz krem alan: ortadan doldurma (karamel kenar sınır); alfa 0. Sınırdaki piksel kremle karışık olabilir:
            // krem zemin sayılarak çözülür, karamel kenar halesiz kalır.
            int mid = (h / 2) * w + w / 2;
            Color32 cream = new Color32(src.Data[mid * 4], src.Data[mid * 4 + 1], src.Data[mid * 4 + 2], 255);
            bool[] interior = FloodFrom(src, mid, cream, InteriorTolerance);
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x;
                    if (interior[i]) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (interior[i + dy * w + dx])
                            {
                                near = true;
                                break;
                            }
                        }
                    }

                    if (!near) continue;
                    float a;
                    float fr;
                    float fg;
                    float fb;
                    ColorToAlpha(src.Data[i * 4] / 255f, src.Data[i * 4 + 1] / 255f, src.Data[i * 4 + 2] / 255f,
                        cream.r / 255f, cream.g / 255f, cream.b / 255f, 0f, out a, out fr, out fg, out fb);
                    img.Data[i * 4] = ToByte(fr);
                    img.Data[i * 4 + 1] = ToByte(fg);
                    img.Data[i * 4 + 2] = ToByte(fb);
                    img.Data[i * 4 + 3] = ToByte(Mathf.Max(a, 0.5f));
                }
            }

            for (int i = 0; i < interior.Length; i++)
            {
                if (interior[i]) img.Data[i * 4 + 3] = 0;
            }

            // Dış sınır kutusu (alfa >= 10) + 2 piksel pay: kırp.
            int minX = w;
            int minY = h;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (img.Data[(y * w + x) * 4 + 3] < 10) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            const int pad = 2;
            int x0 = Mathf.Max(0, minX - pad);
            int y0 = Mathf.Max(0, minY - pad);
            int x1 = Mathf.Min(w, maxX + 1 + pad);
            int y1 = Mathf.Min(h, maxY + 1 + pad);
            Raster cropped = new Raster(x1 - x0, y1 - y0);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int s = img.Index(x, y);
                    cropped.Set(x - x0, y - y0, img.Data[s], img.Data[s + 1], img.Data[s + 2], img.Data[s + 3]);
                }
            }

            Finish(cropped, 6);

            int ix0 = int.MaxValue;
            int iy0 = int.MaxValue;
            int ix1 = -1;
            int iy1 = -1;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    if (!interior[y * w + x]) continue;
                    if (x < ix0) ix0 = x;
                    if (x > ix1) ix1 = x;
                    if (y < iy0) iy0 = y;
                    if (y > iy1) iy1 = y;
                }
            }

            if (ix1 < 0) throw new InvalidOperationException("çerçevenin ortadaki boş alanı bulunamadı");
            FrameInsetData inset = new FrameInsetData
            {
                width = cropped.Width,
                height = cropped.Height,
                left = ix0 - x0,
                top = iy0 - y0,
                right = x1 - (ix1 + 1),
                bottom = y1 - (iy1 + 1)
            };

            Directory.CreateDirectory(Path.Combine(root, FrameFolder));
            SavePng(cropped, Path.Combine(root, FramePng));
            File.WriteAllText(Path.Combine(root, FrameInsetJson), JsonUtility.ToJson(inset, true) + "\n");
            Debug.Log("[ArtSlicer] çerçeve " + inset.width + "x" + inset.height + ", iç boşluk: sol " + inset.left + " üst " + inset.top
                + " sağ " + inset.right + " alt " + inset.bottom);
            AssetDatabase.Refresh();
        }

        private static bool[] FloodFrom(Raster src, int start, Color32 reference, float tolerance)
        {
            int w = src.Width;
            int h = src.Height;
            bool[] seen = new bool[w * h];
            int[] stack = new int[w * h];
            int top = 0;
            seen[start] = true;
            stack[top++] = start;
            float tol2 = tolerance * tolerance;
            while (top > 0)
            {
                int i = stack[--top];
                int x = i % w;
                int y = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? -1 : k == 1 ? 1 : 0);
                    int ny = y + (k == 2 ? -1 : k == 3 ? 1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int j = ny * w + nx;
                    if (seen[j]) continue;
                    float dr = src.Data[j * 4] - reference.r;
                    float dg = src.Data[j * 4 + 1] - reference.g;
                    float db = src.Data[j * 4 + 2] - reference.b;
                    if (dr * dr + dg * dg + db * db > tol2) continue;
                    seen[j] = true;
                    stack[top++] = j;
                }
            }

            return seen;
        }

        private static Color32 CornerColor(Raster r)
        {
            int i = r.Index(2, 2);
            return new Color32(r.Data[i], r.Data[i + 1], r.Data[i + 2], 255);
        }

        // ---- arka plan ----

        public static void CopyBackground(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, BackgroundFolder));
            File.Copy(Path.Combine(root, BackgroundSource), Path.Combine(root, BackgroundPng), true);
            Debug.Log("[ArtSlicer] arka plan kopyalandı: " + BackgroundPng);
            AssetDatabase.Refresh();
        }

        // ---- arayüz kiti ve logo ----

        /// <summary>Arayüz kitini keser (9 nesne, kendi boyutlarında, sıkı kırpılmış), 9-dilim kenarlarını ölçer, logoyu da ekler; ui-metrics.json yazar.</summary>
        public static void SliceUi(string root)
        {
            Raster sheet = Load(Path.Combine(root, UiSheetSource));
            Color32 bg = CornerColor(sheet);
            // Parçalar klasik maskeyle bulunur (bileşen yapısı değişmesin). Kesim "renkli gölge" maskesinden yapılır: plakaların altındaki
            // pembe/mor yansıma ve soluk lavanta kıymıklar opak silüete girmez. İSTİSNA: önizleme şeridi zeminle aynı renkte lavanta camdır
            // (gövdesi zemine 4-21 birim yakın); renkle zeminden ayrılamaz, klasik maskeyle kesilir.
            MatteResult matte = Matte(sheet, bg);
            MatteResult tinted = Matte(sheet, bg, true);
            List<Component> parts = FindComponents(matte.Image);
            if (parts.Count != UiNames.Length) throw new InvalidOperationException("arayüz kitinde " + UiNames.Length + " nesne beklenirdi, " + parts.Count + " bulundu");
            List<Component> r1 = parts.FindAll(c => c.CenterY < sheet.Height * 0.33f);
            List<Component> r2 = parts.FindAll(c => c.CenterY >= sheet.Height * 0.33f && c.CenterY < sheet.Height * 0.55f);
            List<Component> r3 = parts.FindAll(c => c.CenterY >= sheet.Height * 0.55f);
            if (r1.Count != 3 || r2.Count != 2 || r3.Count != 4) throw new InvalidOperationException("3+2+4 nesne bekleniyordu: " + r1.Count + "+" + r2.Count + "+" + r3.Count);
            List<Component> ordered = new List<Component>();
            foreach (List<Component> row in new[] { r1, r2, r3 })
            {
                row.Sort((a, b) => a.CenterX.CompareTo(b.CenterX));
                ordered.AddRange(row);
            }

            Directory.CreateDirectory(Path.Combine(root, UiFolder));
            List<UiItemData> items = new List<UiItemData>();
            Raster[] crops = new Raster[ordered.Count];
            for (int k = 0; k < ordered.Count; k++)
            {
                crops[k] = CutUiItem(UiNames[k] == "preview-bar" ? matte.Image : tinted.Image, ordered[k].Box);
                if (UiNames[k] == "preview-bar") SoftenAboveBody(crops[k]);
            }

            // Düğme halkaları alt sayfa yüzeyine (sheet-panel gövdesi; testin de kullandığı nokta) karşı kontrast tabanına getirilir.
            Raster panel = crops[Array.IndexOf(UiNames, "sheet-panel")];
            Color32 surface = SheetSurface(panel);
            for (int k = 0; k < ordered.Count; k++)
            {
                if (Array.IndexOf(RingPlates, UiNames[k]) >= 0)
                {
                    int changed = NormalizeRing(crops[k], surface);
                    Debug.Log("[ArtSlicer] " + UiNames[k] + ": halka kontrast tabanı, " + changed + " piksel koyulaştı");
                }

                SavePng(crops[k], Path.Combine(root, UiFolder, UiNames[k] + ".png"));
                items.Add(MeasureItem(UiNames[k], crops[k]));
            }

            // Logo: aynı yöntem, tek nesne, sıkı kırpma.
            Raster logoSrc = Load(Path.Combine(root, LogoSource));
            MatteResult logoMatte = Matte(logoSrc, CornerColor(logoSrc));
            List<Component> logoParts = FindComponents(logoMatte.Image);
            if (logoParts.Count != 1) throw new InvalidOperationException("logoda 1 nesne beklenirdi, " + logoParts.Count + " bulundu");
            Raster logo = Crop(logoMatte.Image, logoParts[0].Box, UiPadding);
            Finish(logo, 8);
            SavePng(logo, Path.Combine(root, UiFolder, "logo.png"));
            items.Add(new UiItemData { name = "logo", width = logo.Width, height = logo.Height });

            UiMetricsData metrics = new UiMetricsData { items = items.ToArray() };
            File.WriteAllText(Path.Combine(root, UiMetricsJson), JsonUtility.ToJson(metrics, true) + "\n");
            SyncThemeSlices(root, items);
            foreach (UiItemData it in items)
            {
                Debug.Log("[ArtSlicer] " + it.name + " " + it.width + "x" + it.height + " dilim sol " + it.left + " üst " + it.top + " sağ " + it.right + " alt " + it.bottom);
            }

            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Ölçülen dilimleri Theme.uss'e yazar: background-image'ı resource("Art/Ui/x") olan her kuralın -unity-slice-* değerleri x plakasının
        /// ölçümüyle değiştirilir (USS ile görüntü uyuşmazlığı olmasın). Testler eşleşmeyi ayrıca sınar.
        /// </summary>
        public static void SyncThemeSlices(string root, List<UiItemData> items)
        {
            string path = Path.Combine(root, "Assets/SweetSpot/View/Layout/Theme.uss");
            string text = File.ReadAllText(path);
            System.Text.RegularExpressions.Regex block = new System.Text.RegularExpressions.Regex(@"\{[^}]*\}", System.Text.RegularExpressions.RegexOptions.Singleline);
            System.Text.RegularExpressions.Regex image = new System.Text.RegularExpressions.Regex(@"background-image:\s*resource\(""Art/Ui/([\w-]+)""\)");
            text = block.Replace(text, m =>
            {
                System.Text.RegularExpressions.Match im = image.Match(m.Value);
                if (!im.Success) return m.Value;
                UiItemData item = items.Find(i => i.name == im.Groups[1].Value);
                if (item == null || item.left == 0) return m.Value;
                string body = m.Value;
                body = System.Text.RegularExpressions.Regex.Replace(body, @"-unity-slice-left:\s*\d+;", "-unity-slice-left: " + item.left + ";");
                body = System.Text.RegularExpressions.Regex.Replace(body, @"-unity-slice-top:\s*\d+;", "-unity-slice-top: " + item.top + ";");
                body = System.Text.RegularExpressions.Regex.Replace(body, @"-unity-slice-right:\s*\d+;", "-unity-slice-right: " + item.right + ";");
                body = System.Text.RegularExpressions.Regex.Replace(body, @"-unity-slice-bottom:\s*\d+;", "-unity-slice-bottom: " + item.bottom + ";");
                return body;
            });
            File.WriteAllText(path, text);
        }

        /// <summary>Arayüz parçasını kesilmiş (zemini kaldırılmış) sayfadan çıkarır: <see cref="UiPadding"/> paylı kırpma + ortak son işlem.</summary>
        public static Raster CutUiItem(Raster matteImage, RectInt box)
        {
            Raster crop = Crop(matteImage, box, UiPadding);
            Finish(crop, 8);
            return crop;
        }

        /// <summary>Gövdenin üstündeki satırlarda izin verilen en yüksek alfa (kenar yumuşatma/parıltı düzeyi; gövde kenarı bunun üstündedir).</summary>
        public const byte AboveBodyMaxAlpha = 32;

        /// <summary>
        /// Önizleme şeridi plakasının kesimi, gövdenin hemen üstündeki bir satırda (zemine yakın renkten kalan) ~50 opak kıymık bırakır; plaka
        /// 9 dilimle yatay gerilince bu kıymıklar üst kenarda kesik beyaz çizgi olur (koyu zeminde belirgin). Gövde üst satırı (orta sütunda
        /// alfa ≥ 128 olan ilk satır) bulunur, ondan önceki satırların alfası <see cref="AboveBodyMaxAlpha"/>'ya indirilir; renk değişmez.
        /// Yalnız preview-bar'a uygulanır; gövdenin kendisi ve diğer parçalar etkilenmez. İndirilen piksel sayısını döner.
        /// </summary>
        public static int SoftenAboveBody(Raster r)
        {
            int cx = r.Width / 2;
            int top = 0;
            while (top < r.Height && r.Data[r.Index(cx, top) + 3] < 128) top++;
            int changed = 0;
            for (int y = 0; y < top; y++)
            {
                for (int x = 0; x < r.Width; x++)
                {
                    int a = r.Index(x, y) + 3;
                    if (r.Data[a] <= AboveBodyMaxAlpha) continue;
                    r.Data[a] = AboveBodyMaxAlpha;
                    changed++;
                }
            }

            return changed;
        }

        /// <summary>Alt sayfa yüzeyi: sheet-panel gövdesinin (yatay orta, yüksekliğin 3/5'i) rengi; düğmeler bu zeminde durur.</summary>
        public static Color32 SheetSurface(Raster panel)
        {
            int i = panel.Index(panel.Width / 2, panel.Height * 3 / 5);
            return new Color32(panel.Data[i], panel.Data[i + 1], panel.Data[i + 2], 255);
        }

        public static Raster Crop(Raster src, RectInt box, int pad)
        {
            int x0 = Mathf.Max(0, box.xMin - pad);
            int y0 = Mathf.Max(0, box.yMin - pad);
            int x1 = Mathf.Min(src.Width, box.xMax + pad);
            int y1 = Mathf.Min(src.Height, box.yMax + pad);
            Raster result = new Raster(x1 - x0, y1 - y0);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    int i = src.Index(x, y);
                    if (src.Data[i + 3] < 10) continue;
                    result.Set(x - x0, y - y0, src.Data[i], src.Data[i + 1], src.Data[i + 2], src.Data[i + 3]);
                }
            }

            return result;
        }

        /// <summary>
        /// 9-dilim kenarlarını ölçer: soldan/sağdan, sütunun ortadaki sütundan (alfa dahil) farkı eşiğin altına inene dek sayılır; panelde üstten/alttan
        /// aynı biçimde satır farkı ölçülür. Jeton ve logo dilimlenmez (sıfır). Düğme ve çip gibi ince plakalarda üst/alt dilim yüksekliğin %40'ıdır
        /// (dikey degrade esnemez, yükseklik sabittir).
        /// </summary>
        public static UiItemData MeasureItem(string name, Raster tile)
        {
            UiItemData item = new UiItemData { name = name, width = tile.Width, height = tile.Height };
            if (name == "coin" || name == "logo") return item;
            int w = tile.Width;
            int h = tile.Height;
            int mid = w / 2;
            bool panel = name == "sheet-panel";
            // Panelde dalgalı üst kenar sütunları bozar: yan kenarlar yalnız gövde satırlarından (üstte dalga, altta köşe olmayan bant) ölçülür.
            int rowFrom = panel ? h * 45 / 100 : 0;
            int rowTo = panel ? h * 75 / 100 : h;
            int left = 0;
            for (int x = 0; x < mid; x++)
            {
                if (ColumnDifference(tile, x, mid, rowFrom, rowTo) > FlatTolerance) left = x + 1;
            }

            int right = 0;
            for (int x = w - 1; x >= mid; x--)
            {
                if (ColumnDifference(tile, x, mid, rowFrom, rowTo) > FlatTolerance) right = w - x;
            }

            // Yan dilimler simetrik: ikisinin büyüğü (sağ-sol doku farkı yüzünden küçük sapmalar dilimi eşitsiz yapmasın).
            int cap = Mathf.Min(Mathf.Max(left, right) + SlicePadding, mid - 1);
            item.left = cap;
            item.right = cap;
            if (name == "sheet-panel")
            {
                int x0 = item.left;
                int x1 = w - item.right;
                int midRow = h * 3 / 4;
                int top = 0;
                for (int y = 0; y < midRow; y++)
                {
                    if (RowDifference(tile, y, midRow, x0, x1) > FlatTolerance) top = y + 1;
                }

                int bottom = 0;
                for (int y = h - 1; y > midRow; y--)
                {
                    if (RowDifference(tile, y, midRow, x0, x1) > FlatTolerance) bottom = h - y;
                }

                item.top = Mathf.Min(top + SlicePadding, h / 2 - 1);
                item.bottom = Mathf.Min(bottom + SlicePadding, h / 2 - 1);
            }
            else
            {
                item.top = Mathf.RoundToInt(h * 0.4f);
                item.bottom = item.top;
            }

            RectInt inner = MeasureInner(tile);
            item.innerLeft = inner.xMin;
            item.innerTop = inner.yMin;
            item.innerRight = w - inner.xMax;
            item.innerBottom = h - inner.yMax;
            return item;
        }

        /// <summary>Düz iç alanın renk toleransı (RGB uzaklığı): halka, parlama ve gölge bu farkı aşar.</summary>
        public const float InnerFillTolerance = 45f;

        /// <summary>
        /// Plakanın düz iç alanı (yazının durabileceği dolgu): merkez pikselden başlayıp yatay ve dikey yönde, tam opak ve merkez dolguya
        /// RGB uzaklığı ≤ <see cref="InnerFillTolerance"/> olan bitişik piksellerin uçları. Görüntü satırı 0 üstte; dönen dikdörtgenin
        /// xMax/yMax'ı dışlayıcıdır.
        /// </summary>
        public static RectInt MeasureInner(Raster r)
        {
            int cx = r.Width / 2;
            int cy = r.Height / 2;
            int c = r.Index(cx, cy);
            byte fr = r.Data[c], fg = r.Data[c + 1], fb = r.Data[c + 2];
            int top = cy, bottom = cy, left = cx, right = cx;
            while (top > 0 && IsInnerFill(r, cx, top - 1, fr, fg, fb)) top--;
            while (bottom < r.Height - 1 && IsInnerFill(r, cx, bottom + 1, fr, fg, fb)) bottom++;
            while (left > 0 && IsInnerFill(r, left - 1, cy, fr, fg, fb)) left--;
            while (right < r.Width - 1 && IsInnerFill(r, right + 1, cy, fr, fg, fb)) right++;
            return new RectInt(left, top, right - left + 1, bottom - top + 1);
        }

        private static bool IsInnerFill(Raster r, int x, int y, byte fr, byte fg, byte fb)
        {
            int i = r.Index(x, y);
            if (r.Data[i + 3] != 255) return false;
            float dr = r.Data[i] - fr;
            float dg = r.Data[i + 1] - fg;
            float db = r.Data[i + 2] - fb;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db) <= InnerFillTolerance;
        }

        /// <summary>
        /// ui-metrics.json'u kesilmiş PNG'lerden yeniden ölçer (kaynak görselleri yeniden kesmeden): dilimler aynı kalır (ArtTests yeniden
        /// ölçümün aynı çıktığını sınar), iç alan alanları eklenir. -executeMethod SweetSpot.ViewEditor.ArtSlicer.RefreshUiMetricsBatch
        /// </summary>
        public static void RefreshUiMetrics(string root)
        {
            List<UiItemData> items = new List<UiItemData>();
            foreach (string name in UiNames) items.Add(MeasureItem(name, Load(Path.Combine(root, UiFolder, name + ".png"))));
            Raster logo = Load(Path.Combine(root, UiFolder, "logo.png"));
            items.Add(new UiItemData { name = "logo", width = logo.Width, height = logo.Height });
            UiMetricsData metrics = new UiMetricsData { items = items.ToArray() };
            File.WriteAllText(Path.Combine(root, UiMetricsJson), JsonUtility.ToJson(metrics, true) + "\n");
            AssetDatabase.Refresh();
        }

        public static void RefreshUiMetricsBatch()
        {
            try
            {
                RefreshUiMetrics(ProjectRoot());
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[ArtSlicer] " + e);
                EditorApplication.Exit(1);
            }
        }

        private static float ColumnDifference(Raster t, int x, int refX, int y0, int y1)
        {
            float sum = 0f;
            for (int y = y0; y < y1; y++) sum += PixelDifference(t, x, y, refX, y);
            return sum / Mathf.Max(1, y1 - y0);
        }

        private static float RowDifference(Raster t, int y, int refY, int x0, int x1)
        {
            float sum = 0f;
            for (int x = x0; x < x1; x++) sum += PixelDifference(t, x, y, x, refY);
            return sum / Mathf.Max(1, x1 - x0);
        }

        private static float PixelDifference(Raster t, int x, int y, int rx, int ry)
        {
            int a = t.Index(x, y);
            int b = t.Index(rx, ry);
            float aa = t.Data[a + 3] / 255f;
            float ba = t.Data[b + 3] / 255f;
            float d = Mathf.Abs(aa - ba) * 255f;
            for (int c = 0; c < 3; c++) d += Mathf.Abs(t.Data[a + c] * aa - t.Data[b + c] * ba);
            return d / 4f;
        }

        /// <summary>Hata ayıklama: tüm sprite'ları verilen düz renk üstüne dizip tek PNG yazar (Library/ArtSliceDebug).</summary>
        public static void WriteContactSheet(string root, Color32 under, string name)
        {
            int count = TileNames.Length;
            Raster first = Load(Path.Combine(root, TilesFolder, TileNames[0] + ".png"));
            int size = first.Width;
            Raster sheet = new Raster(size * 5, size * 2);
            for (int i = 0; i < sheet.Width * sheet.Height; i++)
            {
                sheet.Data[i * 4] = under.r;
                sheet.Data[i * 4 + 1] = under.g;
                sheet.Data[i * 4 + 2] = under.b;
                sheet.Data[i * 4 + 3] = 255;
            }

            for (int k = 0; k < count; k++)
            {
                Raster t = Load(Path.Combine(root, TilesFolder, TileNames[k] + ".png"));
                int ox = (k % 5) * size;
                int oy = (k / 5) * size;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int s = t.Index(x, y);
                        float a = t.Data[s + 3] / 255f;
                        int d = sheet.Index(ox + x, oy + y);
                        for (int c = 0; c < 3; c++) sheet.Data[d + c] = (byte)Mathf.RoundToInt(t.Data[s + c] * a + sheet.Data[d + c] * (1f - a));
                    }
                }
            }

            SavePng(sheet, Path.Combine(root, "Library", "ArtSliceDebug", name + ".png"));
        }

        /// <summary>Hata ayıklama: arayüz kiti, logo ve çerçeveyi alt alta, verilen düz renk üstüne dizer.</summary>
        public static void WriteUiContactSheet(string root, Color32 under, string name)
        {
            List<string> paths = new List<string>();
            foreach (string n in UiNames) paths.Add(Path.Combine(root, UiFolder, n + ".png"));
            paths.Add(Path.Combine(root, UiFolder, "logo.png"));
            paths.Add(Path.Combine(root, FramePng));
            List<Raster> rasters = paths.ConvertAll(Load);
            int width = 0;
            int height = 0;
            foreach (Raster r in rasters)
            {
                width = Mathf.Max(width, r.Width);
                height += r.Height + 12;
            }

            Raster sheet = new Raster(width + 24, height + 12);
            for (int i = 0; i < sheet.Width * sheet.Height; i++)
            {
                sheet.Data[i * 4] = under.r;
                sheet.Data[i * 4 + 1] = under.g;
                sheet.Data[i * 4 + 2] = under.b;
                sheet.Data[i * 4 + 3] = 255;
            }

            int oy = 12;
            foreach (Raster t in rasters)
            {
                for (int y = 0; y < t.Height; y++)
                {
                    for (int x = 0; x < t.Width; x++)
                    {
                        int s = t.Index(x, y);
                        float a = t.Data[s + 3] / 255f;
                        int d = sheet.Index(12 + x, oy + y);
                        for (int c = 0; c < 3; c++) sheet.Data[d + c] = (byte)Mathf.RoundToInt(t.Data[s + c] * a + sheet.Data[d + c] * (1f - a));
                    }
                }

                oy += t.Height + 12;
            }

            SavePng(sheet, Path.Combine(root, "Library", "ArtSliceDebug", name + ".png"));
        }

        [MenuItem("SweetSpot/Write Art Contact Sheets")]
        public static void WriteContactSheets()
        {
            string root = ProjectRoot();
            WriteUiContactSheet(root, new Color32(0x6B, 0x35, 0x18, 255), "ui-brown");
            WriteUiContactSheet(root, new Color32(0xF4, 0x9A, 0xC1, 255), "ui-pink");
            WriteContactSheet(root, new Color32(0x6B, 0x35, 0x18, 255), "contact-brown");
            WriteContactSheet(root, new Color32(0xFF, 0xF6, 0xEA, 255), "contact-cream");
            WriteContactSheet(root, new Color32(0xF4, 0x9A, 0xC1, 255), "contact-pink");
        }

        public static void WriteContactSheetsBatch()
        {
            try
            {
                WriteContactSheets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[ArtSlicer] " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
