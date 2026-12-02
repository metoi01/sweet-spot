using System;
using System.Collections.Generic;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Sim.Metrics
{
    /// <summary>
    /// Bir hücrenin (seviye x bot x önizleme) ham kayıtlardan hesaplanan metrikleri (tasarım belgesi §5, §11.1).
    /// Sayımlar tamsayıdır; oranlar <c>double</c>'dır ve payda 0 ise <see cref="double.NaN"/> (rapor "—" yazar).
    /// Hepsi POLİTİKASIZ ham kayıttan türer: telafi sütunları "kıl payı kayıpta +<see cref="ProbeExtraMoves"/> hamle verilseydi" sondasıdır.
    /// </summary>
    public sealed class LevelMetrics
    {
        /// <summary>k: kıl payı eşiği (kalan hedef birimi) = <see cref="RescueLimits.NearMissUnits"/>.</summary>
        public static int NearMissUnits => RescueLimits.NearMissUnits;

        /// <summary>Akış seviyesi: kazanılıp en az bu kadar hamle kalan oyun (VARSAYIM, tasarım belgesi §11.1).</summary>
        public const int FlowMinMovesLeft = 1;

        /// <summary>Akış seviyesi: kazanılıp en çok bu kadar hamle kalan oyun (VARSAYIM).</summary>
        public const int FlowMaxMovesLeft = 3;

        /// <summary>Telafi sondası: referans politikaların verdiği ek hamle (VARSAYIM; FixedExtraMoves ile aynı).</summary>
        public const int ProbeExtraMoves = 3;

        /// <summary>Kayıp uzaklık histogramı kovaları (kalan birim): 1, 2, 3, 4-5, 6-10, 11+.</summary>
        public static readonly IReadOnlyList<string> LossBucketLabels = Array.AsReadOnly(new[] { "1", "2", "3", "4-5", "6-10", "11+" });

        public LevelMetrics(string level, string bot, int preview, int games, int wins, int winsMovesLeftSum,
            int flowGames, int nearMissLosses, int probeWins, IReadOnlyList<int> lossHistogram)
        {
            if (lossHistogram == null) throw new ArgumentNullException(nameof(lossHistogram));
            if (lossHistogram.Count != LossBucketLabels.Count) throw new ArgumentException("histogram kova sayısı yanlış", nameof(lossHistogram));
            Level = level;
            Bot = bot;
            Preview = preview;
            Games = games;
            Wins = wins;
            WinsMovesLeftSum = winsMovesLeftSum;
            FlowGames = flowGames;
            NearMissLosses = nearMissLosses;
            ProbeWins = probeWins;
            int[] copy = new int[lossHistogram.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = lossHistogram[i];
            LossHistogram = Array.AsReadOnly(copy);
            double low;
            double high;
            WilsonInterval.Compute(wins, games, out low, out high);
            WinRateLow = low;
            WinRateHigh = high;
        }

        public string Level { get; }

        public string Bot { get; }

        public int Preview { get; }

        /// <summary>N: bu hücredeki oyun sayısı.</summary>
        public int Games { get; }

        public int Wins { get; }

        public int Losses => Games - Wins;

        /// <summary>Kazanılan oyunlarda kalan hamlelerin toplamı.</summary>
        public int WinsMovesLeftSum { get; }

        public int FlowGames { get; }

        /// <summary>Telafisiz kayıp ve <c>RemainingUnits &lt;= k</c> olan oyun sayısı.</summary>
        public int NearMissLosses { get; }

        /// <summary>Kıl payı kayıplardan, ek hamle sondasıyla (1..<see cref="ProbeExtraMoves"/>) kazanılabilen sayı.</summary>
        public int ProbeWins { get; }

        /// <summary>Kayıpların kalan birime göre dağılımı (<see cref="LossBucketLabels"/> sırasıyla).</summary>
        public IReadOnlyList<int> LossHistogram { get; }

        public double WinRate => Rate(Wins, Games);

        /// <summary>%95 Wilson aralığı.</summary>
        public double WinRateLow { get; }

        public double WinRateHigh { get; }

        /// <summary>Kazanılan oyunlarda ortalama kalan hamle (kazanan yoksa NaN).</summary>
        public double AverageMovesLeftOnWins => Rate(WinsMovesLeftSum, Wins);

        /// <summary>Kazanılıp 1..3 hamle kalan oyunların oranı (tüm oyunlar içinde).</summary>
        public double FlowRate => Rate(FlowGames, Games);

        /// <summary>Kıl payı kaybetme oranı: kıl payı kayıp / N.</summary>
        public double NearMissRate => Rate(NearMissLosses, Games);

        /// <summary>Kayıplar içinde kıl payı kaybın payı (kayıp yoksa NaN).</summary>
        public double NearMissShareOfLosses => Rate(NearMissLosses, Losses);

        /// <summary>Telafi teklifi oranı: referans politikalar kıl payı kayıpta teklif verir, yani <see cref="NearMissRate"/>.</summary>
        public double RescueOfferRate => NearMissRate;

        /// <summary>Telafi sonrası kazanma oranı: kıl payı kayıplardan sondayla kazanılan pay (kıl payı kayıp yoksa NaN).</summary>
        public double PostRescueWinRate => Rate(ProbeWins, NearMissLosses);

        private static double Rate(int numerator, int denominator)
        {
            return denominator == 0 ? double.NaN : numerator / (double)denominator;
        }
    }
}
