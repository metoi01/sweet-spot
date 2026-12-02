namespace SweetSpot.View.Springs
{
    /// <summary>
    /// Bir yay + kanalı + ayarlar: arayüz öğelerinin her hareketi bundan geçer. Reduced-motion ve yarıda tutma hız kazancı
    /// burada uygulanır, böylece hiçbir çağıran bu iki kuralı ayrı ayrı hatırlamak zorunda kalmaz.
    /// </summary>
    public sealed class MotionSpring
    {
        private readonly MotionSettings settings;
        private readonly Spring spring;
        private SpringParams basis;

        public MotionSpring(MotionSettings settings, Channel channel, SpringParams basis, float initial = 0f,
            float restRadius = Spring.DefaultRestRadius)
        {
            this.settings = settings ?? throw new System.ArgumentNullException(nameof(settings));
            Channel = channel;
            this.basis = basis;
            spring = new Spring(settings.Resolve(basis, channel), initial, restRadius);
        }

        public Channel Channel { get; }

        public float Value => spring.Position;

        public float Velocity => spring.Velocity;

        public float Target => spring.Target;

        public bool AtRest => spring.AtRest;

        public float Progress => spring.Progress;

        public SpringParams Basis => basis;

        /// <summary>Bu yayın rolünü (fiziğini) değiştirir; konum ve hız korunur.</summary>
        public void Role(SpringParams newBasis)
        {
            basis = newBasis;
            spring.Params = settings.Resolve(basis, Channel);
        }

        /// <summary>Yeni hedef: hareket yay ile gider; reduced-motion açıkken anlık oturur (Opacity hariç).</summary>
        public void Go(float target)
        {
            if (settings.IsInstant(Channel))
            {
                spring.Snap(target);
                return;
            }

            spring.Params = settings.Resolve(basis, Channel);
            spring.Retarget(target);
        }

        /// <summary>Değeri hemen koyar (ilk yerleşim).</summary>
        public void Snap(float value)
        {
            spring.Snap(value);
        }

        /// <summary>Anlık itme (Δv = darbe/kütle). Reduced-motion açıkken konum ve ölçek itmeleri yok sayılır.</summary>
        public void Kick(float impulse)
        {
            if (settings.IsInstant(Channel)) return;
            spring.Params = settings.Resolve(basis, Channel);
            spring.Kick(impulse);
        }

        /// <summary>Yayı ilerletir (güncel ayarlarla). Hâlâ hareket ediyorsa true.</summary>
        public bool Step(float dt)
        {
            if (spring.AtRest) return false;
            if (settings.IsInstant(Channel))
            {
                spring.Snap(spring.Target);
                return false;
            }

            spring.Params = settings.Resolve(basis, Channel);
            return spring.Step(dt);
        }
    }
}
