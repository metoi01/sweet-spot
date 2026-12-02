using System;
using System.Collections.Generic;

namespace SweetSpot.Sim.Bots
{
    /// <summary>Bot adından bot üretir. MVP: random ve greedy (LookaheadBot genişletme listesindedir, yazılmadı).</summary>
    public static class BotFactory
    {
        private static readonly IReadOnlyList<string> Names = Array.AsReadOnly(new[] { RandomBot.BotName, GreedyBot.BotName });

        /// <summary>Desteklenen bot adları (CSV'deki <c>bot</c> değerleri).</summary>
        public static IReadOnlyList<string> KnownNames => Names;

        public static bool IsKnown(string name)
        {
            for (int i = 0; i < Names.Count; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.Ordinal)) return true;
            }

            return false;
        }

        public static IBot Create(string name)
        {
            if (string.Equals(name, RandomBot.BotName, StringComparison.Ordinal)) return new RandomBot();
            if (string.Equals(name, GreedyBot.BotName, StringComparison.Ordinal)) return new GreedyBot();
            throw new ArgumentException("bilinmeyen bot: '" + name + "'", nameof(name));
        }
    }
}
