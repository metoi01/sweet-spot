using System.Linq;
using NUnit.Framework;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Extension
{
    /// <summary>
    /// Genişleme kanıtı (tasarım belgesi §6): yeni engel (Crate, Glyph 'C', 2 can, YENİ IPieceBehavior) ve yeni booster tarifi
    /// (LOrT5BombRecipe + BombBehavior, 3x3 etki) YALNIZ bu test derlemesinde tanımlanır ve kurucuyla verilen kayıtlara eklenir.
    /// Çekirdek (Assets/SweetSpot/Core) bu testi ekleyen commit'te değişmez: `git diff --stat -- Assets/SweetSpot/Core` boştur.
    /// </summary>
    public sealed class ExtensionProofTests
    {
        // Yeni davranış: kasa yalnız isabet alır (komşu eşleşme ya da doğrudan vuruş), eşleşmez, takas edilmez.
        private sealed class CrateBehavior : IPieceBehavior
        {
            public bool CanMatch(in Piece piece) { return false; }

            public bool IsBooster => false;

            public HitResult OnAdjacentMatch(ref Piece piece) { return Hit(ref piece); }

            public HitResult OnDirectHit(ref Piece piece) { return Hit(ref piece); }

            public void OnActivated(IBoardOps ops, GridPos at) { }

            private static HitResult Hit(ref Piece piece)
            {
                piece = piece.WithHp(piece.Hp - 1);
                return piece.Hp <= 0 ? HitResult.Destroyed : HitResult.Damaged;
            }
        }

        // Yeni booster davranışı: etkinleşince çevresindeki 3x3 alanı işaretler.
        private sealed class BombBehavior : IPieceBehavior
        {
            public bool CanMatch(in Piece piece) { return false; }

            public bool IsBooster => true;

            public HitResult OnAdjacentMatch(ref Piece piece) { return HitResult.None; }

            public HitResult OnDirectHit(ref Piece piece) { return HitResult.Destroyed; }

            public void OnActivated(IBoardOps ops, GridPos at)
            {
                for (int dr = -1; dr <= 1; dr++)
                {
                    for (int dc = -1; dc <= 1; dc++) ops.MarkHit(at.Offset(dr, dc));
                }
            }
        }

        // Yeni tarif: L/T biçiminde en az 5 taşlık eşleşme bomba doğurur (öncelik rokettten yüksek).
        private sealed class LOrT5BombRecipe : IBoosterRecipe
        {
            private readonly string bombId;

            public LOrT5BombRecipe(string bombId)
            {
                this.bombId = bombId;
            }

            public int Priority => 200;

            public bool TryCreate(in MatchGroup group, out BoosterSpawn spawn)
            {
                if (group.Shape == MatchShape.LOrT && group.Cells.Count >= 5)
                {
                    spawn = new BoosterSpawn(group.AnchorCell, bombId);
                    return true;
                }

                spawn = default(BoosterSpawn);
                return false;
            }
        }

        // L biçimli beşli: takas (1,1)<->(0,1) kırmızıyı köşeye getirir. Kasa (2,2), L'nin iç köşesine komşudur.
        private const string Grid =
            "GRUGU\n" +
            "UGRRG\n" +
            "GRCUG\n" +
            "URGGU\n" +
            "GUUGR";

        private PieceRegistry reg;
        private BoosterRecipeRegistry recipes;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
            recipes = DefaultPieces.CreateRecipes();
        }

        private void RegisterExtensions()
        {
            reg.RegisterBehavior("crate", new CrateBehavior());
            reg.Register(new PieceDefinition("crate", 'C', "crate", -1, 2, false, false));
            reg.RegisterBehavior("bomb", new BombBehavior());
            reg.Register(new PieceDefinition("bomb", 'X', "bomb", -1, 1, true, true));
            recipes.Register(new LOrT5BombRecipe("bomb"));
        }

        private GameSession NewSession()
        {
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("ext", 5, 2, 3, "clear crate 1", Grid));
            return Fixtures.NewSession(reg, level, 1, null, Fixtures.InertRefill(reg, 5), null, null, recipes);
        }

        [Test]
        public void TheLevelTextWithTheNewLetter_ParsesOnlyAfterTheGlyphIsRegistered()
        {
            string text = Fixtures.LevelText("ext", 5, 2, 3, "collect red 1", Grid);
            LevelParseException before = Assert.Throws<LevelParseException>(() => LevelTextParser.Parse(text, reg));
            StringAssert.Contains("'C'", before.Message);
            RegisterExtensions();
            LevelDefinition level = LevelTextParser.Parse(text, reg);
            Assert.AreEqual(Fixtures.TypeOf(reg, 'C'), level.GetCell(2, 2));
        }

        [Test]
        public void TheCrate_BreaksOnTheSecondHit()
        {
            RegisterExtensions();
            int crate = Fixtures.TypeOf(reg, 'C');
            Piece piece = reg.Create(crate);
            Assert.AreEqual(2, piece.Hp);
            Assert.AreEqual(HitResult.Damaged, reg.BehaviorOf(crate).OnDirectHit(ref piece));
            Assert.AreEqual(1, piece.Hp);
            Assert.AreEqual(HitResult.Destroyed, reg.BehaviorOf(crate).OnAdjacentMatch(ref piece));
        }

        [Test]
        public void AnLShapedFive_SpawnsTheNewBomb_AndTheBombBreaksTheCrate_WithoutChangingTheCore()
        {
            RegisterExtensions();
            GameSession session = NewSession();
            int crate = Fixtures.TypeOf(reg, 'C');
            int bomb = Fixtures.TypeOf(reg, 'X');
            Assert.AreEqual(new Piece(crate, 2), session.PieceAt(new GridPos(2, 2)));

            // Hamle 1: (1,1) <-> (0,1). Kırmızı L oluşur (5 hücre), bomba doğar, komşu kasa ilk hasarını alır.
            MoveResult first = session.TrySwap(new GridPos(1, 1), new GridPos(0, 1));
            Assert.IsTrue(first.Accepted);
            MatchEvent match = first.Events.OfType<MatchEvent>().First();
            Assert.AreEqual(MatchShape.LOrT, match.Group.Shape);
            Assert.AreEqual(5, match.Group.Cells.Count);
            BoosterCreatedEvent created = first.Events.OfType<BoosterCreatedEvent>().Single();
            Assert.AreEqual(bomb, created.Piece.Type);
            Assert.AreEqual(new GridPos(1, 1), created.At, "bomba takas hücresinde doğar");
            PieceDamagedEvent damaged = first.Events.OfType<PieceDamagedEvent>().Single();
            Assert.AreEqual(new GridPos(2, 2), damaged.At);
            Assert.AreEqual(new Piece(crate, 1), damaged.After);
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(new Piece(bomb, 1), session.PieceAt(new GridPos(3, 1)), "bomba yerçekimiyle (3,1)'e düştü");

            // Hamle 2: bombayı (3,2) ile takas et; 3x3 alan kasayı (2,2) doğrudan vurur ve ikinci isabette kırar.
            MoveResult second = session.TrySwap(new GridPos(3, 1), new GridPos(3, 2));
            Assert.IsTrue(second.Accepted);
            Assert.AreEqual(1, second.Events.OfType<BoosterActivatedEvent>().Count());
            PieceDestroyedEvent broken = second.Events.OfType<PieceDestroyedEvent>().Single(e => e.Piece.Type == crate);
            Assert.AreEqual(new GridPos(2, 2), broken.At);
            Assert.AreEqual(SessionState.Won, session.State);
        }

        [Test]
        public void WithoutTheExtension_TheSameLShapedFiveSpawnsNoBomb()
        {
            // Kontrol: yeni tarif ve davranışlar kayıtta yoksa çekirdek aynı biçimde bomba üretmez. Seviye metni, kasa harfi
            // olmadan çözülebilsin diye kasa yerine kutu (B) kullanır.
            string grid = Grid.Replace('C', 'B');
            LevelDefinition level = Fixtures.Level(reg, Fixtures.LevelText("ctl", 5, 2, 3, "clear box 1", grid));
            GameSession session = Fixtures.NewSession(reg, level, 1);
            MoveResult result = session.TrySwap(new GridPos(1, 1), new GridPos(0, 1));
            Assert.AreEqual(5, result.Events.OfType<MatchEvent>().First().Group.Cells.Count, "aynı L biçimli beşli bulundu");
            Assert.AreEqual(0, result.Events.OfType<BoosterCreatedEvent>().Count(e => e.CascadeStep == 0), "ama ilk adımda bomba doğmadı");
        }
    }
}
