using NUnit.Framework;
using UnityEngine;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;
using SweetSpot.View.InputHandling;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.InputHandling
{
    public class InputTests
    {
        private static BoardCursor NewCursor(int rows = 5, int cols = 5, GridPos? hole = null, GridPos? crate = null)
        {
            return new BoardCursor(rows, cols,
                p => !hole.HasValue || p != hole.Value,
                p => (!hole.HasValue || p != hole.Value) && (!crate.HasValue || p != crate.Value));
        }

        [Test]
        public void Arrows_MoveFocus_ClampAtEdges()
        {
            BoardCursor cursor = NewCursor();
            Assert.That(cursor.Focus, Is.EqualTo(new GridPos(2, 2)));
            Assert.That(cursor.Move(0, 1), Is.True);
            Assert.That(cursor.Focus, Is.EqualTo(new GridPos(2, 3)));
            cursor.Move(0, 1);
            Assert.That(cursor.Move(0, 1), Is.False, "kenarda durur");
            Assert.That(cursor.Focus, Is.EqualTo(new GridPos(2, 4)));
            cursor.Move(-1, 0);
            cursor.Move(-1, 0);
            Assert.That(cursor.Move(-1, 0), Is.False);
            Assert.That(cursor.Focus, Is.EqualTo(new GridPos(0, 4)));
        }

        [Test]
        public void Arrows_SkipHoles()
        {
            BoardCursor cursor = NewCursor(hole: new GridPos(2, 3));
            Assert.That(cursor.Move(0, 1), Is.True);
            Assert.That(cursor.Focus, Is.EqualTo(new GridPos(2, 4)), "delik atlanır");
        }

        [Test]
        public void EnterSelectsThenSwapsWithAnAdjacentFocus()
        {
            BoardCursor cursor = NewCursor();
            CursorOutcome first = cursor.Activate();
            Assert.That(first.Action, Is.EqualTo(CursorAction.Select));
            Assert.That(cursor.Selected, Is.EqualTo((GridPos?)new GridPos(2, 2)));

            cursor.Move(0, 1);
            CursorOutcome second = cursor.Activate();
            Assert.That(second.Action, Is.EqualTo(CursorAction.Swap));
            Assert.That(second.A, Is.EqualTo(new GridPos(2, 2)));
            Assert.That(second.B, Is.EqualTo(new GridPos(2, 3)));
            Assert.That(cursor.Selected.HasValue, Is.False, "takastan sonra seçim kalkar");
        }

        [Test]
        public void EnterOnTheSelectedTile_Deselects_AndFarTileMovesTheSelection()
        {
            BoardCursor cursor = NewCursor();
            cursor.Activate();
            Assert.That(cursor.Activate().Action, Is.EqualTo(CursorAction.Deselect));
            Assert.That(cursor.Selected.HasValue, Is.False);

            cursor.Activate();
            cursor.Move(0, 1);
            cursor.Move(0, 1);
            CursorOutcome far = cursor.Activate();
            Assert.That(far.Action, Is.EqualTo(CursorAction.Select), "komşu değilse seçim taşınır, takas olmaz");
            Assert.That(cursor.Selected, Is.EqualTo((GridPos?)new GridPos(2, 4)));
        }

        [Test]
        public void Escape_CancelsTheSelection()
        {
            BoardCursor cursor = NewCursor();
            Assert.That(cursor.Cancel(), Is.False, "iptal edilecek seçim yok");
            cursor.Activate();
            Assert.That(cursor.Cancel(), Is.True);
            Assert.That(cursor.Selected.HasValue, Is.False);
        }

        [Test]
        public void NonSelectableTiles_CannotBeSelected()
        {
            BoardCursor cursor = NewCursor(crate: new GridPos(2, 2));
            Assert.That(cursor.Activate().Action, Is.EqualTo(CursorAction.None), "engel seçilemez");
            Assert.That(cursor.Selected.HasValue, Is.False);
        }

        [Test]
        public void SwapGesture_DominantAxisWins_AndBelowThresholdIsNothing()
        {
            Assert.That(SwapGesture.Direction(30f, 4f, 40f), Is.EqualTo(new GridPos(0, 1)));
            Assert.That(SwapGesture.Direction(-30f, 4f, 40f), Is.EqualTo(new GridPos(0, -1)));
            Assert.That(SwapGesture.Direction(3f, 30f, 40f), Is.EqualTo(new GridPos(1, 0)));
            Assert.That(SwapGesture.Direction(3f, -30f, 40f), Is.EqualTo(new GridPos(-1, 0)));
            Assert.That(SwapGesture.Direction(10f, 10f, 40f), Is.EqualTo(new GridPos(0, 0)), "eşik altı");
            Assert.That(SwapGesture.Direction(0f, 0f, 40f), Is.EqualTo(new GridPos(0, 0)));
        }

        [Test]
        public void SwapGesture_ThresholdScalesWithTheCell()
        {
            Assert.That(SwapGesture.Direction(20f, 0f, 40f), Is.EqualTo(new GridPos(0, 1)));
            Assert.That(SwapGesture.Direction(20f, 0f, 80f), Is.EqualTo(new GridPos(0, 0)));
        }

        [Test]
        public void Keyboard_DrivesTheRealBoard_ArrowsEnterAndEscape()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(10f);
            BoardInputHandler input = c.Input;
            Assert.That(input.CanInput(), Is.True);

            Assert.That(input.HandleKey(KeyCode.RightArrow), Is.True);
            Assert.That(c.Cursor.Focus, Is.EqualTo(new GridPos(4, 5)));
            Assert.That(input.KeyboardMode, Is.True);
            Assert.That(input.HandleKey(KeyCode.Space), Is.True);
            Assert.That(c.Cursor.Selected.HasValue, Is.True);
            Assert.That(input.HandleKey(KeyCode.Escape), Is.True);
            Assert.That(c.Cursor.Selected.HasValue, Is.False, "Esc seçimi iptal eder");
            Assert.That(input.HandleKey(KeyCode.Tab), Is.False, "Tab tahtaya ait değil: butonlara geçilebilsin");
        }

        [Test]
        public void Keyboard_CanPlayAWholeMove_WithoutAPointer()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(10f);
            SwapMove move = c.Session.GetValidMoves()[0];
            int movesBefore = c.Session.MovesLeft;
            // Odağı hamlenin ilk hücresine götür.
            while (c.Cursor.Focus.Row < move.A.Row) c.Input.HandleKey(KeyCode.DownArrow);
            while (c.Cursor.Focus.Row > move.A.Row) c.Input.HandleKey(KeyCode.UpArrow);
            while (c.Cursor.Focus.Column < move.A.Column) c.Input.HandleKey(KeyCode.RightArrow);
            while (c.Cursor.Focus.Column > move.A.Column) c.Input.HandleKey(KeyCode.LeftArrow);
            Assert.That(c.Cursor.Focus, Is.EqualTo(move.A));
            c.Input.HandleKey(KeyCode.Return);
            while (c.Cursor.Focus.Row < move.B.Row) c.Input.HandleKey(KeyCode.DownArrow);
            while (c.Cursor.Focus.Row > move.B.Row) c.Input.HandleKey(KeyCode.UpArrow);
            while (c.Cursor.Focus.Column < move.B.Column) c.Input.HandleKey(KeyCode.RightArrow);
            while (c.Cursor.Focus.Column > move.B.Column) c.Input.HandleKey(KeyCode.LeftArrow);
            c.Input.HandleKey(KeyCode.Return);

            Assert.That(c.Session.MovesLeft, Is.EqualTo(movesBefore - 1), "klavyeyle yapılan takas hamle harcar");
            c.RunUntilIdle(20f);
            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void Input_IsBlockedWhileASheetIsOpenOrTheSessionIsOver()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1") });
            c.RunUntilIdle(10f);
            SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
            c.RunUntilIdle(30f);
            Assert.That(c.Session.State, Is.Not.EqualTo(SweetSpot.Core.Session.SessionState.Playing));
            Assert.That(c.CanInput, Is.False);
            Assert.That(c.OnSwapRequested(move.A, move.B), Is.False);
        }
    }
}
