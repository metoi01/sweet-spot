using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Sim.Bots
{
    /// <summary>
    /// Açgözlü bot: her geçerli hamleyi oturumun klonunda dener; önce hedef ilerlemesi (azalan kalan birim), sonra
    /// temizlenen taş sayısı en yüksek olanı seçer; eşitlikte satır-sütun sırasındaki ilk hamle kazanır.
    /// Klonlar <see cref="MaskedOracle"/> ile kurulur: bot yalnız oyuncunun gördüğü dolum önizlemesini bilir.
    /// Bot <see cref="GameSession.MovesLeft"/>'i okumaz ve rastgelelik kullanmaz.
    /// </summary>
    public sealed class GreedyBot : IBot
    {
        public const string BotName = "greedy";
        public const string OracleBotName = "greedy-oracle";

        private readonly bool masked;

        public GreedyBot() : this(true)
        {
        }

        /// <param name="masked">
        /// false: bilgi sınırı kapalı, klonlar gerçek dolum kuyruğunu görür (hile yapan karşılaştırma botu;
        /// yalnız maskeleme testleri ve ölçüm denetimi içindir, deneylerde kullanılmaz).
        /// </param>
        public GreedyBot(bool masked)
        {
            this.masked = masked;
        }

        public string Name => masked ? BotName : OracleBotName;

        public SwapMove ChooseMove(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            if (moves.Count == 0) throw new InvalidOperationException("geçerli hamle yok");

            IRefillSource mask = masked ? MaskedOracle.CreateMask(session) : null;
            int remainingBefore = session.Goals.RemainingUnits;
            int bestIndex = 0;
            int bestGain = int.MinValue;
            int bestCleared = int.MinValue;
            for (int i = 0; i < moves.Count; i++)
            {
                GameSession trial = masked ? session.CloneWithRefill(mask.Clone()) : session.Clone();
                MoveResult result = trial.TrySwap(moves[i].A, moves[i].B);
                int gain = remainingBefore - trial.Goals.RemainingUnits;
                int cleared = CountDestroyed(result);
                if (gain > bestGain || (gain == bestGain && cleared > bestCleared))
                {
                    bestIndex = i;
                    bestGain = gain;
                    bestCleared = cleared;
                }
            }

            return moves[bestIndex];
        }

        private static int CountDestroyed(MoveResult result)
        {
            int count = 0;
            for (int i = 0; i < result.Events.Count; i++)
            {
                if (result.Events[i] is PieceDestroyedEvent) count++;
            }

            return count;
        }
    }
}
