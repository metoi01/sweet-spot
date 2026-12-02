using System;

namespace SweetSpot.Core.Rng
{
    /// <summary>
    /// Bağımsız rastgele akışlar. Her akış ayrı bir tohum türetir; bir akışın tüketimi
    /// ötekileri etkilemez (örnek: oyuncunun hamlesi dolum akışını değiştirmez).
    /// </summary>
    public enum RngStream : ulong
    {
        Refill = 1,
        Initial = 2,
        Shuffle = 3,
        Bot = 4
    }

    /// <summary>
    /// Sayaç tabanlı SplitMix64. Durum tutmaz: aynı girdi her zaman aynı çıktıyı verir.
    /// <see cref="At"/>, SplitMix64'ün (seed) tohumlu akışının n'inci çıktısıdır; yani
    /// <c>At(0, 0) == 0xE220A8397B1DCDAF</c> (SplitMix64'ün tohum 0 için ilk çıktısı).
    /// </summary>
    public static class CounterRng
    {
        private const ulong Gamma = 0x9E3779B97F4A7C15UL;

        /// <summary>SplitMix64 bitiş (finalizer) işlevi.</summary>
        public static ulong Mix(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>Tohumlu SplitMix64 akışının n'inci çıktısı (n 0'dan başlar).</summary>
        public static ulong At(ulong seed, ulong n)
        {
            unchecked
            {
                return Mix(seed + (n + 1UL) * Gamma);
            }
        }

        /// <summary>
        /// (tohum, akış, a, b) dörtlüsünden 64 bitlik özet. Zincirleme türetme: akış tohumu, sonra a, sonra b.
        /// Dolum için a = sütun, b = sıra; başlangıç tahtası için a = deneme, b = hücre.
        /// </summary>
        public static ulong Hash(long seed, RngStream stream, ulong a, ulong b)
        {
            unchecked
            {
                ulong h = At((ulong)seed, (ulong)stream);
                h = At(h, a);
                return At(h, b);
            }
        }

        /// <summary>Özetten [0, bound) aralığında tamsayı. bound 1 ya da büyük olmalı.</summary>
        public static int Range(ulong hash, int bound)
        {
            if (bound < 1) throw new ArgumentOutOfRangeException(nameof(bound));
            return (int)(hash % (ulong)bound);
        }
    }
}
