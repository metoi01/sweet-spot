using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View
{
    /// <summary>
    /// Bir arayüz öğesinin hareket gövdesi: konum (x, y), ölçek, ezilme ve saydamlık, hepsi birer yay.
    /// Hiçbir USS geçişi (transition) kullanılmaz; öğenin stili her karede yayların değerinden yazılır
    /// (translate, scale, opacity: yerleşimi tetiklemeyen dönüşüm özellikleri).
    /// Konum birimi <see cref="UnitPx"/> pikseldir (tahtada 1 birim = 1 kare).
    /// </summary>
    public sealed class ElementMotion
    {
        private readonly VisualElement element;
        private bool dirty = true;
        private float appliedX = float.NaN;
        private float appliedY = float.NaN;
        private float appliedScale = float.NaN;
        private float appliedSquash = float.NaN;
        private float appliedAlpha = float.NaN;

        public ElementMotion(VisualElement element, MotionSettings settings, float unitPx = 1f, float restRadius = 0.0005f)
        {
            this.element = element ?? throw new System.ArgumentNullException(nameof(element));
            UnitPx = unitPx;
            X = new MotionSpring(settings, Channel.Position, FeelWords.Swap, 0f, restRadius);
            Y = new MotionSpring(settings, Channel.Position, FeelWords.Swap, 0f, restRadius);
            Scale = new MotionSpring(settings, Channel.Scale, FeelWords.Pop, 1f, restRadius);
            Squash = new MotionSpring(settings, Channel.Scale, FeelWords.Squash, 0f, restRadius);
            Alpha = new MotionSpring(settings, Channel.Opacity, FeelWords.Fade, 1f, restRadius);
        }

        public MotionSpring X { get; }

        public MotionSpring Y { get; }

        /// <summary>Düzgün ölçek (1 = normal).</summary>
        public MotionSpring Scale { get; }

        /// <summary>Dikey ezilme/uzama oranı: scaleY = ölçek·(1+ezilme), scaleX = ölçek·(1−ezilme/2) (hacim yaklaşık korunur).</summary>
        public MotionSpring Squash { get; }

        public MotionSpring Alpha { get; }

        /// <summary>Konum yaylarının birimi piksel cinsinden (tahtada kare boyu).</summary>
        public float UnitPx { get; set; }

        /// <summary>Öğenin sabit (yerleşimden gelen) konumuna eklenen sabit kayma, piksel.</summary>
        public Vector2 BasePx { get; set; }

        public bool AtRest => X.AtRest && Y.AtRest && Scale.AtRest && Squash.AtRest && Alpha.AtRest;

        /// <summary>Tüm yayları ilerletir; stil gerekiyorsa yazılır. Hâlâ hareket varsa true.</summary>
        public bool Step(float dt)
        {
            bool moving = false;
            moving |= X.Step(dt);
            moving |= Y.Step(dt);
            moving |= Scale.Step(dt);
            moving |= Squash.Step(dt);
            moving |= Alpha.Step(dt);
            // Reduced-motion'da yay hedefe anında konur (Go içinde Snap) ve Step "hareket yok" der: stil yine de yeni değere yazılmalı.
            if (moving || dirty || Changed()) Apply();
            return moving;
        }

        /// <summary>Yayların güncel değerini öğenin stiline yazar.</summary>
        public void Apply()
        {
            dirty = false;
            appliedX = X.Value;
            appliedY = Y.Value;
            appliedScale = Scale.Value;
            appliedSquash = Squash.Value;
            appliedAlpha = Alpha.Value;
            float squash = Squash.Value;
            float s = Scale.Value;
            element.style.translate = new Translate(BasePx.x + X.Value * UnitPx, BasePx.y + Y.Value * UnitPx);
            element.style.scale = new Scale(new Vector3(s * (1f - squash * 0.5f), s * (1f + squash), 1f));
            element.style.opacity = Mathf.Clamp01(Alpha.Value);
        }

        private bool Changed()
        {
            return X.Value != appliedX || Y.Value != appliedY || Scale.Value != appliedScale || Squash.Value != appliedSquash || Alpha.Value != appliedAlpha;
        }

        public void MarkDirty()
        {
            dirty = true;
        }

        /// <summary>İlk yerleşim: tüm yayları verilen değerlere koyar (hareket yok).</summary>
        public void Place(float x, float y, float scale = 1f, float alpha = 1f)
        {
            X.Snap(x);
            Y.Snap(y);
            Scale.Snap(scale);
            Squash.Snap(0f);
            Alpha.Snap(alpha);
            dirty = true;
            Apply();
        }
    }
}
