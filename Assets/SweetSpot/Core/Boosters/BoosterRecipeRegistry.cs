using System;
using System.Collections.Generic;

namespace SweetSpot.Core.Boosters
{
    /// <summary>
    /// Tarifleri önceliğe göre dener; ilk eşleşen kazanır. Eşit öncelikte kayıt sırası belirleyicidir.
    /// Statik değildir; <c>GameSession</c>'a kurucuyla verilir.
    /// </summary>
    public sealed class BoosterRecipeRegistry
    {
        private readonly List<IBoosterRecipe> recipes = new List<IBoosterRecipe>();

        public int Count => recipes.Count;

        public void Register(IBoosterRecipe recipe)
        {
            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            // Kararlı ekleme: yeni tarif, kendinden düşük öncelikli ilk tarifin önüne girer; eşitlerin sonrasına.
            int index = recipes.Count;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].Priority < recipe.Priority)
                {
                    index = i;
                    break;
                }
            }

            recipes.Insert(index, recipe);
        }

        public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
        {
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].TryCreate(in group, out spawn)) return true;
            }

            spawn = default(BoosterSpawn);
            return false;
        }
    }
}
