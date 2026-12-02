using System;
using SweetSpot.Core.Rescue;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Verilen işleve göre karar veren test politikası.</summary>
    internal sealed class StubPolicy : IRescuePolicy
    {
        private readonly Func<RescueContext, RescueOffer> decide;

        public StubPolicy(string name, Func<RescueContext, RescueOffer> decide)
        {
            Name = name;
            this.decide = decide;
        }

        public string Name { get; }

        public RescueOffer Decide(in RescueContext context)
        {
            return decide(context);
        }
    }

    /// <summary>Çağrılırsa istisna atar: "kazanılmışken politika çağrılmaz" denetimi için.</summary>
    internal sealed class ThrowingPolicy : IRescuePolicy
    {
        public string Name => "Throwing";

        public RescueOffer Decide(in RescueContext context)
        {
            throw new InvalidOperationException("politika çağrılmamalıydı");
        }
    }

    /// <summary>Gerçek politikayı sarar ve gördüğü bağlamı kaydeder (iç mantık kopyası yok).</summary>
    internal sealed class SpyPolicy : IRescuePolicy
    {
        private readonly IRescuePolicy inner;

        public SpyPolicy(IRescuePolicy inner)
        {
            this.inner = inner;
        }

        public string Name => inner.Name;

        public int Calls { get; private set; }

        public RescueContext Last { get; private set; }

        public RescueOffer Decide(in RescueContext context)
        {
            Calls++;
            Last = context;
            return inner.Decide(in context);
        }
    }
}
