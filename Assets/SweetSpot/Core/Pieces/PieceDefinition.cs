using System;

namespace SweetSpot.Core.Pieces
{
    /// <summary>
    /// Bir taş türünün verisi (değişmez). Davranış <see cref="BehaviorKey"/> ile <see cref="PieceRegistry"/>'den çözülür;
    /// yeni taş (var olan davranışla) yalnız yeni bir tanımdır.
    /// </summary>
    public sealed class PieceDefinition
    {
        /// <summary>Seviye metnindeki hedef satırlarında kullanılan ad (örn. "red", "box"); kayıtta tekil olmalıdır.</summary>
        public string Id { get; }

        /// <summary>Seviye ızgarasındaki tek karakter. '.' ve '#' ayrılmıştır, boşluk olamaz.</summary>
        public char Glyph { get; }

        public string BehaviorKey { get; }

        /// <summary>Renk kimliği (0'dan başlayan bitişik sıra); renksiz taşlarda -1.</summary>
        public int ColorId { get; }

        /// <summary>Başlangıç canı (>= 1).</summary>
        public int MaxHp { get; }

        /// <summary>Yerçekimiyle düşer mi; düşmeyen taş (engel) kendi sütununda sınır işi görür.</summary>
        public bool FallsWithGravity { get; }

        /// <summary>Oyuncu takas edebilir mi.</summary>
        public bool Swappable { get; }

        public PieceDefinition(string id, char glyph, string behaviorKey, int colorId, int maxHp, bool fallsWithGravity, bool swappable)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Id boş olamaz", nameof(id));
            if (string.IsNullOrEmpty(behaviorKey)) throw new ArgumentException("BehaviorKey boş olamaz", nameof(behaviorKey));
            if (colorId < -1) throw new ArgumentOutOfRangeException(nameof(colorId));
            if (maxHp < 1) throw new ArgumentOutOfRangeException(nameof(maxHp));
            Id = id;
            Glyph = glyph;
            BehaviorKey = behaviorKey;
            ColorId = colorId;
            MaxHp = maxHp;
            FallsWithGravity = fallsWithGravity;
            Swappable = swappable;
        }

        public bool IsColor => ColorId >= 0;
    }
}
