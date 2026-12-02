using System;
using System.Globalization;

namespace SweetSpot.Core.Rescue
{
    public enum RescueKind
    {
        None = 0,
        Free = 1,
        RewardedAd = 2
    }

    /// <summary>
    /// Politikanın kararı. <see cref="Reason"/> her zaman doludur: Kind != None ise oyuncuya gösterilir,
    /// None ise analiz/log için "neden verilmedi" bilgisidir. Yalnız fabrika yöntemleri geçerli teklif üretir;
    /// <c>default(RescueOffer)</c> Kind None sayılır (Reason null olabilir; oturum bunu güvenli Decline'a normalize eder).
    /// </summary>
    public readonly struct RescueOffer : IEquatable<RescueOffer>
    {
        public readonly RescueKind Kind;

        /// <summary>None ise 0, değilse >= 1.</summary>
        public readonly int ExtraMoves;

        public readonly string Reason;

        private RescueOffer(RescueKind kind, int extraMoves, string reason)
        {
            Kind = kind;
            ExtraMoves = extraMoves;
            Reason = reason;
        }

        public static RescueOffer Decline(string reason)
        {
            return new RescueOffer(RescueKind.None, 0, RequireReason(reason));
        }

        public static RescueOffer Free(int extraMoves, string reason)
        {
            return new RescueOffer(RescueKind.Free, RequireMoves(extraMoves), RequireReason(reason));
        }

        public static RescueOffer RewardedAd(int extraMoves, string reason)
        {
            return new RescueOffer(RescueKind.RewardedAd, RequireMoves(extraMoves), RequireReason(reason));
        }

        /// <summary>Aynı teklifin ek hamle sayısı değiştirilmiş kopyası (oturumun kırpması için); None için kendisi.</summary>
        public RescueOffer WithExtraMoves(int extraMoves)
        {
            if (Kind == RescueKind.None) return this;
            return new RescueOffer(Kind, RequireMoves(extraMoves), Reason);
        }

        public bool Equals(RescueOffer other)
        {
            return Kind == other.Kind && ExtraMoves == other.ExtraMoves && string.Equals(Reason, other.Reason, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is RescueOffer other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked(((int)Kind * 397) ^ (ExtraMoves * 31) ^ (Reason == null ? 0 : StringComparer.Ordinal.GetHashCode(Reason)));
        }

        public override string ToString()
        {
            return Kind + "(" + ExtraMoves.ToString(CultureInfo.InvariantCulture) + "): " + Reason;
        }

        private static string RequireReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason her zaman dolu olmalı", nameof(reason));
            return reason;
        }

        private static int RequireMoves(int extraMoves)
        {
            if (extraMoves < 1) throw new ArgumentOutOfRangeException(nameof(extraMoves), "ücretsiz/reklam telafisi en az 1 hamle verir");
            return extraMoves;
        }
    }
}
