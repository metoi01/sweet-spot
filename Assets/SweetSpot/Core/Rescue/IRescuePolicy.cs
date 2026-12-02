namespace SweetSpot.Core.Rescue
{
    /// <summary>
    /// Hamle bitmiş ve hedef tamamlanmamışken, deneme başına en çok bir kez sorulur.
    /// Saf fonksiyon: aynı bağlam, aynı teklif. Tahtaya, tohuma, RNG'ye, saate erişmez.
    /// Ücretli devamı kaldıramaz; o GameSession akışının sabit adımıdır.
    /// </summary>
    public interface IRescuePolicy
    {
        string Name { get; }

        RescueOffer Decide(in RescueContext context);
    }

    /// <summary>Oyuncu sinyalleri (hayal kırıklığı puanı). Gerçek oyunda analitik sinyalle değişebilir.</summary>
    public interface IPlayerSignals
    {
        /// <returns>0-100 arası puan.</returns>
        int FrustrationScore(int consecutiveLossesOverall, int nearMissLossesInWindow);
    }
}
