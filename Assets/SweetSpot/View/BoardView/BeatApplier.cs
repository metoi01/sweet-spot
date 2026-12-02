using System.Collections.Generic;
using SweetSpot.Core.Events;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;
using SweetSpot.View.Springs;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Bir vuruşun olaylarını görünür tahtaya uygular (takas, geçersiz takas, eşleşme, düşme ve dolum, karıştırma). Görünür tahta
    /// olaylarla aynı sırayla değişir (BoardReplay sözleşmesi); her taşa yeni bir yay hedefi verilir, konum ve hız korunur
    /// (yarıda tutma). Vuruşa katılan yaylar dönen <see cref="MotionRun"/>'a eklenir: sıralayıcı kapıları bunlardan okur.
    /// Görünür tahta durumu <see cref="BoardPresenter"/>'dadır; bu sınıf yalnız onu olaylara göre değiştirir.
    /// </summary>
    internal sealed class BeatApplier
    {
        private readonly BoardPresenter board;

        public BeatApplier(BoardPresenter board)
        {
            this.board = board;
        }

        /// <summary>Giriş dışındaki vuruşu uygular. Tahtaya dokunmayan vuruşlar (teklif, bitiş, ek hamle) boş bir çalıştırıcı döner.</summary>
        public IBeatRun Apply(Beat beat)
        {
            MotionRun run = new MotionRun();
            switch (beat.Kind)
            {
                case BeatKind.Swap:
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        SwapEvent swap = beat.Events[i] as SwapEvent;
                        if (swap != null) ApplySwap(swap, run);
                    }

                    break;
                case BeatKind.Reject:
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        SwapRejectedEvent reject = beat.Events[i] as SwapRejectedEvent;
                        if (reject != null) ApplyReject(reject, run);
                    }

                    break;
                case BeatKind.Clear:
                    ApplyClear(beat, run);
                    break;
                case BeatKind.Drop:
                    ApplyDrop(beat, run);
                    break;
                case BeatKind.Shuffle:
                    for (int i = 0; i < beat.Events.Count; i++)
                    {
                        ShuffleEvent shuffle = beat.Events[i] as ShuffleEvent;
                        if (shuffle != null) ApplyShuffle(shuffle, run);
                    }

                    break;
            }

            return run;
        }

        private void ApplySwap(SwapEvent swap, MotionRun run)
        {
            TileView ta = board.Take(swap.A);
            TileView tb = board.Take(swap.B);
            board.Put(swap.A, tb);
            board.Put(swap.B, ta);
            if (ta != null)
            {
                ta.MoveTo(swap.B.Column, swap.B.Row, FeelWords.Swap);
                ta.GrowTo(1f, 1f, FeelWords.Swap);
                ta.BringToFront();
                run.Add(ta.Motion.X);
                run.Add(ta.Motion.Y);
                run.AddTile(ta);
            }

            if (tb != null)
            {
                tb.MoveTo(swap.A.Column, swap.A.Row, FeelWords.Swap);
                tb.GrowTo(1f, 1f, FeelWords.Swap);
                run.Add(tb.Motion.X);
                run.Add(tb.Motion.Y);
                run.AddTile(tb);
            }

            board.ShowSelection(null);
        }

        private void ApplyReject(SwapRejectedEvent reject, MotionRun run)
        {
            TileView ta = board.TileAt(reject.A);
            TileView tb = board.TileAt(reject.B);
            float dx = reject.B.Column - reject.A.Column;
            float dy = reject.B.Row - reject.A.Row;
            if (ta != null)
            {
                ta.Nudge(dx * BoardPresenter.RejectSpeed, dy * BoardPresenter.RejectSpeed);
                run.Add(ta.Motion.X);
                run.Add(ta.Motion.Y);
                run.AddTile(ta);
            }

            if (tb != null)
            {
                tb.Nudge(-dx * BoardPresenter.RejectSpeed, -dy * BoardPresenter.RejectSpeed);
                run.Add(tb.Motion.X);
                run.Add(tb.Motion.Y);
                run.AddTile(tb);
            }
        }

        private void ApplyClear(Beat beat, MotionRun run)
        {
            for (int i = 0; i < beat.Events.Count; i++)
            {
                BoardEvent e = beat.Events[i];
                PieceDamagedEvent damaged = e as PieceDamagedEvent;
                if (damaged != null)
                {
                    TileView tile = board.TileAt(damaged.At);
                    if (tile != null)
                    {
                        tile.SetPiece(damaged.After, board.AppearanceOf(damaged.After));
                        tile.Shake();
                        run.Add(tile.Motion.Scale);
                        run.AddTile(tile);
                    }

                    continue;
                }

                BoosterActivatedEvent activated = e as BoosterActivatedEvent;
                if (activated != null)
                {
                    TileView tile = board.TileAt(activated.At);
                    if (tile != null) tile.Pop(BoardPresenter.ActivationImpulse);
                    continue;
                }

                PieceDestroyedEvent destroyed = e as PieceDestroyedEvent;
                if (destroyed != null)
                {
                    TileView tile = board.Take(destroyed.At);
                    if (tile == null) continue;
                    bool booster = tile.Appearance.Kind == TileKind.RocketHorizontal || tile.Appearance.Kind == TileKind.RocketVertical;
                    tile.Vanish(booster);
                    board.Bury(tile);
                    run.Add(tile.Motion.Scale);
                    run.AddTile(tile);
                    run.Add(tile.Motion.Alpha);
                    continue;
                }

                BoosterCreatedEvent created = e as BoosterCreatedEvent;
                if (created != null)
                {
                    TileView tile = board.CreateTile(created.Piece);
                    tile.PlaceAt(created.At.Column, created.At.Row, BoardPresenter.BoosterBirthScale, 1f);
                    tile.GrowTo(1f, 1f, FeelWords.Pop);
                    board.Put(created.At, tile);
                    board.AddTileView(tile);
                    run.Add(tile.Motion.Scale);
                    run.AddTile(tile);
                }
            }
        }

        private void ApplyDrop(Beat beat, MotionRun run)
        {
            HashSet<int> touchedColumns = new HashSet<int>();
            for (int i = 0; i < beat.Events.Count; i++)
            {
                FallEvent fall = beat.Events[i] as FallEvent;
                if (fall != null)
                {
                    TileView tile = board.Take(fall.From);
                    if (tile == null) continue;
                    board.Put(fall.To, tile);
                    tile.MoveTo(fall.To.Column, fall.To.Row, FeelWords.Fall);
                    run.Add(tile.Motion.Y);
                    run.AddTile(tile);
                    continue;
                }

                SpawnEvent spawn = beat.Events[i] as SpawnEvent;
                if (spawn != null)
                {
                    int c = spawn.Column;
                    int k = board.ConsumeSpawn(c);
                    List<TileView> strip = board.Strip(c);
                    TileView tile;
                    if (strip.Count > 0)
                    {
                        tile = strip[0];
                        strip.RemoveAt(0);
                        tile.SetPiece(spawn.Piece, board.AppearanceOf(spawn.Piece));
                    }
                    else
                    {
                        tile = board.CreateTile(spawn.Piece);
                        tile.PlaceAt(c, BoardGeometry.StripSlotOriginY(k), BoardGeometry.StripTileScale, 0f);
                        board.AddTileView(tile);
                    }

                    board.Put(new GridPos(spawn.Row, c), tile);
                    tile.MoveTo(c, spawn.Row, FeelWords.Fall);
                    tile.GrowTo(1f, 1f, FeelWords.Swap);
                    run.Add(tile.Motion.Y);
                    run.AddTile(tile);
                    touchedColumns.Add(c);
                }
            }

            foreach (int c in touchedColumns) RefreshStrip(c, run);
        }

        // Tüketilen taşlardan sonra şeridi yeniden kurar: kalan taşlar bir yuva aşağı kayar, yeni önizleme taşları yukarıdan solarak gelir.
        private void RefreshStrip(int c, MotionRun run)
        {
            if (board.Timeline == null || board.PreviewDepth == 0) return;
            List<int> want = board.Timeline.PreviewAfter(c, board.Consumed(c));
            List<TileView> list = board.Strip(c);
            for (int slot = 0; slot < want.Count; slot++)
            {
                if (slot < list.Count)
                {
                    TileView existing = list[slot];
                    if (existing.Piece.Type != want[slot]) existing.SetPiece(board.Pieces.Create(want[slot]), board.AppearanceOf(board.Pieces.Create(want[slot])));
                    existing.MoveTo(c, BoardGeometry.StripSlotOriginY(slot), FeelWords.Panel);
                    run.AddTile(existing);
                    continue;
                }

                TileView fresh = board.CreateTile(board.Pieces.Create(want[slot]));
                fresh.PlaceAt(c, BoardGeometry.StripSlotOriginY(slot) - 0.6f, BoardGeometry.StripTileScale, 0f);
                fresh.MoveTo(c, BoardGeometry.StripSlotOriginY(slot), FeelWords.Panel);
                fresh.Motion.Alpha.Go(BoardGeometry.StripTileAlpha);
                list.Add(fresh);
                run.AddTile(fresh);
                board.AddTileView(fresh);
            }

            while (list.Count > want.Count)
            {
                TileView extra = list[list.Count - 1];
                list.RemoveAt(list.Count - 1);
                extra.Vanish(false);
                board.Bury(extra);
                run.AddTile(extra);
            }
        }

        private void ApplyShuffle(ShuffleEvent shuffle, MotionRun run)
        {
            IReadOnlyList<ShuffleMove> moves = shuffle.Moves;
            TileView[] moving = new TileView[moves.Count];
            for (int i = 0; i < moves.Count; i++) moving[i] = board.TileAt(moves[i].From);
            for (int i = 0; i < moves.Count; i++) board.Take(moves[i].From);
            for (int i = 0; i < moves.Count; i++)
            {
                if (moving[i] == null) continue;
                board.Put(moves[i].To, moving[i]);
                moving[i].MoveTo(moves[i].To.Column, moves[i].To.Row, FeelWords.Swap);
                run.Add(moving[i].Motion.X);
                run.Add(moving[i].Motion.Y);
                run.AddTile(moving[i]);
            }
        }
    }
}
