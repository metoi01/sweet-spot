using System;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.InputHandling
{
    /// <summary>
    /// Tahtanın girdisi: dokunma/fare (sürükle ya da tıkla-tıkla) ve klavye (ok tuşları odak, Enter/Boşluk seç ve takas, Esc iptal).
    /// Mantık <see cref="BoardCursor"/> ve <see cref="SwapGesture"/>'de (saf C#); burası yalnız olayları onlara bağlar.
    /// Her dokunuş önce <see cref="Touched"/> çağırır: oynatma sürüyorsa kalan olaylar hızlanır (yarıda tutma).
    /// </summary>
    public sealed class BoardInputHandler
    {
        private readonly BoardPresenter board;
        private readonly BoardCursor cursor;

        private GridPos dragCell;
        private Vector2 dragStart;
        private bool dragging;
        private bool swapIssued;
        private bool moved;

        public BoardInputHandler(BoardPresenter board, BoardCursor cursor)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.cursor = cursor ?? throw new ArgumentNullException(nameof(cursor));
            CanInput = () => true;

            board.RegisterCallback<PointerDownEvent>(OnPointerDown);
            board.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            board.RegisterCallback<PointerUpEvent>(OnPointerUp);
            board.RegisterCallback<PointerCaptureOutEvent>(e => EndDrag());
            board.RegisterCallback<KeyDownEvent>(OnKeyDown);
            board.RegisterCallback<NavigationMoveEvent>(e =>
            {
                e.StopPropagation();
            });
            board.RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
            });
            board.RegisterCallback<FocusInEvent>(e => board.ShowFocus(cursor.Focus, KeyboardMode));
            board.RegisterCallback<FocusOutEvent>(e => board.ShowFocus(null, false));
        }

        /// <summary>Oyuncu şu an hamle yapabilir mi (oturum Playing ve teklif açık değil).</summary>
        public Func<bool> CanInput { get; set; }

        /// <summary>Her dokunuşta ilk iş çağrılır (yarıda tutma: kalan olaylar hızlanır).</summary>
        public Action Touched { get; set; }

        /// <summary>İki komşu hücrenin takası istendi; hamle kabul edildiyse true döner.</summary>
        public Func<GridPos, GridPos, bool> SwapRequested { get; set; }

        /// <summary>Son girdi klavye miydi: odak halkası yalnız klavye modunda görünür.</summary>
        public bool KeyboardMode { get; private set; }

        /// <summary>
        /// Klavye tuşunu işler (testler ve KeyDownEvent buradan geçer). Tuş tahtaya aitse true döner (olay tüketilir);
        /// Tab ve diğer tuşlar false döner, böylece Tab ile butonlara geçilebilir.
        /// </summary>
        public bool HandleKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftArrow: return Arrow(0, -1);
                case KeyCode.RightArrow: return Arrow(0, 1);
                case KeyCode.UpArrow: return Arrow(-1, 0);
                case KeyCode.DownArrow: return Arrow(1, 0);
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                case KeyCode.Space:
                    KeyboardMode = true;
                    Touched?.Invoke();
                    if (CanInput())
                    {
                        Apply(cursor.Activate());
                    }

                    board.ShowFocus(cursor.Focus, true);
                    return true;
                case KeyCode.Escape:
                    // Seçim varsa Esc yalnız onu iptal eder (olay tüketilir); seçim yoksa olay kökte ayarları açar (GameController.HandleEscape).
                    KeyboardMode = true;
                    if (!cursor.Cancel()) return false;
                    board.ShowSelection(null);
                    return true;
                default:
                    return false;
            }
        }

        private bool Arrow(int dRow, int dCol)
        {
            KeyboardMode = true;
            cursor.Move(dRow, dCol);
            board.ShowFocus(cursor.Focus, true);
            return true;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (HandleKey(evt.keyCode))
            {
                evt.StopPropagation();
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            KeyboardMode = false;
            board.ShowFocus(null, false);
            Touched?.Invoke();
            if (!CanInput()) return;
            GridPos cell;
            if (!board.TryCellAt(evt.localPosition, out cell)) return;
            TileView tile = board.TileAt(cell);
            if (tile == null) return;

            if (cursor.Selected.HasValue && cursor.Selected.Value != cell && cursor.Selected.Value.IsAdjacentTo(cell))
            {
                Apply(cursor.Select(cell));
                return;
            }

            dragCell = cell;
            dragStart = evt.localPosition;
            dragging = true;
            swapIssued = false;
            moved = false;
            board.CapturePointer(evt.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!dragging || swapIssued) return;
            Vector2 delta = (Vector2)evt.localPosition - dragStart;
            float cellPx = board.Geometry.Cell;
            if (!(cellPx > 0f)) return;
            if (delta.sqrMagnitude > 4f) moved = true;
            board.Hold(dragCell, delta / cellPx);
            GridPos direction = SwapGesture.Direction(delta.x, delta.y, cellPx);
            if (direction.Row == 0 && direction.Column == 0) return;
            GridPos target = dragCell.Offset(direction.Row, direction.Column);
            if (board.IsHole(target) || board.TileAt(target) == null) return;
            swapIssued = true;
            board.Release(dragCell);
            Request(dragCell, target);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (dragging && !swapIssued)
            {
                board.Release(dragCell);
                if (!moved) Apply(cursor.Select(dragCell));
            }

            EndDrag();
            if (board.HasPointerCapture(evt.pointerId)) board.ReleasePointer(evt.pointerId);
        }

        private void EndDrag()
        {
            dragging = false;
            swapIssued = false;
            moved = false;
        }

        private void Apply(CursorOutcome outcome)
        {
            switch (outcome.Action)
            {
                case CursorAction.Select:
                    board.ShowSelection(outcome.A);
                    break;
                case CursorAction.Deselect:
                    board.ShowSelection(null);
                    break;
                case CursorAction.Swap:
                    Request(outcome.A, outcome.B);
                    break;
            }
        }

        private void Request(GridPos a, GridPos b)
        {
            cursor.ClearSelection();
            board.ShowSelection(null);
            SwapRequested?.Invoke(a, b);
        }
    }
}
