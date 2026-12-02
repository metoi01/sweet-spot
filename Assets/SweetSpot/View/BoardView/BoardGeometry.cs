using System;

namespace SweetSpot.View.BoardView
{
    /// <summary>Piksel dikdörtgeni (kart içi koordinat; saf C#).</summary>
    public readonly struct PxRect
    {
        public PxRect(float left, float top, float right, float bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public float Left { get; }

        public float Top { get; }

        public float Right { get; }

        public float Bottom { get; }
    }

    /// <summary>Şerit plakasının öğe dikdörtgeni ve dilim ölçeği (kart içi piksel); <see cref="BoardGeometry.StripPlateFor"/> üretir.</summary>
    public readonly struct StripPlate
    {
        public StripPlate(float left, float top, float width, float height, float scale, PxRect visible)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;
            Scale = scale;
            VisibleRect = visible;
        }

        public float Left { get; }

        public float Top { get; }

        public float Width { get; }

        public float Height { get; }

        /// <summary>-unity-slice-scale: öğe yüksekliği / görsel yüksekliği.</summary>
        public float Scale { get; }

        /// <summary>Plakanın GÖRÜNEN gövdesi (görselin saydam payları atılmış), kart içi piksel: öğretici halkası bunu sarar.</summary>
        public PxRect VisibleRect { get; }

        /// <summary>
        /// Sol/sağ dilim kalınlığı (görsel pikseli): görselin kendi dilimi, ama iki dilim öğeye sığmayacak kadar dar plakada
        /// (az sütun) yarım genişlikle sınırlanır; yoksa dilimler üst üste biner.
        /// </summary>
        public float SideSlice(float artSlice)
        {
            return Math.Min(artSlice, (float)Math.Floor(Width / Scale * 0.5f));
        }
    }

    /// <summary>
    /// "preview-bar.png" görselinin ölçülmüş yerleşimi (görsel pikseli; yeni görsel gelirse yeniden ölçülür, test PNG'ye karşı doğrular).
    /// Görselin çevresinde yumuşak gölge ve cam payı saydamdır: görünen pill gövdesi (alfa ≥ 128) 12..610 x 12..92 aralığındadır;
    /// altta gölge payı üsttekinden büyüktür, bu yüzden öğe dikdörtgeni ile görünen gövde aynı yer değildir.
    /// </summary>
    public static class StripArt
    {
        public const float Width = 624f;
        public const float Height = 119f;

        /// <summary>Görünen gövdenin sol kenarı (görsel pikseli).</summary>
        public const float VisibleLeft = 12f;

        /// <summary>Görünen gövdenin üst kenarı.</summary>
        public const float VisibleTop = 12f;

        /// <summary>Görünen gövdenin sağ kenarı (dışlayıcı).</summary>
        public const float VisibleRight = 611f;

        /// <summary>Görünen gövdenin alt kenarı (dışlayıcı).</summary>
        public const float VisibleBottom = 93f;

        public const float VisibleHeight = VisibleBottom - VisibleTop;

        /// <summary>
        /// Yuvarlak kapağın yatay payı: görünen sol kenardan, taş köşesinin girebileceği ilk yere (görsel pikseli). Kapağın en uç satırı
        /// kenardan 55 px içeriden başlar, ama taş köşesi (en az 6 px iç boşlukla) kenardan en az ~2 satır içeride durur; ölçülen pay bu
        /// satırlarda 33..43 px, güvenle 41. Test PNG'nin gerçek maskesiyle her boyda doğrular.
        /// </summary>
        public const float CapRun = 41f;
    }

