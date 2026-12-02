using System;

namespace SweetSpot.Core.Boosters.Recipes
{
    /// <summary>
    /// Varsayılan tek tarif: 4 ve üzeri düz sıra (Line) bir çizgi roketi doğurur; yatay sıra yatay, dikey sıra dikey roket.
    /// Roket grubun <see cref="MatchGroup.AnchorCell"/> hücresinde doğar (takas hücresi varsa orada).
    /// </summary>
    public sealed class Line4RocketRecipe : IBoosterRecipe
    {
        public const int MinLength = 4;

        private readonly string horizontalRocketId;
        private readonly string verticalRocketId;

        public Line4RocketRecipe(string horizontalRocketId, string verticalRocketId)
        {
            if (string.IsNullOrEmpty(horizontalRocketId)) throw new ArgumentException("boş olamaz", nameof(horizontalRocketId));
            if (string.IsNullOrEmpty(verticalRocketId)) throw new ArgumentException("boş olamaz", nameof(verticalRocketId));
            this.horizontalRocketId = horizontalRocketId;
            this.verticalRocketId = verticalRocketId;
        }

        public int Priority => 100;

        public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
        {
            if (group.Shape == MatchShape.Line && group.Length >= MinLength)
            {
                string id = group.Direction == MatchDirection.Horizontal ? horizontalRocketId : verticalRocketId;
                spawn = new BoosterSpawn(group.AnchorCell, id);
                return true;
            }

            spawn = default(BoosterSpawn);
            return false;
        }
    }
}
