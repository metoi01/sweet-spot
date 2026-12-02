using System.Collections.Generic;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Sıralı belirme: öğeler soluk ve biraz aşağıda başlar; her öğe, öncekinin saydamlık yayı yolun <see cref="Lead"/> kadarını
    /// gelince kendi yayını başlatır (domino). Gecikme/zamanlayıcı yoktur; sıra yayların durumundan çıkar.
    /// Yükseliş "yumuşak" (smooth) yayla, saydamlık "çabuk" (quick) yayla gider.
    /// </summary>
    public sealed class ChainReveal
    {
        /// <summary>Bir sonraki öğe, öncekinin saydamlığı bu orana varınca başlar.</summary>
        public const float Lead = 0.35f;

        private readonly List<ElementMotion> items = new List<ElementMotion>();
        private readonly float rise;
        private int started;

        public ChainReveal(float risePixels)
        {
            rise = risePixels;
        }

        public int Count => items.Count;

        public bool Done => started >= items.Count && AllAtRest();

        public void Add(ElementMotion item)
        {
            item.Y.Role(FeelWords.Panel);
            item.Alpha.Role(FeelWords.Fade);
            items.Add(item);
        }

        public void Clear()
        {
            items.Clear();
            started = 0;
        }

        /// <summary>Hepsini gizli başlangıç durumuna koyar (soluk, aşağıda).</summary>
        public void Reset()
        {
            started = 0;
            for (int i = 0; i < items.Count; i++) items[i].Place(0f, rise, 1f, 0f);
        }

        /// <summary>Her kare: yayları ilerletir ve sıradaki öğeyi gerektiğinde başlatır. Hareket varsa true.</summary>
        public bool Tick(float dt)
        {
            bool moving = false;
            for (int i = 0; i < items.Count; i++) moving |= items[i].Step(dt);
            while (started < items.Count && (started == 0 || items[started - 1].Alpha.Progress >= Lead))
            {
                items[started].Alpha.Go(1f);
                items[started].Y.Go(0f);
                started++;
                moving = true;
            }

            return moving || started < items.Count;
        }

        private bool AllAtRest()
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].AtRest) return false;
            }

            return true;
        }
    }
}
