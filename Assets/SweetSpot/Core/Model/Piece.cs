using System;
using System.Globalization;

namespace SweetSpot.Core.Model
{
    /// <summary>
    /// Bir hücrenin içeriği. Tahta yalnız tanım kimliğini (<see cref="Type"/> = PieceRegistry sırası) ve kalan canı tutar;
    /// davranış <c>PieceRegistry</c>'den çözülür. Boş hücre ve delik özel tür değerleridir.
    /// Dikkat: <c>default(Piece)</c> geçerli bir taş (Type 0) olur; boş hücre için <see cref="Empty"/> kullanılır.
    /// </summary>
    public readonly struct Piece : IEquatable<Piece>
    {
        /// <summary>Dolum bekleyen boş hücre.</summary>
        public const int EmptyType = -1;

        /// <summary>Tahtanın parçası olmayan hücre (seviyede '#').</summary>
        public const int HoleType = -2;

        public static readonly Piece Empty = new Piece(EmptyType, 0);
        public static readonly Piece Hole = new Piece(HoleType, 0);

        public readonly int Type;
        public readonly int Hp;

        public Piece(int type, int hp)
        {
            Type = type;
            Hp = hp;
        }

        public bool IsEmpty => Type == EmptyType;

        public bool IsHole => Type == HoleType;

        /// <summary>Gerçek bir taş mı (boş değil, delik değil).</summary>
        public bool IsPiece => Type >= 0;

        public Piece WithHp(int hp)
        {
            return new Piece(Type, hp);
        }

        public bool Equals(Piece other)
        {
            return Type == other.Type && Hp == other.Hp;
        }

        public override bool Equals(object obj)
        {
            return obj is Piece other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked(Type * 397) ^ Hp;
        }

        public static bool operator ==(Piece left, Piece right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(Piece left, Piece right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return Type.ToString(CultureInfo.InvariantCulture) + ":" + Hp.ToString(CultureInfo.InvariantCulture);
        }
    }
}
