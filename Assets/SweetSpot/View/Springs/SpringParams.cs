using System;

namespace SweetSpot.View.Springs
{
    /// <summary>
    /// Bir yayın fiziği: kütle, sertlik ve sönümleme. Süre ya da ease yoktur; bir hareketin ne kadar sürdüğü bu üç sayının sonucudur.
    /// Sayılar feel skill'inin kelime çevirisinden (kütle, doğal frekans, sönümleme oranı) türetilir; bkz. <see cref="FeelWords"/>.
    /// Denklem: m·x″ = −k·(x − hedef) − c·v.
    /// </summary>
    public readonly struct SpringParams : IEquatable<SpringParams>
    {
        public readonly float Mass;
        public readonly float Stiffness;
        public readonly float Damping;

        public SpringParams(float mass, float stiffness, float damping)
        {
            if (!(mass > 0f)) throw new ArgumentOutOfRangeException(nameof(mass));
            if (!(stiffness > 0f)) throw new ArgumentOutOfRangeException(nameof(stiffness));
            if (damping < 0f) throw new ArgumentOutOfRangeException(nameof(damping));
            Mass = mass;
            Stiffness = stiffness;
            Damping = damping;
        }

        /// <summary>k = m·(2πf)², c = 2ζ·√(k·m): feel'deki (kütle, frekans Hz, ζ) üçlüsünün fiziksel karşılığı.</summary>
        public static SpringParams FromFeel(float mass, float frequencyHz, float dampingRatio)
        {
            double omega = 2.0 * Math.PI * frequencyHz;
            double k = mass * omega * omega;
            double c = 2.0 * dampingRatio * Math.Sqrt(k * mass);
            return new SpringParams(mass, (float)k, (float)c);
        }

        public float FrequencyHz => (float)(Math.Sqrt(Stiffness / Mass) / (2.0 * Math.PI));

        public float DampingRatio => Damping / (2f * (float)Math.Sqrt(Stiffness * Mass));

        public float CriticalDamping => 2f * (float)Math.Sqrt(Stiffness * Mass);

        /// <summary>Aynı kütle ve sertlikte kritik sönümlü yay (ζ = 1): salınım yok. Hareketi azalt açıkken kullanılır.</summary>
        public SpringParams Critical()
        {
            return new SpringParams(Mass, Stiffness, CriticalDamping);
        }

        /// <summary>
        /// Frekansı <paramref name="frequencyScale"/> katına çıkarır (k·s², c·s): kütle ve sönümleme oranı aynı kalır,
        /// bu yüzden konum ve hız yay değişirken süreklidir. Yarıda tutmada "kalan olaylar hızlanır" böyle olur.
        /// </summary>
        public SpringParams Faster(float frequencyScale)
        {
            if (!(frequencyScale > 0f)) throw new ArgumentOutOfRangeException(nameof(frequencyScale));
            return new SpringParams(Mass, Stiffness * frequencyScale * frequencyScale, Damping * frequencyScale);
        }

        public bool Equals(SpringParams other)
        {
            return Mass == other.Mass && Stiffness == other.Stiffness && Damping == other.Damping;
        }

        public override bool Equals(object obj)
        {
            return obj is SpringParams other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((Mass.GetHashCode() * 397 ^ Stiffness.GetHashCode()) * 397 ^ Damping.GetHashCode());
        }

        public override string ToString()
        {
            return "m " + Mass.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                + " k " + Stiffness.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                + " c " + Damping.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
