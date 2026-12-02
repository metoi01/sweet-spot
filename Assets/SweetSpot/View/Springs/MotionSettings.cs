namespace SweetSpot.View.Springs
{
    /// <summary>Bir yayın neyi sürdüğü: reduced-motion açıkken konum ve ölçek anlık olur, yalnız saydamlık geçişi kalır.</summary>
    public enum Channel
    {
        Position = 0,
        Scale = 1,
        Opacity = 2
    }

    /// <summary>
    /// Hareket ayarları (saf C#): "Hareketi azalt" anahtarı ve yarıda tutmadaki hız kazancı. Tüm yaylar fiziğini buradan çözer.
    /// İşletim sistemi tercihini Unity'den okumanın yolu doğrulanamadı: anahtar oyun içindedir (tasarım belgesi §8).
    /// </summary>
    public sealed class MotionSettings
    {
        private float speedUp = 1f;

        /// <summary>Açıkken: yaylar kritik sönümlü, konum ve ölçek değişimi anlık, yalnız saydamlık geçişi kalır.</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>Yarıda tutma hız kazancı (frekans çarpanı); 1 = normal. <see cref="FeelWords.CatchUpFrequencyScale"/> ile açılır.</summary>
        public float SpeedUp
        {
            get => speedUp;
            set => speedUp = value > 0f ? value : 1f;
        }

        /// <summary>Bu kanalın değişimi anlık mı (reduced-motion açıkken Opacity dışındakiler).</summary>
        public bool IsInstant(Channel channel)
        {
            return ReducedMotion && channel != Channel.Opacity;
        }

        /// <summary>Temel fiziği güncel ayarlara göre çözer: reduced-motion → kritik sönüm; yarıda tutma → hızlandırılmış frekans.</summary>
        public SpringParams Resolve(SpringParams basis, Channel channel)
        {
            SpringParams result = ReducedMotion ? basis.Critical() : basis;
            if (speedUp != 1f) result = result.Faster(speedUp);
            return result;
        }
    }
}
