using SweetSpot.Core.Rng;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// Kohort rastgeleliği: yalnız <see cref="CounterRng"/> (durumsuz, sayaç tabanlı). Anahtar zinciri:
    /// (tohum, oyuncu) -> (deneme sırası) -> amaç. Aynı (tohum, oyuncu, deneme sırası) her politikada aynı sayıyı verir
    /// (eşli tasarım / ortak rastgele sayılar). Başka rastgelelik ya da saat kaynağı kullanılmaz.
    /// </summary>
    public static class CohortRng
    {
        /// <summary>Bir denemedeki bağımsız kararlar.</summary>
        public enum Purpose : ulong
        {
            Bot = 0,
            Record = 1,
            AdAcceptance = 2,
            Continue = 3,
            Leave = 4
        }

        private const ulong DayOffset = 0x8000000000000000UL;

        public static ulong PlayerKey(ulong seed, int player)
        {
            return CounterRng.At(seed, (ulong)player);
        }

        public static ulong AttemptKey(ulong playerKey, long attemptNumber)
        {
            return CounterRng.At(playerKey, (ulong)attemptNumber);
        }

        public static ulong Draw(ulong attemptKey, Purpose purpose)
        {
            return CounterRng.At(attemptKey, (ulong)purpose);
        }

        /// <summary>Günlük doğal ayrılma kararı için anahtar (deneme anahtarlarından ayrık aralık).</summary>
        public static ulong DayDraw(ulong playerKey, int day)
        {
            return CounterRng.At(playerKey, DayOffset + (ulong)day);
        }

        /// <summary>64 bitten [0, 1) aralığında double (53 anlamlı bit).</summary>
        public static double Unit(ulong hash)
        {
            return (hash >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>Özetten [0, bound) aralığında tamsayı.</summary>
        public static int Index(ulong hash, int bound)
        {
            return CounterRng.Range(hash, bound);
        }
    }
}
