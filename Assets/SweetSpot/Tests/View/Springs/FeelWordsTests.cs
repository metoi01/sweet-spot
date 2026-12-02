using NUnit.Framework;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Tests.Springs
{
    /// <summary>
    /// Kelime tablosu feel skill'inin Feel.words çıktısıyla (2026-11-29, node ile alındı) birebir uyuşmalı.
    /// Tablo satırı: kelime, kütle, sertlik k, sönümleme c.
    /// </summary>
    public class FeelWordsTests
    {
        private static void Check(string word, SpringParams p, float mass, float k, float c)
        {
            Assert.That(p.Mass, Is.EqualTo(mass).Within(mass * 1e-3f), word + " kütle");
            Assert.That(p.Stiffness, Is.EqualTo(k).Within(k * 1e-3f), word + " k");
            Assert.That(p.Damping, Is.EqualTo(c).Within(c * 1e-3f), word + " c");
        }

        [Test]
        public void WordTable_MatchesFeelWords()
        {
            Check("solid, snappy (Fall)", FeelWords.Fall, 2f, 590.5971f, 58.4265f);
            Check("snappy (Swap)", FeelWords.Swap, 1f, 456.3705f, 35.0350f);
            Check("bouncy, tight (Rebound)", FeelWords.Rebound, 1f, 397.9424f, 24.5366f);
            Check("crisp (Vanish)", FeelWords.Vanish, 1f, 570.0684f, 43.9320f);
            Check("light (Pop)", FeelWords.Pop, 0.45f, 159.8876f, 10.5181f);
            Check("smooth (Panel)", FeelWords.Panel, 1f, 127.9101f, 22.6195f);
            Check("stiff, snappy (Press)", FeelWords.Press, 1f, 617.4425f, 42.7392f);
            Check("quick (Fade)", FeelWords.Fade, 1f, 511.6403f, 42.9770f);
            Check("weighty (Thumb)", FeelWords.Thumb, 2.6f, 230.9487f, 38.2269f);
        }

        [Test]
        public void ReadsAsTheWords_FallIsHeavyButAgile_PressIsShortAndHard_PanelIsSoft()
        {
            Assert.That(FeelWords.Fall.Mass, Is.GreaterThan(FeelWords.Swap.Mass), "ağır");
            Assert.That(FeelWords.Fall.FrequencyHz, Is.GreaterThan(2f), "çevik: 2 Hz üstü");
            Assert.That(FeelWords.Fall.DampingRatio, Is.GreaterThan(0.8f), "taş yığına gömülmez");
            Assert.That(FeelWords.Press.FrequencyHz, Is.GreaterThan(3.5f), "kısa ve sert: yüksek frekans");
            Assert.That(FeelWords.Panel.FrequencyHz, Is.LessThan(2f), "yumuşak: düşük frekans");
            Assert.That(FeelWords.Panel.DampingRatio, Is.EqualTo(1f).Within(1e-3f), "yumuşak: aşımsız");
        }
    }
}
