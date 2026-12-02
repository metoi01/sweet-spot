using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Pieces.Behaviors;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Pieces
{
    public sealed class PieceDefinitionTests
    {
        [Test]
        public void Constructor_ValidatesArguments()
        {
            Assert.Throws<ArgumentException>(() => new PieceDefinition("", 'A', "color", 0, 1, true, true));
            Assert.Throws<ArgumentException>(() => new PieceDefinition("a", 'A', "", 0, 1, true, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PieceDefinition("a", 'A', "color", -2, 1, true, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PieceDefinition("a", 'A', "color", 0, 0, true, true));
        }

        [Test]
        public void IsColor_FollowsColorId()
        {
            Assert.IsTrue(new PieceDefinition("a", 'A', "color", 0, 1, true, true).IsColor);
            Assert.IsFalse(new PieceDefinition("b", 'B', "blocker", -1, 1, false, false).IsColor);
        }
    }

    public sealed class PieceRegistryTests
    {
        private PieceRegistry reg;

        [SetUp]
        public void SetUp()
        {
            reg = DefaultPieces.CreateRegistry();
        }

        [Test]
        public void Default_HasFiveColorsBoxAndTwoRockets()
        {
            Assert.AreEqual(8, reg.Count);
            Assert.AreEqual(5, reg.ColorCount);
            for (int color = 0; color < 5; color++) Assert.AreEqual(color, reg.TypeOfColor(color), "renk türleri ilk beş tür");
            Assert.AreEqual("box", reg.Get(5).Id);
            Assert.AreEqual('B', reg.Get(5).Glyph);
            Assert.AreEqual("rocket-h", reg.Get(6).Id);
            Assert.AreEqual("rocket-v", reg.Get(7).Id);
        }

        [Test]
        public void GlyphAndIdLookups_ResolveTheSameType()
        {
            int byGlyph, byId;
            Assert.IsTrue(reg.TryGetByGlyph('B', out byGlyph));
            Assert.IsTrue(reg.TryGetById("box", out byId));
            Assert.AreEqual(byGlyph, byId);
        }

        [Test]
        public void GlyphLookup_IsCaseSensitive_Ordinal()
        {
            int type;
            Assert.IsTrue(reg.TryGetByGlyph('R', out type));
            Assert.IsFalse(reg.TryGetByGlyph('r', out type));
            Assert.IsFalse(reg.TryGetById("RED", out type));
            Assert.IsFalse(reg.TryGetById(null, out type));
        }

        [Test]
        public void DuplicateGlyph_IsRejectedAtRegistration()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() => reg.Register(new PieceDefinition("other", 'B', DefaultPieces.BlockerBehaviorKey, -1, 1, false, false)));
            StringAssert.Contains("Glyph zaten kayıtlı", ex.Message, "kayıt anında, anlaşılır mesajla reddedilmeli");
        }

        [Test]
        public void DuplicateId_IsRejectedAtRegistration()
        {
            ArgumentException ex = Assert.Throws<ArgumentException>(() => reg.Register(new PieceDefinition("box", 'Q', DefaultPieces.BlockerBehaviorKey, -1, 1, false, false)));
            StringAssert.Contains("Id zaten kayıtlı", ex.Message);
            int type;
            Assert.IsFalse(reg.TryGetByGlyph('Q', out type), "reddedilen tanım kısmen kaydedilmemeli");
        }

        [TestCase('.')]
        [TestCase('#')]
        [TestCase(' ')]
        public void ReservedGlyphs_AreRejected(char glyph)
        {
            Assert.Throws<ArgumentException>(() => reg.Register(new PieceDefinition("x", glyph, DefaultPieces.BlockerBehaviorKey, -1, 1, false, false)));
        }

        [Test]
        public void UnknownBehaviorKey_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => reg.Register(new PieceDefinition("x", 'Q', "yok-boyle-bir-davranis", -1, 1, false, false)));
        }

        [Test]
        public void ColorIds_MustBeContiguous()
        {
            Assert.Throws<ArgumentException>(() => reg.Register(new PieceDefinition("seventh", 'Q', DefaultPieces.ColorBehaviorKey, 6, 1, true, true)));
            int type = reg.Register(new PieceDefinition("sixth", 'Q', DefaultPieces.ColorBehaviorKey, 5, 1, true, true));
            Assert.AreEqual(6, reg.ColorCount);
            Assert.AreEqual(type, reg.TypeOfColor(5));
        }

        [Test]
        public void DuplicateBehaviorKey_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => reg.RegisterBehavior(DefaultPieces.ColorBehaviorKey, new ColorBehavior()));
            Assert.Throws<ArgumentNullException>(() => reg.RegisterBehavior("yeni", null));
        }

        [Test]
        public void Create_UsesMaxHp()
        {
            int crate = reg.Register(new PieceDefinition("crate2", 'Q', DefaultPieces.BlockerBehaviorKey, -1, 2, false, false));
            Assert.AreEqual(new Piece(crate, 2), reg.Create(crate));
        }

        [Test]
        public void RegistriesAreIndependent_NoSharedStaticState()
        {
            PieceRegistry other = DefaultPieces.CreateRegistry();
            other.Register(new PieceDefinition("only-in-other", 'Q', DefaultPieces.BlockerBehaviorKey, -1, 1, false, false));
            int type;
            Assert.IsFalse(reg.TryGetByGlyph('Q', out type));
            Assert.AreEqual(8, reg.Count);
            Assert.AreEqual(9, other.Count);
        }

        [Test]
        public void OutOfRangeLookups_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => reg.Get(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => reg.Get(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => reg.BehaviorOf(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => reg.TypeOfColor(5));
        }
    }

    public sealed class BehaviorTests
    {
        private sealed class MarkRecorder : IBoardOps
        {
            private readonly List<GridPos> marks = new List<GridPos>();

            public MarkRecorder(int width, int height)
            {
                Width = width;
                Height = height;
            }

            public int Width { get; }

            public int Height { get; }

            public IReadOnlyList<GridPos> Marks => marks;

            public Piece Get(GridPos p) { return Piece.Empty; }

            public bool InBounds(GridPos p) { return p.Row >= 0 && p.Row < Height && p.Column >= 0 && p.Column < Width; }

            public void MarkHit(GridPos p) { marks.Add(p); }
        }

        [Test]
        public void ColorBehavior_MatchesAndDiesOnHit_IgnoresAdjacency()
        {
            ColorBehavior behavior = new ColorBehavior();
            Piece piece = new Piece(0, 1);
            Assert.IsTrue(behavior.CanMatch(in piece));
            Assert.IsFalse(behavior.IsBooster);
            Assert.AreEqual(HitResult.None, behavior.OnAdjacentMatch(ref piece));
            Assert.AreEqual(new Piece(0, 1), piece);
            Assert.AreEqual(HitResult.Destroyed, behavior.OnDirectHit(ref piece));
        }

        [Test]
        public void BlockerBehavior_TakesOneHpPerHit_UntilDestroyed()
        {
            BlockerBehavior behavior = new BlockerBehavior();
            Piece piece = new Piece(5, 2);
            Assert.IsFalse(behavior.CanMatch(in piece));
            Assert.AreEqual(HitResult.Damaged, behavior.OnAdjacentMatch(ref piece));
            Assert.AreEqual(1, piece.Hp);
            Assert.AreEqual(HitResult.Destroyed, behavior.OnDirectHit(ref piece));
            Assert.AreEqual(0, piece.Hp);
        }

        [Test]
        public void BlockerBehavior_OneHpBlockerDiesOnFirstHit()
        {
            BlockerBehavior behavior = new BlockerBehavior();
            Piece piece = new Piece(5, 1);
            Assert.AreEqual(HitResult.Destroyed, behavior.OnAdjacentMatch(ref piece));
        }

        [Test]
        public void LineRocket_Horizontal_MarksWholeRowOnly()
        {
            LineRocketBehavior rocket = new LineRocketBehavior(true);
            MarkRecorder ops = new MarkRecorder(4, 3);
            rocket.OnActivated(ops, new GridPos(1, 2));
            Assert.AreEqual(4, ops.Marks.Count);
            for (int c = 0; c < 4; c++) Assert.That(ops.Marks, Does.Contain(new GridPos(1, c)));
            Assert.IsTrue(rocket.IsBooster);
            Piece piece = new Piece(6, 1);
            Assert.IsFalse(rocket.CanMatch(in piece));
        }

        [Test]
        public void LineRocket_Vertical_MarksWholeColumnOnly()
        {
            LineRocketBehavior rocket = new LineRocketBehavior(false);
            MarkRecorder ops = new MarkRecorder(4, 3);
            rocket.OnActivated(ops, new GridPos(1, 2));
            Assert.AreEqual(3, ops.Marks.Count);
            for (int r = 0; r < 3; r++) Assert.That(ops.Marks, Does.Contain(new GridPos(r, 2)));
        }

        [Test]
        public void LineRocket_IsDestroyedByDirectHit_IgnoresAdjacency()
        {
            LineRocketBehavior rocket = new LineRocketBehavior(true);
            Piece piece = new Piece(6, 1);
            Assert.AreEqual(HitResult.None, rocket.OnAdjacentMatch(ref piece));
            Assert.AreEqual(HitResult.Destroyed, rocket.OnDirectHit(ref piece));
        }

        [Test]
        public void DefaultPieces_BoxIsStaticUnswappableAndCannotMatch()
        {
            PieceRegistry reg = DefaultPieces.CreateRegistry();
            int box = Fixtures.TypeOf(reg, DefaultPieces.BoxGlyph);
            PieceDefinition def = reg.Get(box);
            Assert.IsFalse(def.FallsWithGravity);
            Assert.IsFalse(def.Swappable);
            Assert.IsFalse(def.IsColor);
            Piece piece = reg.Create(box);
            Assert.IsFalse(reg.BehaviorOf(box).CanMatch(in piece));
        }

        [Test]
        public void DefaultPieces_ColorsFallAndSwap()
        {
            PieceRegistry reg = DefaultPieces.CreateRegistry();
            for (int color = 0; color < 5; color++)
            {
                PieceDefinition def = reg.Get(reg.TypeOfColor(color));
                Assert.IsTrue(def.FallsWithGravity);
                Assert.IsTrue(def.Swappable);
                Assert.AreEqual(color, def.ColorId);
            }
        }

        [Test]
        public void DefaultPieces_ConstantsAreTheFrozenGlyphs()
        {
            Assert.AreEqual('R', DefaultPieces.RedGlyph);
            Assert.AreEqual('G', DefaultPieces.GreenGlyph);
            Assert.AreEqual('U', DefaultPieces.BlueGlyph);
            Assert.AreEqual('Y', DefaultPieces.YellowGlyph);
            Assert.AreEqual('P', DefaultPieces.PurpleGlyph);
            Assert.AreEqual('B', DefaultPieces.BoxGlyph);
            Assert.AreEqual('H', DefaultPieces.RocketHorizontalGlyph);
            Assert.AreEqual('V', DefaultPieces.RocketVerticalGlyph);
        }
    }
}
