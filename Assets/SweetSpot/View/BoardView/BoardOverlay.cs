using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.View.Springs;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Tahtanın üst katmanı: klavye odağı halkası ve seçim halkası. İkisi de hücreye yayla gider ("follow"), saydamlıkla belirir ("focus");
    /// seçili taş ölçek yayıyla kalkar. <see cref="BoardPresenter"/>'dan ayrıldı: tahta durumu ile halka hareketi ayrı sorumluluk.
    /// </summary>
    internal sealed class BoardOverlay
    {
        private readonly BoardPresenter board;
        private readonly VisualElement focusRing;
        private readonly VisualElement selectRing;
        private readonly ElementMotion focusMotion;
        private readonly ElementMotion selectMotion;
        private GridPos? selected;

        public BoardOverlay(BoardPresenter board, VisualElement layer, MotionSettings settings)
        {
            this.board = board;
            focusRing = Ring("board__focus");
            selectRing = Ring("board__select");
            // Çift halka (dışı erik, içi krem): öğretici halkasıyla aynı dil; hem taşın üstünde hem çikolata zeminde okunur.
            VisualElement selectInner = new VisualElement();
            selectInner.AddToClassList("board__select-inner");
            selectInner.pickingMode = PickingMode.Ignore;
            selectRing.Add(selectInner);
            layer.Add(selectRing);
            layer.Add(focusRing);
            focusMotion = new ElementMotion(focusRing, settings);
            selectMotion = new ElementMotion(selectRing, settings);
            foreach (ElementMotion m in new[] { focusMotion, selectMotion })
            {
                m.X.Role(FeelWords.Follow);
                m.Y.Role(FeelWords.Follow);
                m.Alpha.Role(FeelWords.Focus);
                m.Place(0f, 0f, 1f, 0f);
            }
        }

        /// <summary>Seviye yeniden kurulurken seçimi unutur (taşlar zaten yenidir; hareket yok).</summary>
        public void ClearSelection()
        {
            selected = null;
        }

        public void ApplyGeometry(BoardGeometry g)
        {
            Vector2 origin = new Vector2(g.OriginX, g.OriginY);
            foreach (ElementMotion m in new[] { focusMotion, selectMotion })
            {
                m.UnitPx = g.Cell;
                m.BasePx = origin + new Vector2(g.Gap * 0.25f, g.Gap * 0.25f);
                m.MarkDirty();
            }

            focusRing.style.width = g.Cell - g.Gap * 0.5f;
            focusRing.style.height = g.Cell - g.Gap * 0.5f;
            selectRing.style.width = g.Cell - g.Gap * 0.5f;
            selectRing.style.height = g.Cell - g.Gap * 0.5f;
        }

        public void Tick(float dt)
        {
            focusMotion.Step(dt);
            selectMotion.Step(dt);
        }

        public void ShowFocus(GridPos? cell, bool visible)
        {
            if (cell.HasValue)
            {
                focusMotion.X.Go(cell.Value.Column);
                focusMotion.Y.Go(cell.Value.Row);
            }

            focusMotion.Alpha.Go(cell.HasValue && visible ? 1f : 0f);
        }

        public void ShowSelection(GridPos? cell)
        {
            if (selected.HasValue)
            {
                TileView previous = board.TileAt(selected.Value);
                if (previous != null) previous.GrowTo(1f, 1f, FeelWords.Press);
            }

            selected = cell;
            if (!cell.HasValue)
            {
                selectMotion.Alpha.Go(0f);
                return;
            }

            TileView tile = board.TileAt(cell.Value);
            if (tile != null) tile.GrowTo(BoardPresenter.SelectedScale, 1f, FeelWords.Press);
            selectMotion.X.Go(cell.Value.Column);
            selectMotion.Y.Go(cell.Value.Row);
            selectMotion.Alpha.Go(1f);
        }

        private static VisualElement Ring(string cls)
        {
            VisualElement ring = new VisualElement();
            ring.AddToClassList(cls);
            ring.pickingMode = PickingMode.Ignore;
            ring.style.position = Position.Absolute;
            ring.style.left = 0;
            ring.style.top = 0;
            return ring;
        }
    }
}
