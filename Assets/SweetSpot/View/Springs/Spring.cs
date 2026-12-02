using System;

namespace SweetSpot.View.Springs
{
    /// <summary>
    /// Tek eksenli yay adımlayıcı (saf C#, Unity'ye bağlı değil). Her hareketin motoru budur: konum bir hedefe doğru
    /// m·x″ = −k·(x − hedef) − c·v denklemiyle ilerler; hareketin süresi elle seçilmez, yayın parametrelerinden çıkar.
    /// RK4, en çok 1/240 sn'lik alt adımlarla. Yeni hedef verilince konum ve HIZ korunur (yarıda tutma: hiçbir şey zıplamaz).
    /// Yerleşme enerji eşiğiyle olur: (x−hedef)² + (m/k)·v² &lt; RestRadius² olduğunda yay hedefe oturur.
    /// </summary>
    public sealed class Spring
    {
        /// <summary>Fizik alt adımı üst sınırı (240 Hz); kare süresi bundan büyükse eşit parçalara bölünür.</summary>
        public const float MaxSubStepSeconds = 1f / 240f;

        /// <summary>Takılma (hitch) kalkanı: bundan uzun kare süresi bu değere kısılır.</summary>
        public const float MaxFrameSeconds = 0.1f;

        /// <summary>Varsayılan yerleşme yarıçapı (konum birimi cinsinden).</summary>
        public const float DefaultRestRadius = 0.002f;

        private double position;
        private double velocity;
        private double target;
        private double startDistance;
        private double peakProgress;
        private bool atRest;

        public Spring(SpringParams parameters, float initial = 0f, float restRadius = DefaultRestRadius)
        {
            Params = parameters;
            RestRadius = restRadius;
            position = initial;
            target = initial;
            atRest = true;
            peakProgress = 1.0;
        }

        /// <summary>Şu anki fizik. Yarı yolda değiştirilebilir; konum ve hız korunur.</summary>
        public SpringParams Params { get; set; }

        public float RestRadius { get; set; }

        public float Position => (float)position;

        public float Velocity => (float)velocity;

        public float Target => (float)target;

        public bool AtRest => atRest;

        /// <summary>
        /// Son hedef değişikliğinden beri hedefe en çok ne kadar yaklaşıldığı (0..1, azalmaz). Bir hareketin
        /// "yeterince vardı" kapısı süreyle değil bu durumla açılır.
        /// </summary>
        public float Progress => atRest ? 1f : (float)peakProgress;

        /// <summary>Yerleşme ölçüsü: hedefe uzaklığın karesi + (m/k)·hız² (konum biriminin karesi).</summary>
        public float EnergyMetric => (float)EnergyMetricInternal();

        /// <summary>Yeni hedef: mevcut konum ve hız korunur.</summary>
        public void Retarget(float newTarget)
        {
            target = newTarget;
            startDistance = Math.Abs(position - target);
            peakProgress = startDistance <= 1e-9 ? 1.0 : 0.0;
            atRest = false;
            if (EnergyMetricInternal() < RestSquared())
            {
                Snap(newTarget);
            }
        }

        /// <summary>Konumu ve hedefi hemen verilen değere koyar, hızı sıfırlar (reduced-motion konum değişimi, ilk yerleşim).</summary>
        public void Snap(float value)
        {
            position = value;
            target = value;
            velocity = 0.0;
            startDistance = 0.0;
            peakProgress = 1.0;
            atRest = true;
        }

        /// <summary>Anlık itme: Δv = darbe / kütle. Kütle ağırlaştıkça aynı darbe daha az hız verir.</summary>
        public void Kick(float impulse)
        {
            velocity += impulse / Params.Mass;
            atRest = false;
        }

        /// <summary>Hızı doğrudan ayarlar (hızı korunan yeniden hedefleme testleri ve el yayı için).</summary>
        public void SetVelocity(float value)
        {
            velocity = value;
            if (Math.Abs(value) > 0.0) atRest = false;
        }

        /// <summary>Yayı <paramref name="dt"/> saniye ilerletir. Hâlâ hareket ediyorsa true.</summary>
        public bool Step(float dt)
        {
            if (atRest) return false;
            if (!(dt > 0f)) return true;
            if (dt > MaxFrameSeconds) dt = MaxFrameSeconds;

            int steps = (int)Math.Ceiling(dt / MaxSubStepSeconds);
            if (steps < 1) steps = 1;
            double h = dt / steps;
            for (int i = 0; i < steps; i++) Integrate(h);

            if (startDistance > 1e-9)
            {
                double progress = 1.0 - Math.Abs(position - target) / startDistance;
                if (progress > peakProgress) peakProgress = progress;
            }

            if (EnergyMetricInternal() < RestSquared())
            {
                Snap((float)target);
                return false;
            }

            return true;
        }

        private double RestSquared()
        {
            return (double)RestRadius * RestRadius;
        }

        private double EnergyMetricInternal()
        {
            double offset = position - target;
            return offset * offset + (Params.Mass / Params.Stiffness) * velocity * velocity;
        }

        private void Integrate(double h)
        {
            double k = Params.Stiffness;
            double c = Params.Damping;
            double m = Params.Mass;
            double x = position - target;
            double v = velocity;

            double a1 = (-k * x - c * v) / m;
            double x2 = x + 0.5 * h * v;
            double v2 = v + 0.5 * h * a1;
            double a2 = (-k * x2 - c * v2) / m;
            double x3 = x + 0.5 * h * v2;
            double v3 = v + 0.5 * h * a2;
            double a3 = (-k * x3 - c * v3) / m;
            double x4 = x + h * v3;
            double v4 = v + h * a3;
            double a4 = (-k * x4 - c * v4) / m;

            x += h / 6.0 * (v + 2.0 * v2 + 2.0 * v3 + v4);
            v += h / 6.0 * (a1 + 2.0 * a2 + 2.0 * a3 + a4);
            position = target + x;
            velocity = v;
        }
    }
}
