using System;
using System.Collections.Generic;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Sim.Bots
{
    /// <summary>
    /// Geçerli hamlelerden tohumlu rastgele seçer. Rastgelelik <see cref="RngStream.Bot"/> akışından gelir:
    /// <c>Hash(tohum, Bot, MovesUsed, 0)</c>. Bot durum tutmaz; aynı oturum durumu aynı hamleyi verir.
    /// Dolum kuyruğuna bakmaz, bu yüzden önizleme derinliği kararını etkilemez.
    /// </summary>
    public sealed class RandomBot : IBot
    {
        public const string BotName = "random";

        public string Name => BotName;

        public SwapMove ChooseMove(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            if (moves.Count == 0) throw new InvalidOperationException("geçerli hamle yok");
            ulong hash = CounterRng.Hash(session.Seed, RngStream.Bot, (ulong)session.MovesUsed, 0UL);
            return moves[CounterRng.Range(hash, moves.Count)];
        }
    }
}
