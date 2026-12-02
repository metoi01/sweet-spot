using NUnit.Framework;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Tests.Springs
{
    public class MotionSettingsTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void ReducedMotion_PositionAndScaleChangesAreInstant()
        {
            MotionSettings settings = new MotionSettings { ReducedMotion = true };
            MotionSpring position = new MotionSpring(settings, Channel.Position, FeelWords.Fall, 0f);
            MotionSpring scale = new MotionSpring(settings, Channel.Scale, FeelWords.Pop, 1f);
            position.Go(7f);
            scale.Go(0f);
            Assert.That(position.Value, Is.EqualTo(7f));
            Assert.That(position.AtRest, Is.True);
            Assert.That(scale.Value, Is.EqualTo(0f));
            Assert.That(scale.AtRest, Is.True);
        }

        [Test]
        public void ReducedMotion_OnlyOpacityTransitionRemains_AndItDoesNotOscillate()
        {
            MotionSettings settings = new MotionSettings { ReducedMotion = true };
            // Sekmeli bir taban fizik bile kritik sönümlü çözülür.
            MotionSpring alpha = new MotionSpring(settings, Channel.Opacity, SpringParams.FromFeel(1f, 2.6f, 0.3f), 0f, 1e-5f);
            alpha.Go(1f);
            Assert.That(alpha.AtRest, Is.False, "saydamlık geçişi anlık olmamalı");
            Assert.That(alpha.Value, Is.EqualTo(0f));
            for (int i = 0; i < 600 && !alpha.AtRest; i++)
            {
                alpha.Step(Dt);
                Assert.That(alpha.Value, Is.LessThanOrEqualTo(1f + 1e-5f), "saydamlık aştı (kritik sönüm değil)");
            }

            Assert.That(alpha.Value, Is.EqualTo(1f));
        }

        [Test]
        public void ReducedMotion_IgnoresKicksOnPositionAndScale()
        {
            MotionSettings settings = new MotionSettings { ReducedMotion = true };
            MotionSpring scale = new MotionSpring(settings, Channel.Scale, FeelWords.Pop, 1f);
            scale.Kick(5f);
            Assert.That(scale.AtRest, Is.True);
            Assert.That(scale.Velocity, Is.EqualTo(0f));
        }

        [Test]
        public void NormalMotion_AnimatesPositionWithTheSpring()
        {
            MotionSettings settings = new MotionSettings();
            MotionSpring position = new MotionSpring(settings, Channel.Position, FeelWords.Fall, 0f);
            position.Go(7f);
            Assert.That(position.AtRest, Is.False);
            Assert.That(position.Value, Is.EqualTo(0f));
            position.Step(Dt);
            Assert.That(position.Value, Is.GreaterThan(0f));
            Assert.That(position.Value, Is.LessThan(7f));
        }

        [Test]
        public void TurningReducedMotionOn_MidFlight_SnapsAtTheNextStep()
        {
            MotionSettings settings = new MotionSettings();
            MotionSpring position = new MotionSpring(settings, Channel.Position, FeelWords.Fall, 0f);
            position.Go(7f);
            position.Step(Dt);
            settings.ReducedMotion = true;
            position.Step(Dt);
            Assert.That(position.Value, Is.EqualTo(7f));
            Assert.That(position.AtRest, Is.True);
        }

        [Test]
        public void SpeedUp_KeepsVelocityAndSettlesSooner()
        {
            MotionSettings settings = new MotionSettings();
            MotionSpring spring = new MotionSpring(settings, Channel.Position, FeelWords.Fall, 0f);
            spring.Go(8f);
            for (int i = 0; i < 5; i++) spring.Step(Dt);
            float v = spring.Velocity;
            float x = spring.Value;
            settings.SpeedUp = FeelWords.CatchUpFrequencyScale;
            spring.Role(FeelWords.Fall);
            Assert.That(spring.Velocity, Is.EqualTo(v), "hızlanınca hız korunmalı");
            Assert.That(spring.Value, Is.EqualTo(x));

            float fast = TimeToRest(true);
            float slow = TimeToRest(false);
            Assert.That(fast, Is.LessThan(slow * 0.6f));
        }

        private static float TimeToRest(bool speedUp)
        {
            MotionSettings settings = new MotionSettings();
            if (speedUp) settings.SpeedUp = FeelWords.CatchUpFrequencyScale;
            MotionSpring spring = new MotionSpring(settings, Channel.Position, FeelWords.Fall, 0f);
            spring.Go(8f);
            float t = 0f;
            while (!spring.AtRest && t < 5f)
            {
                spring.Step(Dt);
                t += Dt;
            }

            return t;
        }
    }
}
