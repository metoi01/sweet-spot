using System;
using System.Collections.Generic;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;

namespace SweetSpot.Core.Session
{
    /// <summary>
    /// Bir hamlenin zincirleme çözümü: eşleşme, booster etkinleşmesi, engel hasarı, yerçekimi ve dolum; yeni eşleşme kalmayana dek.
    /// Oturumun tahtası, hedefleri ve dolum kaynağı üzerinde çalışır (oturum başına bir örnek; klon kendi örneğini kurar).
    /// Teklif akışı, durum ve sayaçlar <see cref="GameSession"/>'dadır; burada yoktur.
    /// </summary>
    internal sealed class CascadeResolver
    {
        /// <summary>Bir hamledeki kaskad adımı üst sınırı (sonsuz döngü kalkanı).</summary>
        public const int MaxSteps = 200;

        private readonly Board board;
        private readonly GoalTracker goals;
        private readonly IRefillSource refill;
        private readonly PieceRegistry pieces;
        private readonly BoosterRecipeRegistry recipes;

        public CascadeResolver(Board board, GoalTracker goals, IRefillSource refill, PieceRegistry pieces, BoosterRecipeRegistry recipes)
        {
            this.board = board;
            this.goals = goals;
            this.refill = refill;
            this.pieces = pieces;
            this.recipes = recipes;
        }

        // Hamle sonrası zincirleme çözüm: eşleşme, booster, yerçekimi, dolum; yeni eşleşme kalmayana dek. Sonraki boş adım numarasını döner.
        public int Settle(List<BoardEvent> events, GridPos swapA, GridPos swapB)
        {
            bool hasSwap = true;
            int step = 0;
            while (true)
            {
                if (step >= MaxSteps) throw new InvalidOperationException("kaskad " + MaxSteps + " adımı aştı");
                IReadOnlyList<MatchGroup> groups = hasSwap ? MatchFinder.Find(board, pieces, swapA, swapB) : MatchFinder.Find(board, pieces);
                List<GridPos> queue = new List<GridPos>();
                if (hasSwap)
                {
                    AddIfBooster(queue, swapA);
                    AddIfBooster(queue, swapB);
                }

                if (groups.Count == 0 && queue.Count == 0) break;
                ResolveStep(events, step, groups, queue);
                step++;
                hasSwap = false;
            }

            return step;
        }

        private void AddIfBooster(List<GridPos> queue, GridPos pos)
        {
            Piece p = board.Get(pos);
            if (p.IsPiece && pieces.BehaviorOf(p.Type).IsBooster) queue.Add(pos);
        }

        private void ResolveStep(List<BoardEvent> events, int step, IReadOnlyList<MatchGroup> groups, List<GridPos> queue)
        {
            int w = board.Width;
            int n = w * board.Height;
            int[] progressBefore = goals.ProgressSnapshot();
            bool[] inGroup = new bool[n];

            for (int g = 0; g < groups.Count; g++)
            {
                events.Add(new MatchEvent(step, groups[g]));
                IReadOnlyList<GridPos> cells = groups[g].Cells;
                for (int i = 0; i < cells.Count; i++) inGroup[board.IndexOf(cells[i])] = true;
            }

            // Eşleşen taşlar yok olur; booster taşlar yok olmaz, etkinleşme kuyruğuna girer. Tarif varsa booster doğar.
            for (int g = 0; g < groups.Count; g++)
            {
                MatchGroup group = groups[g];
                BoosterSpawn spawn;
                bool hasSpawn = recipes.TryCreate(in group, out spawn);
                int spawnType = -1;
                if (hasSpawn)
                {
                    if (!group.Contains(spawn.Cell)) throw new InvalidOperationException("tarif, eşleşme dışında bir hücreye booster verdi: " + spawn.Cell);
                    if (!pieces.TryGetById(spawn.PieceId, out spawnType))
                        throw new InvalidOperationException("tarif kayıtlı olmayan bir taş verdi: " + spawn.PieceId);
                }

                IReadOnlyList<GridPos> cells = group.Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    Piece piece = board.Get(cells[i]);
                    if (!piece.IsPiece) continue;
                    if (pieces.BehaviorOf(piece.Type).IsBooster)
                    {
                        queue.Add(cells[i]);
                        continue;
                    }

                    Destroy(events, step, cells[i], piece);
                }

                if (hasSpawn) SpawnBooster(events, step, spawn.Cell, spawnType);
            }