    /// <summary>
    /// Tahtanın ölçüleri (saf C#). Tahta bir kart gibidir: üstte Açık Dolum şeridi, altında ızgara; her şey "kare" biriminde
    /// tanımlanır (kare = 1) ve piksel karşılığı <see cref="Cell"/> ile çarpılır. Duyarlı: kare boyu kullanılabilir alana sığdırılır.
    /// </summary>
    public readonly struct BoardGeometry
    {
        /// <summary>Önizleme taşının boyu (kare kesri).</summary>
        public const float StripTileScale = 0.5f;

        /// <summary>Önizleme taşlarının soluklığı: "soluk" okunur ama küçük simge cam şeritte seçilebilir kalır (0,55 masaüstünde fazla silikti).</summary>
        public const float StripTileAlpha = 0.7f;

        /// <summary>
        /// Izgaranın çevresindeki çerçevenin kalınlığı (kare kesri, her kenar). Çerçeve sanatı bu kalınlığa ölçeklenir; ızgara çerçevenin
        /// iç boşluğuna oturur. Kartın yan ve alt boşluğu da budur.
        /// </summary>
        public const float FrameBorderUnits = 0.45f;

        private const float PadUnits = FrameBorderUnits;
        private const float GapUnits = 0.1f;

        private BoardGeometry(int columns, int rows, int previewDepth, float cell)
        {
            Columns = columns;
            Rows = rows;
            PreviewDepth = previewDepth;
            Cell = cell;
        }

        public int Columns { get; }

        public int Rows { get; }

        public int PreviewDepth { get; }

        /// <summary>Bir karenin piksel boyu.</summary>
        public float Cell { get; }

        public float Pad => PadUnits * Cell;

        /// <summary>Taş ile kare kenarı arası boşluk (iki yanda toplam).</summary>
        public float Gap => Math.Max(2f, GapUnits * Cell);

        /// <summary>Şerit yüksekliği (kare biriminde): derinlik P için 0,35 + 0,55·P; önizleme kapalıyken ince bir pay.</summary>
        public static float StripUnits(int previewDepth)
        {
            return previewDepth > 0 ? 0.35f + 0.55f * previewDepth : 0.3f;
        }

        public float StripHeight => StripUnits(PreviewDepth) * Cell;

        /// <summary>Kartın piksel genişliği.</summary>
        public float Width => Columns * Cell + 2f * Pad;

        /// <summary>Kartın piksel yüksekliği.</summary>
        public float Height => (Rows + StripUnits(PreviewDepth)) * Cell + 2f * Pad;

        /// <summary>Izgaranın sol üst köşesinin kart içindeki piksel konumu.</summary>
        public float OriginX => Pad;

        public float OriginY => Pad + StripHeight;

        /// <summary>
        /// Verilen alana sığan en büyük tam piksel kare boyuyla ölçüleri kurar. Alan çok küçükse en az 8 piksel.
        /// </summary>
        public static BoardGeometry Fit(int columns, int rows, int previewDepth, float availableWidth, float availableHeight)
        {
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows < 1) throw new ArgumentOutOfRangeException(nameof(rows));
            if (previewDepth < 0) throw new ArgumentOutOfRangeException(nameof(previewDepth));
            float byWidth = availableWidth / (columns + 2f * PadUnits);
            float byHeight = availableHeight / (rows + StripUnits(previewDepth) + 2f * PadUnits);
            float cell = (float)Math.Floor(Math.Min(byWidth, byHeight));
            if (!(cell >= 8f)) cell = 8f;
            return new BoardGeometry(columns, rows, previewDepth, cell);
        }

        /// <summary>
        /// Önizleme yuvasının taş merkezi (kare birimi, ızgaranın üst kenarına göre): s = 0 tahtaya en yakın. Şerit çerçevenin üstündedir:
        /// ızgaranın üstünde önce çerçeve kalınlığı, sonra şerit gelir.
        /// </summary>
        public static float StripSlotCenterY(int slot)
        {
            return -(FrameBorderUnits + 0.45f + 0.55f * slot);
        }

        /// <summary>Önizleme yuvasındaki taşın sol üst köşe konumu (kare birimi; taş tam boyda çizilir, ölçek 0,5 ile küçülür).</summary>
        public static float StripSlotOriginY(int slot)
        {
            return StripSlotCenterY(slot) - 0.5f;
        }

