using UnityEngine;
using UnityEngine.UIElements;

namespace SweetSpot.View
{
    /// <summary>
    /// 9-dilimli plakaların ölçeği ve yazı yerleşimi: plakanın dilim kenarları görüntü pikselidir (USS'te); öğe boyu değişince kenarların
    /// ekrandaki kalınlığı "öğe boyu / görüntü boyu" oranıyla ölçeklenir (-unity-slice-scale). Böylece köşeler ve çerçeve her boyda aynı oranda
    /// kalır, yalnız ortadaki düz bölge esner. Hareket değildir: yerleşim ölçüsüdür, her boy değişiminde bir kez hesaplanır.
    ///
    /// Yazı yerleşimi TEK yerden: plakanın düz iç alanı (kesicinin ölçtüğü inner* kenarları; parlama, halka ve kalın alt gölge hariç)
    /// görüntünün ortasında değildir (alt kenar kalındır). Yazı öğenin ortasına konursa iç alanın altına kayar. Bu yüzden düğme ve çiplerin
    /// iç boşluğu USS'te sabit yazılmaz; <see cref="ContentPadding"/> iç alanı ölçekleyip yatayda <see cref="TextClearance"/> pay ekler.
    /// İçerik kutusu iç alanla aynı merkezdedir; yazı içerik kutusunda ortalanır (USS: align-items/justify-content center).
    /// </summary>
    public static class UiPlates
    {
        /// <summary>Yazı ile plaka halkasının iç kenarı arasında yatayda bırakılan en küçük boşluk (mantıksal px).</summary>
        public const float TextClearance = 12f;

        /// <summary>Plakanın yüksekliği sabittir (çip, düğme): ölçek = öğe yüksekliği / görüntü yüksekliği; iç boşluk iç alandan.</summary>
        public static void BindHeight(VisualElement element, string item)
        {
            element.RegisterCallback<GeometryChangedEvent>(e => FitContent(element, GameArt.UiItem(item), e.newRect.height));
        }

        /// <summary>Plakanın genişliği esas alınır (alt sayfa): ölçek = öğe genişliği / görüntü genişliği. İç boşluk USS'te kalır.</summary>
        public static void BindWidth(VisualElement element, string item)
        {
            element.RegisterCallback<GeometryChangedEvent>(e =>
            {
                UiItemData data = GameArt.UiItem(item);
                if (data == null) return;
                SetScale(element, ScaleFor(data, e.newRect.width, false));
            });
        }

        /// <summary>Verilen ölçeği doğrudan uygular (tahta çerçevesi ve şerit gibi kodla boyutlanan plakalar).</summary>
        public static void SetScale(VisualElement element, float scale)
        {
            if (scale > 0f) element.style.unitySliceScale = scale;
        }

        public static float ScaleFor(UiItemData item, float elementSize, bool byHeight)
        {
            if (item == null) return 1f;
            float source = byHeight ? item.height : item.width;
            return source <= 0f || elementSize <= 0f ? 1f : elementSize / source;
        }

        /// <summary>
        /// Yüksekliği <paramref name="height"/> olan plakada içerik kutusunun iç boşlukları (sol, üst, sağ, alt; mantıksal px): dikeyde düz iç
        /// alanın kendisi, yatayda iç alan + <see cref="TextClearance"/>. İçerik kutusunun merkezi iç alanın merkezine denk gelir.
        /// </summary>
        public static Vector4 ContentPadding(UiItemData item, float height)
        {
            if (item == null || item.height <= 0 || height <= 0f) return Vector4.zero;
            float s = height / item.height;
            return new Vector4(item.innerLeft * s + TextClearance, item.innerTop * s, item.innerRight * s + TextClearance, item.innerBottom * s);
        }

        /// <summary>Plakanın dilim ölçeğini ve içerik iç boşluğunu öğe yüksekliğinden yazar (düğme, çip).</summary>
        public static void FitContent(VisualElement element, UiItemData item, float height)
        {
            if (item == null || !(height > 0f)) return;
            SetScale(element, ScaleFor(item, height, true));
            Vector4 pad = ContentPadding(item, height);
            element.style.paddingLeft = pad.x;
            element.style.paddingTop = pad.y;
            element.style.paddingRight = pad.z;
            element.style.paddingBottom = pad.w;
        }
    }
}
