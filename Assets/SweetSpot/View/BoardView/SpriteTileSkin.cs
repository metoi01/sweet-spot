using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Pieces;

namespace SweetSpot.View.BoardView
{
    /// <summary>Boş delik hücresinin sanatını da çizebilen skin (isteğe bağlı genişletme; yoksa tahta hücreyi boş bırakır).</summary>
    public interface IHoleArt
    {
        VisualElement BuildHole();
    }

    /// <summary>
    /// Gerçek taş sanatı: taş kimliğinden (çekirdeğin PieceDefinition.Id'si) sprite'a eşleme. Kırmızı vişne, mavi kristal, sarı limon, mor jöle,
    /// yeşil nane; kutu (hasarlıysa çatlak); iki roket; delik. Tanınmayan kimlik ya da eksik sprite için güvenli yedek: yer tutucu skin.
    /// Görünüm çekirdeğin kimliklerine bağlıdır, çekirdek görünümü bilmez. Hareket TileView'dadır (yay); bu sınıf yalnız resim seçer.
    /// </summary>
    public sealed class SpriteTileSkin : ITileSkin, IHoleArt
    {
        public const string Cherry = "cherry";
        public const string Crystal = "crystal";
        public const string Lemon = "lemon";
        public const string Jelly = "jelly";
        public const string Mint = "mint";
        public const string Gift = "gift";
        public const string GiftCracked = "gift-cracked";
        public const string RocketH = "rocket-h";
        public const string RocketV = "rocket-v";
        public const string Hole = "hole";

        /// <summary>Çekirdekte tanımlı olmayan, yalnız görünümün bildiği delik kimliği.</summary>
        public const string HoleId = "hole";

        /// <summary>Sprite tuvali hücreden bu kadar taşar (yüzde, her kenar): tuvaldeki boşluk ve gölge hücreye sığsın, nesne hücreyi doldursun.</summary>
        public const float BleedPercent = 10f;

        private static readonly string[] ByColorId = { Cherry, Mint, Crystal, Lemon, Jelly };

        private readonly PlaceholderTileSkin fallback = new PlaceholderTileSkin();

        public event Action Changed
        {
            add { fallback.Changed += value; }
            remove { fallback.Changed -= value; }
        }

        /// <summary>Taşın sprite adı (Resources/Art/Tiles); eşlenemezse null.</summary>
        public static string SpriteKey(TileAppearance a)
        {
            if (!string.IsNullOrEmpty(a.PieceId))
            {
                switch (a.PieceId)
                {
                    case DefaultPieces.RedId: return Cherry;
                    case DefaultPieces.GreenId: return Mint;
                    case DefaultPieces.BlueId: return Crystal;
                    case DefaultPieces.YellowId: return Lemon;
                    case DefaultPieces.PurpleId: return Jelly;
                    case DefaultPieces.BoxId: return a.IsDamaged ? GiftCracked : Gift;
                    case DefaultPieces.RocketHorizontalId: return RocketH;
                    case DefaultPieces.RocketVerticalId: return RocketV;
                    case HoleId: return Hole;
                    default: return null;
                }
            }

            switch (a.Kind)
            {
                case TileKind.Color: return a.ColorId >= 0 && a.ColorId < ByColorId.Length ? ByColorId[a.ColorId] : null;
                case TileKind.Blocker: return a.IsDamaged ? GiftCracked : Gift;
                case TileKind.RocketHorizontal: return RocketH;
                case TileKind.RocketVertical: return RocketV;
                default: return null;
            }
        }

        public VisualElement Build(TileAppearance appearance)
        {
            Texture2D texture = TextureOf(appearance);
            if (texture == null) return fallback.Build(appearance);
            SpriteElement element = new SpriteElement();
            element.Show(texture);
            return element;
        }

        public void Refresh(VisualElement visual, TileAppearance appearance)
        {
            SpriteElement element = visual as SpriteElement;
            if (element == null)
            {
                fallback.Refresh(visual, appearance);
                return;
            }

            Texture2D texture = TextureOf(appearance);
            if (texture != null) element.Show(texture);
        }

        public bool ApplyTheme(ICustomStyle style)
        {
            return fallback.ApplyTheme(style);
        }

        public VisualElement BuildHole()
        {
            Texture2D texture = GameArt.Tile(Hole);
            if (texture == null) return null;
            SpriteElement element = new SpriteElement();
            element.Show(texture);
            return element;
        }

        private static Texture2D TextureOf(TileAppearance a)
        {
            string key = SpriteKey(a);
            return key == null ? null : GameArt.Tile(key);
        }

        /// <summary>Tek sprite: hücreyi dolduran, oranı koruyan (contain) arka plan görüntüsü; işaretçiyi yakalamaz.</summary>
        internal sealed class SpriteElement : VisualElement
        {
            public SpriteElement()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = Length.Percent(-BleedPercent);
                style.right = Length.Percent(-BleedPercent);
                style.top = Length.Percent(-BleedPercent);
                style.bottom = Length.Percent(-BleedPercent);
                style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            }

            public Texture2D Texture { get; private set; }

            public void Show(Texture2D texture)
            {
                Texture = texture;
                style.backgroundImage = new StyleBackground(texture);
            }
        }
    }
}
