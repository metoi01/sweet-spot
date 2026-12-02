using System;
using System.Collections.Generic;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Core.Tests.Support
{
    /// <summary>Test politikası: verilen işlevi çalıştırır, kaç kez ve hangi bağlamla çağrıldığını kaydeder.</summary>
    public sealed class ScriptedPolicy : IRescuePolicy
    {
        private readonly Func<RescueContext, RescueOffer> decide;
        private readonly List<RescueContext> contexts = new List<RescueContext>();

        public ScriptedPolicy(Func<RescueContext, RescueOffer> decide)
        {
            this.decide = decide;
        }

        public string Name => "Scripted";

        public int Calls => contexts.Count;

        public IReadOnlyList<RescueContext> Contexts => contexts;

        public RescueOffer Decide(in RescueContext context)
        {
            contexts.Add(context);
            return decide(context);
        }
    }

    /// <summary>Sabit puan döndüren sinyal.</summary>
    public sealed class FixedSignals : IPlayerSignals
    {
        private readonly int score;

        public FixedSignals(int score)
        {
            this.score = score;
        }

        public int FrustrationScore(int consecutiveLossesOverall, int nearMissLossesInWindow)
        {
            return score;
        }
    }
}
