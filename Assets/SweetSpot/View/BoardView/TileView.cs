using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.View.Springs;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Tahtadaki tek taşın görünümü: yayla sürülen bir <see cref="VisualElement"/>. Konum "kare" biriminde (sütun, satır; sol üst köşe),
    /// piksel karşılığı <see cref="BoardGeometry"/>'den gelir. Taş hareketinin tamamı yaydan: düşme, takas, doğma, küçülüp kaybolma;
    /// inişte darbe hızı kütleyle bölünüp dikey ezilmeye çevrilir.
    /// </summary>
    public sealed class TileView : VisualElement
    {
        private const float ImpactMinSpeed = 3f;
        private const float VanishPopImpulse = 0.9f;
        private const float DamagePopImpulse = 0.8f;

        private readonly ITileSkin skin;
        private readonly MotionSettings settings;
        private VisualElement visual;
        private float peakFallSpeed;

        public TileView(Piece piece, TileAppearance appearance, ITileSkin skin, MotionSettings settings)
        {
            this.skin = skin ?? throw new ArgumentNullException(nameof(skin));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Piece = piece;
            Appearance = appearance;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0;
            style.top = 0;
            Motion = new ElementMotion(this, settings);
            visual = skin.Build(appearance);
            Add(visual);
        }

        /// <summary>Hareket gövdesi: x, y (kare), ölçek, ezilme, saydamlık yayları.</summary>
        public ElementMotion Motion { get; }

        /// <summary>Bu görünümün temsil ettiği çekirdek taşı (tür ve can).</summary>
        public Piece Piece { get; private set; }

        public TileAppearance Appearance { get; private set; }

        /// <summary>Hücrede durması gereken konum (kare birimi).</summary>
        public Vector2 TargetCell => new Vector2(Motion.X.Target, Motion.Y.Target);

        /// <summary>Ölü taş: yok olma hareketi başladı, tahtadan çıkmış, hareket bitince öğe kaldırılır.</summary>
        public bool IsDying { get; private set; }

        /// <summary>Kare boyutunu ve aralığı uygular: öğe (kare − aralık) büyüklüğünde, karenin ortasında durur.</summary>
        public void SetMetrics(float cell, float gap, Vector2 originPx)
        {
            float size = Mathf.Max(1f, cell - gap);
            style.width = size;
            style.height = size;
            Motion.UnitPx = cell;
            Motion.BasePx = originPx + new Vector2(gap * 0.5f, gap * 0.5f);
            Motion.MarkDirty();
        }

        /// <summary>Taşın çekirdekteki hâli değişti (can azaldı vb.): görünümü günceller.</summary>
        public void SetPiece(Piece piece, TileAppearance appearance)
        {
            Piece = piece;
            Appearance = appearance;
            skin.Refresh(visual, appearance);
        }

        /// <summary>İlk yerleşim, hareketsiz.</summary>
        public void PlaceAt(float x, float y, float scale = 1f, float alpha = 1f)
        {
            Motion.Place(x, y, scale, alpha);
        }

        /// <summary>Hücreye gider: konum yayı verilen rolle yeni hedefe yönelir, mevcut konum ve hız korunur.</summary>
        public void MoveTo(float x, float y, SpringParams role)
        {
            Motion.X.Role(role);
            Motion.Y.Role(role);
            if (y > Motion.Y.Value) peakFallSpeed = 0f;
            Motion.X.Go(x);
            Motion.Y.Go(y);
        }

        /// <summary>Ölçek ve saydamlık hedefleri (doğma: küçükten büyüğe, soluktan tama).</summary>
        public void GrowTo(float scale, float alpha, SpringParams scaleRole)
        {
            Motion.Scale.Role(scaleRole);
            Motion.Scale.Go(scale);
            Motion.Alpha.Go(alpha);
        }

        /// <summary>Hafif bir "pop": ölçek yayına darbe (booster doğuşu, hasar sarsıntısı, seçili taşın kalkışı).</summary>
        public void Pop(float impulse)
        {
            Motion.Scale.Role(FeelWords.Pop);
            Motion.Scale.Kick(impulse);
        }

        /// <summary>Hasar sarsıntısı (çatlayan engel).</summary>
        public void Shake()
        {
            Pop(DamagePopImpulse);
        }

        /// <summary>
        /// Geçersiz takas: taş verilen yönde (kare/sn) itilir; konum hedefi değişmez, yay geri getirir.
        /// Reduced-motion açıkken itme yok sayılır (konum değişimi anlık kuralı).
        /// </summary>
        public void Nudge(float vx, float vy)
        {
            Motion.X.Role(FeelWords.Rebound);
            Motion.Y.Role(FeelWords.Rebound);
            Motion.X.Kick(vx * FeelWords.Rebound.Mass);
            Motion.Y.Kick(vy * FeelWords.Rebound.Mass);
        }

        /// <summary>Yok olma: küçük bir şişme darbesi, sonra ölçek ve saydamlık sıfıra. Reduced-motion açıkken yalnız saydamlık kalır.</summary>
        public void Vanish(bool big)
        {
            IsDying = true;
            if (!settings.ReducedMotion)
            {
                Motion.Scale.Role(FeelWords.Vanish);
                Motion.Scale.Kick(big ? VanishPopImpulse * 1.6f : VanishPopImpulse);
                Motion.Scale.Go(0f);
            }

            Motion.Alpha.Role(FeelWords.Vanish);
            Motion.Alpha.Go(0f);
        }

        /// <summary>Ölü taşın hareketi bitti mi (öğe kaldırılabilir).</summary>
        public bool IsGone => IsDying && Motion.AtRest;

        /// <summary>
        /// Yayları ilerletir. İnişte (hedefi aşağıdan geçerken) uçuştaki en yüksek hız ("düşme yüksekliği") darbe sayılır;
        /// darbe kütleyle bölünüp dikey ezilmeye çevrilir (Spring.Kick: Δv = darbe / kütle).
        /// </summary>
        public bool Tick(float dt)
        {
            float before = Motion.Y.Value - Motion.Y.Target;
            bool moving = Motion.Step(dt);
            float after = Motion.Y.Value - Motion.Y.Target;
            float speed = Mathf.Abs(Motion.Y.Velocity);
            if (speed > peakFallSpeed && after < 0f) peakFallSpeed = speed;
            bool landed = before < 0f && (after >= 0f || Motion.Y.AtRest) && peakFallSpeed > ImpactMinSpeed;
            if (landed)
            {
                float impulse = Mathf.Min(FeelWords.ImpactToSquash * peakFallSpeed, FeelWords.MaxSquashImpulse);
                peakFallSpeed = 0f;
                if (!settings.ReducedMotion && !IsDying)
                {
                    Motion.Squash.Role(FeelWords.Squash);
                    Motion.Squash.Kick(-impulse);
                    moving = true;
                }
            }

            return moving;
        }
    }
}
