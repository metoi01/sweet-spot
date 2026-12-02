using System.Collections.Generic;
using UnityEngine;

namespace SweetSpot.View
{
    /// <summary>
    /// Oyun sanatının tek yükleme yeri (Resources/Art altı; kesici üretir). Kaynak yoksa null döner: çağıranlar yer tutucuya düşer,
    /// oyun çökmez. Yüklenenler önbelleklenir.
    /// </summary>
    public static class GameArt
    {
        public const string TilesPath = "Art/Tiles/";
        public const string UiPath = "Art/Ui/";
        public const string FramePath = "Art/Frame/board-frame";
        public const string FrameInsetPath = "Art/Frame/frame-inset";
        public const string BackgroundPath = "Art/Background/candy-sky";
        public const string UiMetricsPath = "Art/Ui/ui-metrics";

        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static FrameInsetData frameInset;
        private static UiMetricsData uiMetrics;

        public static Texture2D Tile(string name)
        {
            return Load(TilesPath + name);
        }

        public static Texture2D Ui(string name)
        {
            return Load(UiPath + name);
        }

        /// <summary>Başlık logosu; kaynak yoksa null (başlık alanı düz metin yedeğine düşer).</summary>
        public static Texture2D Logo()
        {
            return Ui("logo");
        }

        public static Texture2D Frame()
        {
            return Load(FramePath);
        }

        public static Texture2D Background()
        {
            return Load(BackgroundPath);
        }

        /// <summary>Tahta çerçevesinin iç boşluk ölçüsü (kesici ölçer); yoksa null.</summary>
        public static FrameInsetData FrameInset()
        {
            if (frameInset != null) return frameInset;
            TextAsset text = Resources.Load<TextAsset>(FrameInsetPath);
            if (text == null) return null;
            frameInset = JsonUtility.FromJson<FrameInsetData>(text.text);
            return frameInset;
        }

        /// <summary>Arayüz plakalarının boyutu ve 9-dilim kenarları (kesici ölçer); yoksa null.</summary>
        public static UiMetricsData UiMetrics()
        {
            if (uiMetrics != null) return uiMetrics;
            TextAsset text = Resources.Load<TextAsset>(UiMetricsPath);
            if (text == null) return null;
            uiMetrics = JsonUtility.FromJson<UiMetricsData>(text.text);
            return uiMetrics;
        }

        public static UiItemData UiItem(string name)
        {
            UiMetricsData metrics = UiMetrics();
            return metrics == null ? null : metrics.Find(name);
        }

        private static Texture2D Load(string path)
        {
            Texture2D cached;
            if (Textures.TryGetValue(path, out cached) && cached != null) return cached;
            Texture2D loaded = Resources.Load<Texture2D>(path);
            if (loaded != null) Textures[path] = loaded;
            return loaded;
        }
    }
}