        /// <summary>Önizleme taşının ekrandaki kenar uzunluğu (piksel): taş (kare − aralık) boyunda çizilir, merkezinden <see cref="StripTileScale"/> ile küçülür.</summary>
        public float StripTileExtent => Math.Max(1f, Cell - Gap) * StripTileScale;

        /// <summary>Şerit taşının kart içindeki dikdörtgeni (piksel): sütun c, yuva s (0 = tahtaya en yakın). Taş kendi sütununun üstünde ortalıdır.</summary>
        public PxRect StripTileRect(int column, int slot)
        {
            float cx = OriginX + (column + 0.5f) * Cell;
            float cy = OriginY + StripSlotCenterY(slot) * Cell;
            float half = StripTileExtent * 0.5f;
            return new PxRect(cx - half, cy - half, cx + half, cy + half);
        }

        /// <summary>
        /// Plakanın görünen kenarı ile taşlar arasındaki iç boşluk (piksel): en az 6 px, kare büyüdükçe 0,2 kare. Daha dar olamaz:
        /// yuvarlak kapağın köşesi taşın köşesine ancak taş kenardan yeterince içerideyse yetişir. Şerit alanına (0,225 kare) sığmak
        /// için de küçük karelerde onunla sınırlanır.
        /// </summary>
        public float StripInset => Math.Min(Math.Max(6f, 0.2f * Cell), 0.22f * Cell);

        /// <summary>Kapak payına eklenen sabit boşluk (piksel): taşın köşesi kapağın kenarına bu kadar yaklaşmasın.</summary>
        public const float StripCapSlackPx = 4f;

        /// <summary>
        /// Şerit plakasını taşlara göre kurar (şerit derinliği 0 ise anlamsız). Plakanın GÖRÜNEN gövdesi (görselin saydam payları atılmış)
        /// önce taşların sınır kutusundan her kenarda <see cref="StripInset"/> kadar büyütülerek bulunur; yan uçlarda yuvarlak kapak
        /// payı (<see cref="StripArt.CapRun"/>) eklenir; sonra görselin saydam payları geri eklenip öğe dikdörtgeni ve dilim ölçeği çıkar.
        /// </summary>
        public StripPlate StripPlateFor()
        {
            PxRect first = StripTileRect(0, 0);
            PxRect last = StripTileRect(Columns - 1, 0);
            PxRect farthest = StripTileRect(0, Math.Max(0, PreviewDepth - 1));
            float inset = StripInset;
            float visibleTop = farthest.Top - inset;
            float visibleBottom = first.Bottom + inset;
            float scale = (visibleBottom - visibleTop) / StripArt.VisibleHeight;
            float run = StripArt.CapRun * scale + StripCapSlackPx;
            float visibleLeft = Math.Max(0f, first.Left - run);
            float visibleRight = Math.Min(Width, last.Right + run);
            float left = visibleLeft - StripArt.VisibleLeft * scale;
            float top = visibleTop - StripArt.VisibleTop * scale;
            float width = visibleRight - visibleLeft + (StripArt.VisibleLeft + StripArt.Width - StripArt.VisibleRight) * scale;
            return new StripPlate((float)Math.Round(left), (float)Math.Round(top), (float)Math.Round(width), (float)Math.Round(StripArt.Height * scale), scale,
                new PxRect(visibleLeft, visibleTop, visibleRight, visibleBottom));
        }

        /// <summary>Kart içi piksel konumunun hangi hücreye düştüğü; ızgara dışındaysa false.</summary>
        public bool TryCellAt(float px, float py, out int row, out int column)
        {
            float gx = (px - OriginX) / Cell;
            float gy = (py - OriginY) / Cell;
            column = (int)Math.Floor(gx);
            row = (int)Math.Floor(gy);
            return gx >= 0f && gy >= 0f && column < Columns && row < Rows;
        }
    }
}
