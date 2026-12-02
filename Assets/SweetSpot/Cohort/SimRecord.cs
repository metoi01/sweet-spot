using System;
using System.Globalization;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort
{
    /// <summary>
    /// Tasarım belgesi §5 ham kayıt satırı: bir oyunun politikasız (telafisiz) sonucu ve her ek hamle sayısı e için
    /// kalan hedef birimi. Kurucu §5 sözleşmesini denetler; bozuk satır <see cref="FormatException"/> verir.
    /// </summary>
    public sealed class SimRecord
    {
        public SimRecord(int line, string level, string bot, int preview, long seed, bool won, int movesUsed, int movesLeft,
            int remainingUnits, int totalUnits, int minExtraMovesToWin, int[] remainingByExtra, int maxCascadeDepth,
            int boostersActivated, int[] maxCascadeDepthByExtra, int[] boostersActivatedByExtra)
        {
            Line = line;
            if (string.IsNullOrEmpty(level)) throw Bad(line, "level boş");
            if (string.IsNullOrEmpty(bot)) throw Bad(line, "bot boş");
            if (movesUsed < 0 || movesLeft < 0) throw Bad(line, "movesUsed/movesLeft eksi olamaz");
            if (movesUsed + movesLeft < 1) throw Bad(line, "movesUsed + movesLeft >= 1 olmalı (seviyenin hamle sayısı)");
            if (totalUnits < 1) throw Bad(line, "totalUnits >= 1 olmalı");
            if (remainingUnits < 0 || remainingUnits > totalUnits) throw Bad(line, "remainingUnits 0..totalUnits aralığında olmalı");
            if (won && remainingUnits != 0) throw Bad(line, "won = 1 iken remainingUnits 0 olmalı");
            if (!won && remainingUnits < 1) throw Bad(line, "won = 0 iken remainingUnits >= 1 olmalı");
            if (maxCascadeDepth < 0 || boostersActivated < 0) throw Bad(line, "maxCascadeDepth/boostersActivated eksi olamaz");
            if (remainingByExtra == null || maxCascadeDepthByExtra == null || boostersActivatedByExtra == null)
                throw Bad(line, "ByExtra listeleri boş olamaz");
            int length = remainingByExtra.Length;
            if (length < RescueLimits.MaxExtraMoves + 1)
                throw Bad(line, "remainingByExtra en az MaxExtraMoves+1 = " + (RescueLimits.MaxExtraMoves + 1).ToString(CultureInfo.InvariantCulture) + " değer içermeli (E_max >= MaxExtraMoves)");
            if (maxCascadeDepthByExtra.Length != length || boostersActivatedByExtra.Length != length)
                throw Bad(line, "üç ByExtra listesi de E_max+1 uzunluğunda olmalı");
            if (remainingByExtra[0] != remainingUnits) throw Bad(line, "remainingByExtra[0] remainingUnits'e eşit olmalı");
            for (int e = 0; e < length; e++)
            {
                if (remainingByExtra[e] < 0 || remainingByExtra[e] > totalUnits) throw Bad(line, "remainingByExtra[" + e.ToString(CultureInfo.InvariantCulture) + "] 0..totalUnits aralığında olmalı");
                if (e > 0 && remainingByExtra[e] > remainingByExtra[e - 1]) throw Bad(line, "remainingByExtra azalan olmalı (ek hamle hedefi geri açmaz)");
                if (maxCascadeDepthByExtra[e] < 0 || boostersActivatedByExtra[e] < 0) throw Bad(line, "ByExtra değerleri eksi olamaz");
                if (e > 0 && (maxCascadeDepthByExtra[e] < maxCascadeDepthByExtra[e - 1] || boostersActivatedByExtra[e] < boostersActivatedByExtra[e - 1]))
                    throw Bad(line, "ByExtra değerleri birikimli (azalmayan) olmalı");
            }

            if (maxCascadeDepthByExtra[0] != 0 || boostersActivatedByExtra[0] != 0) throw Bad(line, "ByExtra[0] 0 olmalı (e = 0 için uzatma yok)");
            if (minExtraMovesToWin < -1 || minExtraMovesToWin >= length) throw Bad(line, "minExtraMovesToWin -1 ya da 0..E_max olmalı");
            if (!won)
            {
                // Kayıp kayıtlarda minExtraMovesToWin, remainingByExtra'dan türetilebilir; ikisi çelişemez.
                int first = -1;
                for (int e = 0; e < length; e++)
                {
                    if (remainingByExtra[e] == 0)
                    {
                        first = e;
                        break;
                    }
                }

                if (first != minExtraMovesToWin) throw Bad(line, "minExtraMovesToWin, remainingByExtra'daki ilk 0 ile tutarsız");
            }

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
            RemainingByExtra = (int[])remainingByExtra.Clone();
            MaxCascadeDepth = maxCascadeDepth;
            BoostersActivated = boostersActivated;
            MaxCascadeDepthByExtra = (int[])maxCascadeDepthByExtra.Clone();
            BoostersActivatedByExtra = (int[])boostersActivatedByExtra.Clone();
        }

        /// <summary>Kaynak CSV'deki satır numarası (1 tabanlı; başlık 1); programatik kayıtta 0.</summary>
        public int Line { get; }

        public string Level { get; }
        public string Bot { get; }
        public int Preview { get; }
        public long Seed { get; }

        /// <summary>Telafisiz oyunun sonucu.</summary>
        public bool Won { get; }

        public int MovesUsed { get; }
        public int MovesLeft { get; }
        public int RemainingUnits { get; }
        public int TotalUnits { get; }

        /// <summary>Kazanmak için gereken en az ek hamle; yoksa -1.</summary>
        public int MinExtraMovesToWin { get; }

        /// <summary>e = 0..E_max için kalan hedef birimi.</summary>
        public int[] RemainingByExtra { get; }

        /// <summary>Yalnız asıl hamleler (e = 0'a kadar).</summary>
        public int MaxCascadeDepth { get; }

        public int BoostersActivated { get; }

        /// <summary>İlk e uzatma hamlesinin birikimli değeri (e = 0 için 0).</summary>
        public int[] MaxCascadeDepthByExtra { get; }

        public int[] BoostersActivatedByExtra { get; }

        /// <summary>E_max = MaxExtraMoves + N.</summary>
        public int MaxExtra => RemainingByExtra.Length - 1;

        /// <summary>N = E_max - MaxExtraMoves; seviyenin <c>continue</c> değeri (0 = devam sunulmaz).</summary>
        public int ContinueMoves => RemainingByExtra.Length - 1 - RescueLimits.MaxExtraMoves;

        private static FormatException Bad(int line, string message)
        {
            string where = line > 0 ? "satır " + line.ToString(CultureInfo.InvariantCulture) + ": " : "kayıt: ";
            return new FormatException(where + message);
        }
    }
}