            // Eşleşmeye komşu taşlar (engeller) bu adımda en çok bir kez hasar görür.
            bool[] near = new bool[n];
            for (int g = 0; g < groups.Count; g++)
            {
                IReadOnlyList<GridPos> cells = groups[g].Cells;
                for (int i = 0; i < cells.Count; i++)
                {
                    MarkNeighbor(near, inGroup, cells[i].Offset(-1, 0));
                    MarkNeighbor(near, inGroup, cells[i].Offset(1, 0));
                    MarkNeighbor(near, inGroup, cells[i].Offset(0, -1));
                    MarkNeighbor(near, inGroup, cells[i].Offset(0, 1));
                }
            }

            for (int idx = 0; idx < n; idx++)
            {
                if (!near[idx]) continue;
                GridPos pos = new GridPos(idx / w, idx % w);
                Piece before = board.Get(pos);
                if (!before.IsPiece) continue;
                Piece after = before;
                HitResult result = pieces.BehaviorOf(before.Type).OnAdjacentMatch(ref after);
                ApplyHit(events, step, pos, before, after, result);
            }

            ActivateBoosters(events, step, queue);

            int[] progressAfter = goals.ProgressSnapshot();
            for (int i = 0; i < progressAfter.Length; i++)
            {
                if (progressAfter[i] != progressBefore[i]) events.Add(new GoalProgressEvent(step, i, progressAfter[i], goals[i].Target));
            }

            IReadOnlyList<FallMove> falls = GravityResolver.Apply(board, pieces);
            for (int i = 0; i < falls.Count; i++) events.Add(new FallEvent(step, falls[i].From, falls[i].To, falls[i].Piece));

            // Dolum: her sütunda boş hücreler alttan yukarı, sütunun kendi kuyruğundan doldurulur.
            for (int c = 0; c < board.Width; c++)
            {
                for (int r = board.Height - 1; r >= 0; r--)
                {
                    if (!board.Get(r, c).IsEmpty) continue;
                    int queueIndex;
                    int type = refill.Take(c, out queueIndex);
                    Piece spawned = pieces.Create(type);
                    board.Set(new GridPos(r, c), spawned);
                    events.Add(new SpawnEvent(step, c, queueIndex, r, spawned));
                }
            }
        }

        // Booster doğum sözleşmesi (IBoosterRecipe belgesinde): hücre eşleşme sonrası boştur (taşlar yok edildi) ya da eşleşmeye katılan,
        // yok edilmeyip etkinleşme kuyruğuna giren bir booster'ı tutar; ikinci durumda yeni booster doğmaz (var olan booster'ın yerini
        // almaz). Başka bir doluluk invaryantı ihlalidir: sessizce atlamak yerine istisna (oturum faulted olur).
        // Bu istisna dalı SAVUNMA AMAÇLIDIR ve normal akışta ULAŞILAMAZ (grup hücreleri Destroy ile boşaltılır, yalnız eşleşen
        // booster kalır); kayıtlı davranışlarla tetiklenemediği için testi yoktur, bir davranış sözleşmeyi bozarsa görünür olsun diye durur.
        private void SpawnBooster(List<BoardEvent> events, int step, GridPos cell, int spawnType)
        {
            Piece occupant = board.Get(cell);
            if (occupant.IsEmpty)
            {
                Piece booster = pieces.Create(spawnType);
                board.Set(cell, booster);
                events.Add(new BoosterCreatedEvent(step, cell, booster));
            }
            else if (!occupant.IsPiece || !pieces.BehaviorOf(occupant.Type).IsBooster)
            {
                throw new InvalidOperationException("tarifin hücresi eşleşme sonrası ne boş ne booster: " + cell);
            }
        }

