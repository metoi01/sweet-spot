using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SweetSpot.Sim.Runner
{
    /// <summary>
    /// Bir oyunun ham kaydı (tasarım belgesi §5). POLİTİKASIZDIR: bot oyunu telafisiz oynar; hamle bitince oturum klonlanır
    /// ve aynı bot <c>E_max = RescueLimits.MaxExtraMoves + N</c> ek hamleye kadar sürer. <c>...ByExtra</c> dizileri
    /// <c>E_max + 1</c> uzunluğundadır; <c>e</c>'inci değer ilk <c>e</c> uzatma hamlesinden sonraki durumdur.
    /// </summary>
    public sealed class GameRecord
    {
        private readonly ReadOnlyCollection<int> remainingByExtra;
        private readonly ReadOnlyCollection<int> maxCascadeDepthByExtra;
        private readonly ReadOnlyCollection<int> boostersActivatedByExtra;

        public GameRecord(string level, string bot, int preview, long seed, bool won, int movesUsed, int movesLeft,
            int remainingUnits, int totalUnits, int minExtraMovesToWin, IReadOnlyList<int> remainingByExtra,
            int maxCascadeDepth, int boostersActivated, IReadOnlyList<int> maxCascadeDepthByExtra,
            IReadOnlyList<int> boostersActivatedByExtra)
        {
            if (string.IsNullOrEmpty(level)) throw new ArgumentException("seviye boş olamaz", nameof(level));
            if (string.IsNullOrEmpty(bot)) throw new ArgumentException("bot boş olamaz", nameof(bot));
            if (remainingByExtra == null) throw new ArgumentNullException(nameof(remainingByExtra));
            if (maxCascadeDepthByExtra == null) throw new ArgumentNullException(nameof(maxCascadeDepthByExtra));
            if (boostersActivatedByExtra == null) throw new ArgumentNullException(nameof(boostersActivatedByExtra));
            if (remainingByExtra.Count < 1) throw new ArgumentException("en az bir değer gerekir (e = 0)", nameof(remainingByExtra));
            if (maxCascadeDepthByExtra.Count != remainingByExtra.Count || boostersActivatedByExtra.Count != remainingByExtra.Count)
                throw new ArgumentException("üç ...ByExtra dizisi aynı uzunlukta (E_max + 1) olmalı");
            Level = level;
            Bot = bot;
            Preview = preview;
            Seed = seed;
            Won = won;
            MovesUsed = movesUsed;
            MovesLeft = movesLeft;
            RemainingUnits = remainingUnits;
            TotalUnits = totalUnits;
            MinExtraMovesToWin = minExtraMovesToWin;
            this.remainingByExtra = Array.AsReadOnly(Copy(remainingByExtra));
            MaxCascadeDepth = maxCascadeDepth;
            BoostersActivated = boostersActivated;
            this.maxCascadeDepthByExtra = Array.AsReadOnly(Copy(maxCascadeDepthByExtra));
            this.boostersActivatedByExtra = Array.AsReadOnly(Copy(boostersActivatedByExtra));
        }

        public string Level { get; }

        public string Bot { get; }

        /// <summary>Bu oyunda botun gördüğü açık dolum derinliği (seviye dosyasındaki değil, deneyin uyguladığı).</summary>
        public int Preview { get; }

        public long Seed { get; }

        /// <summary>Asıl hamlelerde (telafisiz, devamsız) kazanıldı mı.</summary>
        public bool Won { get; }

        /// <summary>Asıl hamlelerden kullanılan.</summary>
        public int MovesUsed { get; }

        /// <summary>Asıl hamleler bittiğinde kalan hamle (yalnız erken kazanmada &gt; 0).</summary>
        public int MovesLeft { get; }

        /// <summary>Asıl hamleler bittiğinde kalan hedef birimi (= <c>RemainingByExtra[0]</c>).</summary>
        public int RemainingUnits { get; }

        public int TotalUnits { get; }

        /// <summary>Kazanmak için gereken en az ek hamle; asıl hamlelerde kazanıldıysa 0; <c>E_max</c> içinde kazanılamazsa -1.</summary>
        public int MinExtraMovesToWin { get; }

        public IReadOnlyList<int> RemainingByExtra => remainingByExtra;

        /// <summary>Yalnız asıl hamleler (<c>e = 0</c>'a kadar): tek hamledeki en derin zincirleme.</summary>
        public int MaxCascadeDepth { get; }

        /// <summary>Yalnız asıl hamleler: etkinleşen booster sayısı.</summary>
        public int BoostersActivated { get; }

        public IReadOnlyList<int> MaxCascadeDepthByExtra => maxCascadeDepthByExtra;

        public IReadOnlyList<int> BoostersActivatedByExtra => boostersActivatedByExtra;

        /// <summary>E_max (ek hamle üst sınırı) = dizi uzunluğu - 1.</summary>
        public int MaxExtraMoves => remainingByExtra.Count - 1;

        /// <summary>
        /// <c>remainingByExtra</c>'dan kazanmak için gereken en az ek hamle: ilk sıfır değerin indeksi; hiç sıfır yoksa -1.
        /// </summary>
        public static int FindMinExtraMovesToWin(IReadOnlyList<int> remainingByExtra)
        {
            if (remainingByExtra == null) throw new ArgumentNullException(nameof(remainingByExtra));
            for (int e = 0; e < remainingByExtra.Count; e++)
            {
                if (remainingByExtra[e] == 0) return e;
            }

            return -1;
        }

        private static int[] Copy(IReadOnlyList<int> source)
        {
            int[] copy = new int[source.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = source[i];
            return copy;
        }
    }
}
