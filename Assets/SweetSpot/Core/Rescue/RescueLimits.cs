namespace SweetSpot.Core.Rescue
{
    /// <summary>Telafi sınırları. Tüm değerler VARSAYIM (tasarım belgesi §4); sonuçlar bunlara göre okunmalıdır.</summary>
    public static class RescueLimits
    {
        /// <summary>Tek bir telafinin verebileceği en çok ek hamle.</summary>
        public const int MaxExtraMoves = 5;

        /// <summary>Deneme başına en çok telafi sayısı: oturum, politikaya bir denemede en çok bu kadar kez sorar (tek doğruluk kaynağı).</summary>
        public const int MaxRescuesPerAttempt = 1;

        /// <summary>Deneme penceresi (son kaç denemeye bakılır).</summary>
        public const int Window = 10;

        /// <summary>Pencere başına en çok ücretsiz telafi.</summary>
        public const int MaxFreeRescuesPerWindow = 2;

        /// <summary>k: kıl payı eşiği (kalan hedef birimi).</summary>
        public const int NearMissUnits = 3;

        /// <summary>Hayal kırıklığı eşiği (0-100 ölçeğinde).</summary>
        public const int FrustrationThreshold = 50;
    }
}
