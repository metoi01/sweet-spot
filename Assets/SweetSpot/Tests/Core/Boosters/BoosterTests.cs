using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Boosters.Recipes;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Tests.Boosters
{
    internal static class Groups
    {
        public static MatchGroup Horizontal(int row, int startColumn, int length, int color = 0, bool hasSwap = false, int swapColumn = 0)
        {
            List<GridPos> cells = new List<GridPos>();
            for (int i = 0; i < length; i++) cells.Add(new GridPos(row, startColumn + i));
            return new MatchGroup(cells, color, MatchShape.Line, MatchDirection.Horizontal, length, hasSwap, new GridPos(row, swapColumn));
        }

        public static MatchGroup Vertical(int startRow, int column, int length, int color = 0)
        {
            List<GridPos> cells = new List<GridPos>();
            for (int i = 0; i < length; i++) cells.Add(new GridPos(startRow + i, column));
            return new MatchGroup(cells, color, MatchShape.Line, MatchDirection.Vertical, length, false, default(GridPos));
        }

        // L: yatay 3 (satır 0, sütun 0-2) + dikey 3 (sütun 0, satır 0-2); 5 hücre.
        public static MatchGroup LShape(bool hasSwap = false, GridPos swap = default(GridPos))
        {
            List<GridPos> cells = new List<GridPos>
            {
                new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2), new GridPos(1, 0), new GridPos(2, 0)
            };
            return new MatchGroup(cells, 0, MatchShape.LOrT, MatchDirection.Both, 3, hasSwap, swap);
        }
    }

    public sealed class MatchGroupTests
    {
        [Test]
        public void Constructor_ValidatesCellsAndLength()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchGroup(null, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, default(GridPos)));
            Assert.Throws<ArgumentException>(() => new MatchGroup(new[] { new GridPos(0, 0), new GridPos(0, 1) }, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, default(GridPos)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchGroup(new[] { new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2) }, 0, MatchShape.Line, MatchDirection.Horizontal, 2, false, default(GridPos)));
        }

        [Test]
        public void Cells_AreCopied_NotAliased()
        {
            List<GridPos> source = new List<GridPos> { new GridPos(0, 0), new GridPos(0, 1), new GridPos(0, 2) };
            MatchGroup group = new MatchGroup(source, 0, MatchShape.Line, MatchDirection.Horizontal, 3, false, default(GridPos));
            source[0] = new GridPos(9, 9);
            Assert.AreEqual(new GridPos(0, 0), group.Cells[0]);
        }

        [Test]
        public void AnchorCell_PrefersSwapCell()
        {
            Assert.AreEqual(new GridPos(0, 2), Groups.Horizontal(0, 0, 4, 0, true, 2).AnchorCell);
        }

        [Test]
        public void AnchorCell_Line_IsMiddleCell()
        {
            Assert.AreEqual(new GridPos(0, 2), Groups.Horizontal(0, 0, 4).AnchorCell);
            Assert.AreEqual(new GridPos(3, 1), Groups.Vertical(1, 1, 5).AnchorCell);
        }

        [Test]
        public void AnchorCell_LOrT_IsTheIntersection()
        {
            Assert.AreEqual(new GridPos(0, 0), Groups.LShape().AnchorCell);
        }

        [Test]
        public void SwapCell_IsDefaultWhenNoSwapGiven()
        {
            MatchGroup group = Groups.Horizontal(0, 0, 3, 0, false, 5);
            Assert.IsFalse(group.HasSwapCell);
            Assert.AreEqual(default(GridPos), group.SwapCell);
        }

        [Test]
        public void Contains_ChecksCells()
        {
            MatchGroup group = Groups.Horizontal(2, 1, 3);
            Assert.IsTrue(group.Contains(new GridPos(2, 3)));
            Assert.IsFalse(group.Contains(new GridPos(2, 4)));
        }
    }

    public sealed class Line4RocketRecipeTests
    {
        private readonly Line4RocketRecipe recipe = new Line4RocketRecipe("rocket-h", "rocket-v");

        [Test]
        public void ThreeInARow_SpawnsNothing()
        {
            BoosterSpawn spawn;
            MatchGroup group = Groups.Horizontal(0, 0, 3);
            Assert.IsFalse(recipe.TryCreate(in group, out spawn));
        }

        [Test]
        public void HorizontalFour_SpawnsHorizontalRocketAtAnchor()
        {
            BoosterSpawn spawn;
            MatchGroup group = Groups.Horizontal(2, 1, 4);
            Assert.IsTrue(recipe.TryCreate(in group, out spawn));
            Assert.AreEqual("rocket-h", spawn.PieceId);
            Assert.AreEqual(group.AnchorCell, spawn.Cell);
        }

        [Test]
        public void VerticalFour_SpawnsVerticalRocketAtSwapCell()
        {
            BoosterSpawn spawn;
            List<GridPos> cells = new List<GridPos> { new GridPos(0, 0), new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0) };
            MatchGroup group = new MatchGroup(cells, 0, MatchShape.Line, MatchDirection.Vertical, 4, true, new GridPos(3, 0));
            Assert.IsTrue(recipe.TryCreate(in group, out spawn));
            Assert.AreEqual("rocket-v", spawn.PieceId);
            Assert.AreEqual(new GridPos(3, 0), spawn.Cell);
        }

        [Test]
        public void FiveInARow_StillSpawnsARocket()
        {
            BoosterSpawn spawn;
            MatchGroup group = Groups.Vertical(0, 0, 5);
            Assert.IsTrue(recipe.TryCreate(in group, out spawn));
            Assert.AreEqual("rocket-v", spawn.PieceId);
        }

        [Test]
        public void LOrTShape_IsNotHandledByTheLineRecipe()
        {
            BoosterSpawn spawn;
            MatchGroup group = Groups.LShape();
            Assert.IsFalse(recipe.TryCreate(in group, out spawn));
        }

        [Test]
        public void Constructor_RejectsEmptyIds()
        {
            Assert.Throws<ArgumentException>(() => new Line4RocketRecipe("", "v"));
            Assert.Throws<ArgumentException>(() => new Line4RocketRecipe("h", null));
        }
    }

    public sealed class BoosterRecipeRegistryTests
    {
        private sealed class FixedRecipe : IBoosterRecipe
        {
            private readonly string id;
            private readonly bool accepts;

            public FixedRecipe(int priority, string id, bool accepts)
            {
                Priority = priority;
                this.id = id;
                this.accepts = accepts;
            }

            public int Priority { get; }

            public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
            {
                if (!accepts)
                {
                    spawn = default(BoosterSpawn);
                    return false;
                }

                spawn = new BoosterSpawn(group.AnchorCell, id);
                return true;
            }
        }

        private static string Create(BoosterRecipeRegistry registry)
        {
            BoosterSpawn spawn;
            MatchGroup group = Groups.Horizontal(0, 0, 4);
            return registry.TryCreate(in group, out spawn) ? spawn.PieceId : null;
        }

        [Test]
        public void EmptyRegistry_CreatesNothing()
        {
            Assert.IsNull(Create(new BoosterRecipeRegistry()));
        }

        [Test]
        public void HigherPriority_IsTriedFirst_RegardlessOfRegistrationOrder()
        {
            BoosterRecipeRegistry registry = new BoosterRecipeRegistry();
            registry.Register(new FixedRecipe(10, "low", true));
            registry.Register(new FixedRecipe(50, "high", true));
            registry.Register(new FixedRecipe(30, "mid", true));
            Assert.AreEqual("high", Create(registry));
        }

        [Test]
        public void EqualPriority_FirstRegisteredWins()
        {
            BoosterRecipeRegistry registry = new BoosterRecipeRegistry();
            registry.Register(new FixedRecipe(10, "first", true));
            registry.Register(new FixedRecipe(10, "second", true));
            Assert.AreEqual("first", Create(registry));
        }

        [Test]
        public void NonMatchingRecipes_AreSkipped_UntilOneMatches()
        {
            BoosterRecipeRegistry registry = new BoosterRecipeRegistry();
            registry.Register(new FixedRecipe(90, "never", false));
            registry.Register(new FixedRecipe(20, "fallback", true));
            Assert.AreEqual("fallback", Create(registry));
        }

        [Test]
        public void Register_Null_Throws_AndCountGrows()
        {
            BoosterRecipeRegistry registry = new BoosterRecipeRegistry();
            Assert.Throws<ArgumentNullException>(() => registry.Register(null));
            registry.Register(new FixedRecipe(1, "a", true));
            Assert.AreEqual(1, registry.Count);
        }

        [Test]
        public void DefaultRecipes_HaveTheLine4Rocket()
        {
            BoosterRecipeRegistry registry = DefaultPieces.CreateRecipes();
            Assert.AreEqual(1, registry.Count);
            Assert.AreEqual("rocket-h", Create(registry));
        }

        [Test]
        public void BoosterSpawn_RequiresAnId()
        {
            Assert.Throws<ArgumentException>(() => new BoosterSpawn(new GridPos(0, 0), ""));
        }
    }
}
