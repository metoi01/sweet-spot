namespace SweetSpot.View.Springs
{
    /// <summary>
    /// Hareket sözlüğü: önce his KELİMEYLE yazılır, sonra feel skill'inin <c>Feel.words</c> çevirisiyle (kütle, frekans, sönümleme oranı)
    /// fiziğe dökülür. Süre ve ease yoktur. Sayılar <c>Feel.words("...")</c> çıktısından alındı (2026-11-29, feel runtime/feel.js);
    /// <c>FeelWordsTests</c> bu tabloyu o çıktının k ve c değerleriyle karşılaştırır. Her satır: kelime → (m, f, ζ) → ne hissettirir.
    /// Aşım yüzdesi ve yerleşme süresi yalnız yayın kendi başına (duvarsız) adım tepkisidir.
    /// </summary>
    public static class FeelWords
    {
        /// <summary>Taş düşmesi: "ağır ama çevik" = solid, snappy. m 2 · 2,735 Hz · ζ 0,85: %0,6 aşım (taş yığına gömülmez), ~244 ms.</summary>
        public static readonly SpringParams Fall = SpringParams.FromFeel(2f, 2.7349589f, 0.85f);

        /// <summary>Takas ve karıştırma: "çevik" = snappy. m 1 · 3,4 Hz · ζ 0,82: %1,1 aşım, ~183 ms.</summary>
        public static readonly SpringParams Swap = SpringParams.FromFeel(1f, 3.4f, 0.82f);

        /// <summary>Geçersiz takasın geri dönüşü: "sekmeli ama sıkı" = bouncy, tight. m 1 · 3,175 Hz · ζ 0,615: %8,6 aşım, ~299 ms.</summary>
        public static readonly SpringParams Rebound = SpringParams.FromFeel(1f, 3.1749016f, 0.615f);

        /// <summary>Eşleşen taşın küçülüp kaybolması: "net" = crisp. m 1 · 3,8 Hz · ζ 0,92: aşımsız, ~206 ms.</summary>
        public static readonly SpringParams Vanish = SpringParams.FromFeel(1f, 3.8f, 0.92f);

        /// <summary>Booster doğuşu, hasar sarsıntısı, sayaç sıçraması, seçili taşın kalkışı: "hafif" = light. m 0,45 · 3 Hz · ζ 0,62: %8 aşım, ~317 ms.</summary>
        public static readonly SpringParams Pop = SpringParams.FromFeel(0.45f, 3f, 0.62f);

        /// <summary>Düşüşün inişte ezilmesi: "hafif ve sıkı". m 0,45 · 3 Hz · ζ 0,62 (Pop ile aynı yay; darbe <see cref="ImpactToSquash"/> ile gelir).</summary>
        public static readonly SpringParams Squash = Pop;

        /// <summary>Alt sayfa ve örtü: "yumuşak" = smooth. m 1 · 1,8 Hz · ζ 1: aşımsız, ~516 ms.</summary>
        public static readonly SpringParams Panel = SpringParams.FromFeel(1f, 1.8f, 1f);

        /// <summary>Buton basışı: "kısa ve sert" = stiff, snappy. m 1 · 3,955 Hz · ζ 0,86: %0,5 aşım, ~172 ms.</summary>
        public static readonly SpringParams Press = SpringParams.FromFeel(1f, 3.9547439f, 0.86f);

        /// <summary>Odak halkası ve saydamlık geçişleri: "net" = crisp (Vanish ile aynı fizik).</summary>
        public static readonly SpringParams Focus = Vanish;

        /// <summary>Saydamlık geçişi: "çabuk" = quick. m 1 · 3,6 Hz · ζ 0,95: aşımsız, ~233 ms.</summary>
        public static readonly SpringParams Fade = SpringParams.FromFeel(1f, 3.6f, 0.95f);

        /// <summary>Anahtar başparmağı: "ağırca" = weighty. m 2,6 · 1,5 Hz · ζ 0,78: %2 aşım (duvar yakalar), ~382 ms.</summary>
        public static readonly SpringParams Thumb = SpringParams.FromFeel(2.6f, 1.5f, 0.78f);

        /// <summary>Sürükleyen elin tuttuğu taşın parmağı izlemesi: "çevik" = snappy (Swap ile aynı fizik).</summary>
        public static readonly SpringParams Follow = Swap;

        /// <summary>
        /// Yarıda tutma: kalan olaylar hızlanırken tüm yayların frekansı bu kat artar (k·s², c·s; kütle ve ζ aynı, hız sürekli).
        /// 2,5 = "belirgin hızlı ama hâlâ yay": ζ aynı kaldığı için hareketin biçimi değişmez, yalnız ritmi hızlanır.
        /// </summary>
        public const float CatchUpFrequencyScale = 2.5f;

        /// <summary>
        /// İniş darbesinden ezilmeye çevrim: darbe = ImpactToSquash · uçuştaki en yüksek hız (kare/sn); Spring.Kick bunu kütleye böler,
        /// yani aynı iniş hafif yayda daha çok ezilir. 0,075: saniyede 20 kare hızla inen taş (m 0,45; yay tepkisi ~%3,3·Δv) yaklaşık %11 ezilir.
        /// </summary>
        public const float ImpactToSquash = 0.075f;

        /// <summary>Ezilme darbesinin üst sınırı: çok uzun düşüşte taş biçimini bozmasın (en çok ~%16 ezilme).</summary>
        public const float MaxSquashImpulse = 2.2f;
    }
}