        private void MarkNeighbor(bool[] near, bool[] inGroup, GridPos p)
        {
            if (!board.InBounds(p)) return;
            int idx = board.IndexOf(p);
            if (!inGroup[idx]) near[idx] = true;
        }

        // Etkinleşme kuyruğunu sırayla işler. Etkinleşen booster tüketilir; etki alanındaki başka bir booster zincirleme etkinleşir.
        private void ActivateBoosters(List<BoardEvent> events, int step, List<GridPos> queue)
        {
            bool[] activated = new bool[board.Width * board.Height];
            int next = 0;
            while (next < queue.Count)
            {
                GridPos pos = queue[next++];
                int posIndex = board.IndexOf(pos);
                if (activated[posIndex]) continue;
                Piece piece = board.Get(pos);
                if (!piece.IsPiece) continue;
                IPieceBehavior behavior = pieces.BehaviorOf(piece.Type);
                if (!behavior.IsBooster) continue;
                activated[posIndex] = true;
                events.Add(new BoosterActivatedEvent(step, pos, piece));

                MarkCollector collector = new MarkCollector(board);
                behavior.OnActivated(collector, pos);
                Destroy(events, step, pos, piece);

                List<GridPos> marked = collector.MarkedInOrder();
                for (int i = 0; i < marked.Count; i++)
                {
                    GridPos target = marked[i];
                    if (target == pos) continue;
                    Piece before = board.Get(target);
                    if (!before.IsPiece) continue;
                    IPieceBehavior targetBehavior = pieces.BehaviorOf(before.Type);
                    if (targetBehavior.IsBooster)
                    {
                        if (!activated[board.IndexOf(target)]) queue.Add(target);
                        continue;
                    }

                    Piece after = before;
                    HitResult result = targetBehavior.OnDirectHit(ref after);
                    ApplyHit(events, step, target, before, after, result);
                }
            }
        }

        private void ApplyHit(List<BoardEvent> events, int step, GridPos pos, Piece before, Piece after, HitResult result)
        {
            switch (result)
            {
                case HitResult.Damaged:
                    board.Set(pos, after);
                    events.Add(new PieceDamagedEvent(step, pos, after));
                    break;
                case HitResult.Destroyed:
                    Destroy(events, step, pos, before);
                    break;
            }
        }

        private void Destroy(List<BoardEvent> events, int step, GridPos pos, Piece piece)
        {
            board.Set(pos, Piece.Empty);
            events.Add(new PieceDestroyedEvent(step, pos, piece));
            goals.OnPieceDestroyed(in piece, pieces.Get(piece.Type));
        }

        private sealed class MarkCollector : IBoardOps
        {
            private readonly Board source;
            private readonly bool[] marked;

            public MarkCollector(Board source)
            {
                this.source = source;
                marked = new bool[source.Width * source.Height];
            }

            public int Width => source.Width;

            public int Height => source.Height;

            public Piece Get(GridPos p)
            {
                return source.Get(p);
            }

            public bool InBounds(GridPos p)
            {
                return source.InBounds(p);
            }

            public void MarkHit(GridPos p)
            {
                if (source.InBounds(p)) marked[source.IndexOf(p)] = true;
            }

            public List<GridPos> MarkedInOrder()
            {
                List<GridPos> result = new List<GridPos>();
                for (int i = 0; i < marked.Length; i++)
                {
                    if (marked[i]) result.Add(new GridPos(i / source.Width, i % source.Width));
                }

                return result;
            }
        }
    }
}
