using System;
using UnityEngine.UIElements;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Taşların görünüşü tek yerde: oynatıcı, tahta ve arayüz taşın nasıl çizildiğini bilmez, yalnız bu arayüzden ister.
    /// Şimdi <see cref="PlaceholderTileSkin"/> düz renk + vektör şekilli yer tutucu çizer; gerçek sprite'lar geldiğinde
    /// (taş seti görseli) yalnız yeni bir skin yazılır ve <c>GameBootstrap</c>'ta değiştirilir.
    /// </summary>
    public interface ITileSkin
    {
        /// <summary>Taşın görsel öğesini üretir. Öğe ana öğeyi doldurur (position: absolute, dört kenar 0) ve işaretçiyi yakalamaz.</summary>
        VisualElement Build(TileAppearance appearance);

        /// <summary>Taşın görünümü değişti (örn. engelin canı azaldı): mevcut öğeyi günceller.</summary>
        void Refresh(VisualElement visual, TileAppearance appearance);

        /// <summary>Stil sayfasındaki özel özelliklerden (USS token) renkleri okur. Bir şey değiştiyse true.</summary>
        bool ApplyTheme(ICustomStyle style);

        /// <summary>Renkler değişince tetiklenir; öğeler kendini yeniden çizer.</summary>
        event Action Changed;
    }
}
