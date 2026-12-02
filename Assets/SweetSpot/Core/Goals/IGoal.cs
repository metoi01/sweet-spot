using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Goals
{
    /// <summary>
    /// Seviye hedefi. Hedef birimleri türler arasında karşılaştırılamaz (renk toplama ile engel temizleme aynı ölçekte değildir).
    /// Hedef, yok olan taşları sayar (eşleşme, booster ya da engel hasarıyla).
    /// </summary>
    public interface IGoal
    {
        /// <summary>Gereken miktar (>= 1).</summary>
        int Target { get; }

        /// <summary>Şimdiye dek sayılan miktar (Target'ı aşabilir).</summary>
        int Progress { get; }

        /// <summary>Kalan birim: max(0, Target - Progress).</summary>
        int Remaining { get; }

        bool IsComplete { get; }

        /// <summary>Yok olan taşı bildirir; ilerleme değiştiyse true.</summary>
        bool OnPieceDestroyed(in Piece piece, PieceDefinition definition);

        /// <summary>İlerlemesi sıfırlanmamış bağımsız kopya.</summary>
        IGoal Clone();

        /// <summary>İlerlemesi sıfırlanmış kopya (seviye şablonundan oturum hedefi üretmek için).</summary>
        IGoal CreateFresh();
    }
}
