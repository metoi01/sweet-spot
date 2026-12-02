using System;
using NUnit.Framework;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Tests.Springs
{
    public class SpringTests
    {
        private const float Dt = 1f / 60f;

        private static double Closed(SpringParams p, double x0, double t)
        {
            double w = 2.0 * Math.PI * p.FrequencyHz;
            double z = p.DampingRatio;
            double wd = w * Math.Sqrt(1.0 - z * z);
            return x0 * Math.Exp(-z * w * t) * (Math.Cos(wd * t) + z / Math.Sqrt(1.0 - z * z) * Math.Sin(wd * t));
        }

        [Test]
        public void Spring_SettlesAtTargetAndComesToRest()
        {
            foreach (SpringParams p in new[] { FeelWords.Fall, FeelWords.Swap, FeelWords.Rebound, FeelWords.Panel, FeelWords.Thumb })
            {
                Spring s = new Spring(p, 0f);
                s.Retarget(10f);
                float t = 0f;
                while (!s.AtRest && t < 4f)
                {
                    s.Step(Dt);
                    t += Dt;
                }

                Assert.That(s.AtRest, Is.True, p.ToString());
                Assert.That(s.Position, Is.EqualTo(10f), p.ToString());
                Assert.That(s.Velocity, Is.EqualTo(0f), p.ToString());
            }
        }

        [Test]
        public void Spring_MatchesClosedFormSolution()
        {
            SpringParams p = FeelWords.Rebound;
            Spring s = new Spring(p, 0f, 1e-6f);
            s.Retarget(1f);
            double t = 0.0;
            for (int i = 0; i < 18; i++)
            {
                s.Step(Dt);
                t += Dt;
                double expected = 1.0 - Closed(p, 1.0, t);
                Assert.That(s.Position, Is.EqualTo((float)expected).Within(2e-4f), "t=" + t);
            }
        }

        [Test]
        public void Spring_DoesNotOvershootMoreThanTheModelPredicts()
        {
            foreach (SpringParams p in new[] { FeelWords.Fall, FeelWords.Swap, FeelWords.Rebound, FeelWords.Pop })
            {
                double z = p.DampingRatio;
                double predicted = Math.Exp(-z * Math.PI / Math.Sqrt(1.0 - z * z));
                Spring s = new Spring(p, 0f);
                s.Retarget(1f);
                float peak = 0f;
                for (int i = 0; i < 600 && !s.AtRest; i++)
                {
                    s.Step(Dt);
                    peak = Math.Max(peak, s.Position);
                }

                Assert.That(peak - 1f, Is.EqualTo((float)predicted).Within(0.004f), p.ToString());
                Assert.That(peak - 1f, Is.LessThan(0.10f), p.ToString());
            }
        }

        [Test]
        public void Spring_Oscillation_DiesOut_InTheModelsDecayEnvelope()
        {
            // Aşırı salınmaz: her tepe bir öncekinin en çok yarısı kadar (ζ 0,615 için gerçek oran e^(-πζ/√(1-ζ²)) ≈ 0,086).
            Spring s = new Spring(FeelWords.Rebound, 0f, 1e-5f);
            s.Retarget(1f);
            float previousPeak = float.MaxValue;
            float last = 0f;
            float lastDelta = 1f;
            int peaks = 0;
            for (int i = 0; i < 1200; i++)
            {
                s.Step(Dt);
                float delta = s.Position - last;
                if (lastDelta > 0f && delta <= 0f && s.Position > 1f)
                {
                    float peak = s.Position - 1f;
                    peaks++;
                    Assert.That(peak, Is.LessThan(previousPeak * 0.5f));
                    previousPeak = peak;
                }

                lastDelta = delta;
                last = s.Position;
            }

            Assert.That(peaks, Is.GreaterThanOrEqualTo(1));
            Assert.That(peaks, Is.LessThanOrEqualTo(5), "çok fazla salınım");
        }

        [Test]
        public void CriticalDamping_NeverOscillates()
        {
            // Hareketi azalt: en sekmeli yay bile kritik sönümle hedefi bir kez bile aşmaz.
            SpringParams bouncy = SpringParams.FromFeel(1f, 2.6f, 0.30f);
            SpringParams critical = bouncy.Critical();
            Assert.That(critical.DampingRatio, Is.EqualTo(1f).Within(1e-4f));
            Spring s = new Spring(critical, 0f, 1e-5f);
            s.Retarget(1f);
            float previous = 0f;
            for (int i = 0; i < 600 && !s.AtRest; i++)
            {
                s.Step(Dt);
                Assert.That(s.Position, Is.LessThanOrEqualTo(1f + 1e-5f), "hedefi aştı");
                Assert.That(s.Position, Is.GreaterThanOrEqualTo(previous - 1e-5f), "geri döndü");
                previous = s.Position;
            }
        }

        [Test]
        public void Retarget_PreservesPositionAndVelocity()
        {
            Spring s = new Spring(FeelWords.Fall, 0f);
            s.Retarget(8f);
            for (int i = 0; i < 6; i++) s.Step(Dt);
            float x = s.Position;
            float v = s.Velocity;
            Assert.That(Math.Abs(v), Is.GreaterThan(1f), "test önkoşulu: yay hareket halinde olmalı");

            s.Retarget(3f);

            Assert.That(s.Position, Is.EqualTo(x), "hedef değişince konum zıpladı");
            Assert.That(s.Velocity, Is.EqualTo(v), "hedef değişince hız sıfırlandı ya da değişti");
            s.Step(Dt);
            Assert.That(Math.Abs(s.Velocity - v), Is.LessThan(Math.Abs(v)), "hız süreksiz");
        }

        [Test]
        public void ChangingParams_MidFlight_KeepsStateContinuous()
        {
            Spring s = new Spring(FeelWords.Fall, 0f);
            s.Retarget(8f);
            for (int i = 0; i < 5; i++) s.Step(Dt);
            float x = s.Position;
            float v = s.Velocity;
            s.Params = FeelWords.Fall.Faster(FeelWords.CatchUpFrequencyScale);
            Assert.That(s.Position, Is.EqualTo(x));
            Assert.That(s.Velocity, Is.EqualTo(v));
        }

        [Test]
        public void Faster_KeepsMassAndDampingRatio_AndSettlesSooner()
        {
            SpringParams f = FeelWords.Fall.Faster(2.5f);
            Assert.That(f.Mass, Is.EqualTo(FeelWords.Fall.Mass));
            Assert.That(f.DampingRatio, Is.EqualTo(FeelWords.Fall.DampingRatio).Within(1e-4f));
            Assert.That(f.FrequencyHz, Is.EqualTo(FeelWords.Fall.FrequencyHz * 2.5f).Within(1e-3f));
            Assert.That(Settle(f), Is.LessThan(Settle(FeelWords.Fall) * 0.6f));
        }

        private static float Settle(SpringParams p)
        {
            Spring s = new Spring(p, 0f);
            s.Retarget(5f);
            float t = 0f;
            while (!s.AtRest && t < 5f)
            {
                s.Step(Dt);
                t += Dt;
            }

            return t;
        }

        [Test]
        public void Energy_NeverGrows_WhenNobodyTouchesTheSpring()
        {
            Spring s = new Spring(FeelWords.Pop, 0f, 1e-6f);
            s.Retarget(1f);
            double previous = double.MaxValue;
            for (int i = 0; i < 900 && !s.AtRest; i++)
            {
                s.Step(Dt);
                double x = s.Position - 1f;
                double e = 0.5 * FeelWords.Pop.Mass * s.Velocity * s.Velocity + 0.5 * FeelWords.Pop.Stiffness * x * x;
                Assert.That(e, Is.LessThanOrEqualTo(previous * 1.0005 + 1e-9), "enerji arttı, adım " + i);
                previous = e;
            }
        }

        [Test]
        public void Result_DoesNotDependOnFrameRate()
        {
            Spring a = new Spring(FeelWords.Swap, 0f, 1e-6f);
            Spring b = new Spring(FeelWords.Swap, 0f, 1e-6f);
            a.Retarget(1f);
            b.Retarget(1f);
            for (int i = 0; i < 12; i++) a.Step(1f / 60f);
            for (int i = 0; i < 24; i++) b.Step(1f / 120f);
            Assert.That(a.Position, Is.EqualTo(b.Position).Within(1e-3f));
            Assert.That(a.Velocity, Is.EqualTo(b.Velocity).Within(2e-2f));
        }

        [Test]
        public void Kick_GivesVelocityOverMass()
        {
            Spring light = new Spring(SpringParams.FromFeel(0.5f, 3f, 0.6f));
            Spring heavy = new Spring(SpringParams.FromFeel(2f, 3f, 0.6f));
            light.Kick(4f);
            heavy.Kick(4f);
            Assert.That(light.Velocity, Is.EqualTo(8f).Within(1e-4f));
            Assert.That(heavy.Velocity, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(light.AtRest, Is.False);
        }

        [Test]
        public void RestUsesAnEnergyThreshold_NotATimer()
        {
            Spring s = new Spring(FeelWords.Swap, 0f, 0.01f);
            s.Retarget(0.005f);
            Assert.That(s.AtRest, Is.True, "eşiğin içindeki hedef anında oturur");
            Assert.That(s.Position, Is.EqualTo(0.005f));

            s.Retarget(1f);
            Assert.That(s.AtRest, Is.False);
            Assert.That(s.EnergyMetric, Is.GreaterThan(0.01f * 0.01f));
        }

        [Test]
        public void Progress_IsMonotoneAndReachesTheGateBeforeRest()
        {
            Spring s = new Spring(FeelWords.Fall, 0f);
            s.Retarget(6f);
            float last = 0f;
            bool passedGate = false;
            for (int i = 0; i < 600 && !s.AtRest; i++)
            {
                s.Step(Dt);
                Assert.That(s.Progress, Is.GreaterThanOrEqualTo(last - 1e-6f));
                last = s.Progress;
                if (s.Progress >= 0.95f && !s.AtRest) passedGate = true;
            }

            Assert.That(passedGate, Is.True, "yay durmadan önce %95'e varmalı (Drop kapısı)");
            Assert.That(s.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void HugeFrame_IsClampedAndStaysFinite()
        {
            Spring s = new Spring(FeelWords.Swap, 0f);
            s.Retarget(100f);
            s.Step(60f);
            Assert.That(float.IsNaN(s.Position) || float.IsInfinity(s.Position), Is.False);
            Assert.That(Math.Abs(s.Position), Is.LessThan(1000f));
        }

        [Test]
        public void FromFeel_ComputesStiffnessAndDampingFromWords()
        {
            SpringParams p = SpringParams.FromFeel(3f, 1.35f, 0.74f);
            Assert.That(p.Stiffness, Is.EqualTo(215.8f).Within(0.2f));
            Assert.That(p.Damping, Is.EqualTo(37.66f).Within(0.05f));
            Assert.That(p.FrequencyHz, Is.EqualTo(1.35f).Within(1e-4f));
            Assert.That(p.DampingRatio, Is.EqualTo(0.74f).Within(1e-4f));
        }
    }
}
