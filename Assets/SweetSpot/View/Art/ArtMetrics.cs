using System;

namespace SweetSpot.View
{
    /// <summary>Tahta çerçevesinin iç boşluk dikdörtgeni (görüntünün piksel koordinatlarında; sağ ve alt kenar boşluğu kenara uzaklıktır). Kesici ölçer ve yazar.</summary>
    [Serializable]
    public sealed class FrameInsetData
    {
        public int width;
        public int height;
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    /// <summary>
    /// Bir arayüz plakasının ya da simgesinin boyutu ve 9-dilim kenarları (piksel). Kesici ölçer ve yazar; USS dilimleri bununla eşleşmelidir.
    /// inner*: plakanın düz iç alanına (yazının durduğu dolgu; halka, parlama ve gölge hariç) her kenardan uzaklık, piksel. Yazı bu alanın
    /// ortasına konur (<see cref="UiPlates.ContentPadding"/>). Jeton ve logoda sıfırdır.
    /// </summary>
    [Serializable]
    public sealed class UiItemData
    {
        public string name;
        public int width;
        public int height;
        public int left;
        public int top;
        public int right;
        public int bottom;
        public int innerLeft;
        public int innerTop;
        public int innerRight;
        public int innerBottom;
    }

    [Serializable]
    public sealed class UiMetricsData
    {
        public UiItemData[] items = new UiItemData[0];

        public UiItemData Find(string itemName)
        {
            if (items == null) return null;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].name == itemName) return items[i];
            }

            return null;
        }
    }
}
