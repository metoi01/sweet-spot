using System;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.View.BoardView
{
    /// <summary>Bir taşın görsel sınıfı. Görünüm davranış anahtarına bakar; yeni bir taş türü bu listeye düşmezse <see cref="Other"/> çizilir.</summary>
    public enum TileKind
    {
        Color = 0,
        Blocker = 1,
        RocketHorizontal = 2,
        RocketVertical = 3,
        Other = 4
    }

    /// <summary>
    /// Bir taşın nasıl çizileceğini söyleyen, görsel katmana özgü, değişmez özet. <see cref="ITileSkin"/> yalnız bunu görür:
    /// gerçek sprite'lar geldiğinde yalnız skin değişir, çekirdek ve oynatıcı değişmez.
    /// </summary>
    public readonly struct TileAppearance : IEquatable<TileAppearance>
    {
        public TileAppearance(TileKind kind, int colorId, int hp, int maxHp, string pieceId = null)
        {
            Kind = kind;
            PieceId = pieceId;
            ColorId = colorId;
            Hp = hp;
            MaxHp = maxHp;
        }

        public TileKind Kind { get; }

        /// <summary>Renkli taşlarda 0'dan renk kimliği, diğerlerinde -1.</summary>
        public int ColorId { get; }

        /// <summary>Çekirdeğin taş kimliği (örn. "red", "box"); sprite seçimi buna bakar. Bilinmiyorsa null.</summary>
        public string PieceId { get; }

        public int Hp { get; }

        public int MaxHp { get; }

        /// <summary>Çatlamış engel gibi hasarlı mı.</summary>
        public bool IsDamaged => Hp < MaxHp;

        public static TileAppearance From(PieceDefinition definition, in Piece piece)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            TileKind kind;
            switch (definition.BehaviorKey)
            {
                case DefaultPieces.ColorBehaviorKey: kind = TileKind.Color; break;
                case DefaultPieces.BlockerBehaviorKey: kind = TileKind.Blocker; break;
                case DefaultPieces.RocketHorizontalBehaviorKey: kind = TileKind.RocketHorizontal; break;
                case DefaultPieces.RocketVerticalBehaviorKey: kind = TileKind.RocketVertical; break;
                default: kind = definition.IsColor ? TileKind.Color : TileKind.Other; break;
            }

            return new TileAppearance(kind, definition.ColorId, piece.Hp, definition.MaxHp, definition.Id);
        }

        public bool Equals(TileAppearance other)
        {
            return Kind == other.Kind && ColorId == other.ColorId && Hp == other.Hp && MaxHp == other.MaxHp && PieceId == other.PieceId;
        }

        public override bool Equals(object obj)
        {
            return obj is TileAppearance other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((((int)Kind * 397 ^ ColorId) * 397 ^ Hp * 31 ^ MaxHp) * 31 ^ (PieceId == null ? 0 : PieceId.GetHashCode()));
        }
    }
}
