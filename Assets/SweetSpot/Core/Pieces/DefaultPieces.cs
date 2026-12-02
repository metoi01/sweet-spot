using SweetSpot.Core.Boosters;
using SweetSpot.Core.Boosters.Recipes;
using SweetSpot.Core.Pieces.Behaviors;

namespace SweetSpot.Core.Pieces
{
    /// <summary>
    /// Varsayılan taş kümesi: 5 renk, kutu engeli ('B') ve iki çizgi roketi. Her çağrı yeni, bağımsız kayıt üretir
    /// (paylaşılan statik durum yok). Kimlikler ve harfler değişmez API'dir.
    /// </summary>
    public static class DefaultPieces
    {
        public const string ColorBehaviorKey = "color";
        public const string BlockerBehaviorKey = "blocker";
        public const string RocketHorizontalBehaviorKey = "rocket-h";
        public const string RocketVerticalBehaviorKey = "rocket-v";

        public const string RedId = "red";
        public const string GreenId = "green";
        public const string BlueId = "blue";
        public const string YellowId = "yellow";
        public const string PurpleId = "purple";
        public const string BoxId = "box";
        public const string RocketHorizontalId = "rocket-h";
        public const string RocketVerticalId = "rocket-v";

        public const char RedGlyph = 'R';
        public const char GreenGlyph = 'G';
        public const char BlueGlyph = 'U';
        public const char YellowGlyph = 'Y';
        public const char PurpleGlyph = 'P';
        public const char BoxGlyph = 'B';
        public const char RocketHorizontalGlyph = 'H';
        public const char RocketVerticalGlyph = 'V';

        /// <summary>Renk sırası (ColorId 0..4): red, green, blue, yellow, purple. Tür numaraları da 0..4'tür; kutu 5, roketler 6 ve 7.</summary>
        public static PieceRegistry CreateRegistry()
        {
            PieceRegistry registry = new PieceRegistry();
            registry.RegisterBehavior(ColorBehaviorKey, new ColorBehavior());
            registry.RegisterBehavior(BlockerBehaviorKey, new BlockerBehavior());
            registry.RegisterBehavior(RocketHorizontalBehaviorKey, new LineRocketBehavior(true));
            registry.RegisterBehavior(RocketVerticalBehaviorKey, new LineRocketBehavior(false));

            registry.Register(new PieceDefinition(RedId, RedGlyph, ColorBehaviorKey, 0, 1, true, true));
            registry.Register(new PieceDefinition(GreenId, GreenGlyph, ColorBehaviorKey, 1, 1, true, true));
            registry.Register(new PieceDefinition(BlueId, BlueGlyph, ColorBehaviorKey, 2, 1, true, true));
            registry.Register(new PieceDefinition(YellowId, YellowGlyph, ColorBehaviorKey, 3, 1, true, true));
            registry.Register(new PieceDefinition(PurpleId, PurpleGlyph, ColorBehaviorKey, 4, 1, true, true));
            registry.Register(new PieceDefinition(BoxId, BoxGlyph, BlockerBehaviorKey, -1, 1, false, false));
            registry.Register(new PieceDefinition(RocketHorizontalId, RocketHorizontalGlyph, RocketHorizontalBehaviorKey, -1, 1, true, true));
            registry.Register(new PieceDefinition(RocketVerticalId, RocketVerticalGlyph, RocketVerticalBehaviorKey, -1, 1, true, true));
            return registry;
        }

        /// <summary>Varsayılan tarif kaydı: yalnız <see cref="Line4RocketRecipe"/>.</summary>
        public static BoosterRecipeRegistry CreateRecipes()
        {
            BoosterRecipeRegistry recipes = new BoosterRecipeRegistry();
            recipes.Register(new Line4RocketRecipe(RocketHorizontalId, RocketVerticalId));
            return recipes;
        }
    }
}
