using System;
using System.Collections.Generic;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Pieces;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// HUD hedef çiplerinin veri kaynağı (ikon + kalan sayı). Çekirdeğin hedeflerine bakan TEK yer burasıdır ve yalnız çekirdeğin
    /// salt okunur API'sini görür: <c>GameSession.Goals</c> (<see cref="IGoalProgress"/>: GoalCount, GetGoal(i) → <see cref="GoalInfo"/>).
    /// Oturum kurulduktan SONRA çağrılır (GetGoal oturum ister). İlerleme akışı oynatma sırasında GoalProgressEvent'ten gelir.
    /// </summary>
    public interface IGoalChipSource
    {
        IReadOnlyList<GoalChipSpec> Describe(IGoalProgress goals, PieceRegistry pieces);
    }

    /// <summary>
    /// Varsayılan adaptör: her <see cref="GoalInfo"/> için taşı <see cref="GoalInfo.PieceId"/> ile kayıttan bulur
    /// (<see cref="PieceRegistry.TryGetById"/>), simgeyi o taşın görünümünden kurar; sayı = <see cref="GoalInfo.Remaining"/>.
    /// Kayıtta olmayan bir taş adı "diğer" simgesiyle çizilir (çökmez).
    /// </summary>
    public sealed class SessionGoalChipSource : IGoalChipSource
    {
        public IReadOnlyList<GoalChipSpec> Describe(IGoalProgress goals, PieceRegistry pieces)
        {
            if (goals == null) throw new ArgumentNullException(nameof(goals));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));
            List<GoalChipSpec> specs = new List<GoalChipSpec>(goals.GoalCount);
            for (int i = 0; i < goals.GoalCount; i++)
            {
                GoalInfo goal = goals.GetGoal(i);
                int type;
                TileAppearance icon = pieces.TryGetById(goal.PieceId, out type)
                    ? TileAppearance.From(pieces.Get(type), pieces.Create(type))
                    : new TileAppearance(TileKind.Other, -1, 1, 1);
                specs.Add(new GoalChipSpec(goal.PieceId, icon, goal.Target, goal.Remaining));
            }

            return specs;
        }
    }
}
