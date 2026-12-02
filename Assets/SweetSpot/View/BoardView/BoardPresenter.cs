using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.View.Springs;

namespace SweetSpot.View.BoardView
{
    /// <summary>
    /// Tahta kartı: ızgara, Açık Dolum şeridi ve taşlar. Görünür tahta durumunu (hangi hücrede hangi taş görünümü) tutar ve yerleşimi yapar.
    /// Vuruşları (takas, eşleşme, düşme, karıştırma) <see cref="BeatApplier"/> uygular; giriş <see cref="EntranceRun"/>, odak ve seçim
    /// halkaları <see cref="BoardOverlay"/>'dır. Görünür tahta olaylarla aynı sırayla (BoardReplay sözleşmesi) değişir, hareket yaylardan gelir.
    /// Yarıda tutma: yeni vuruş başlarken önceki taşlar durmaz; yaylar yeni hedefe konum ve hızlarını koruyarak yönelir.
    /// Tahta çekirdeği bilmez: yalnız olayları ve anlık görüntüyü görür.
    /// </summary>
    public sealed class BoardPresenter : VisualElement
    {
        /// <summary>Geçersiz takasta taşın karşı yöne itilme hızı (kare/sn). Süre değil, itme: geri dönüşü Rebound yayı belirler.</summary>
        public const float RejectSpeed = 5f;

        /// <summary>Booster etkinleşirken taşın şişme darbesi.</summary>
        public const float ActivationImpulse = 1.4f;

        /// <summary>Booster doğarken başlangıç ölçeği.</summary>
        public const float BoosterBirthScale = 0.35f;

        /// <summary>Sürüklenen taşın parmağı izleyebileceği en uzak mesafe (kare kesri).</summary>
        public const float HoldReach = 0.38f;

        /// <summary>Seçili taşın kalkış ölçeği.</summary>
        public const float SelectedScale = 1.1f;

        /// <summary>Girişte bir sütun, önceki sütunun en alt taşı yolun bu kadarını gelince başlar (domino kapısı; süre değil durum).</summary>
        public const float EntranceLead = 0.2f;

        private readonly ITileSkin skin;
        private readonly MotionSettings settings;
        private readonly VisualElement backdropLayer;
        private readonly VisualElement stripBar;
        private readonly VisualElement well;
        private readonly VisualElement frame;
        private readonly FrameInsetData frameInset;
        private readonly VisualElement slotsLayer;
        private readonly VisualElement tilesLayer;
        private readonly BoardOverlay overlay;
        private readonly BeatApplier applier;
        private readonly List<TileView> dying = new List<TileView>();
        private readonly List<VisualElement> slots = new List<VisualElement>();

        private PieceRegistry pieces;
        private int columns;
        private int rows;
        private int previewDepth;
        private TileView[] grid = new TileView[0];
        private bool[] holes = new bool[0];
        private List<TileView>[] strips = new List<TileView>[0];
        private BoardGeometry geometry;
        private bool hasGeometry;
        private float availableWidth;
        private float availableHeight;
        private PreviewTimeline timeline;
        private int[] consumed = new int[0];
        private EntranceRun entrance;
        private TileView held;

        public BoardPresenter(ITileSkin skin, MotionSettings settings)
        {
            this.skin = skin ?? throw new ArgumentNullException(nameof(skin));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            name = "board";
            AddToClassList("board");
            style.overflow = Overflow.Hidden;
            focusable = true;
            tabIndex = 0;

            // Arka katman, aşağıdan yukarı: Açık Dolum şeridi, ızgaranın çikolata zemini, çerçeve (iç boşluğu şeffaf; ızgara oradan görünür).
            backdropLayer = Layer("board__backdrop");
            stripBar = Plate("board__strip");
            well = Plate("board__well");
            frame = Plate("board__frame");
            backdropLayer.Add(stripBar);
            backdropLayer.Add(well);
            backdropLayer.Add(frame);
            frameInset = GameArt.FrameInset();
            Texture2D frameTexture = GameArt.Frame();
            if (frameInset != null && frameTexture != null)
            {
                frame.style.backgroundImage = new StyleBackground(frameTexture);
                frame.style.unitySliceLeft = frameInset.left;
                frame.style.unitySliceTop = frameInset.top;
                frame.style.unitySliceRight = frameInset.right;
                frame.style.unitySliceBottom = frameInset.bottom;
            }
            else
            {
                frameInset = null;
                frame.style.display = DisplayStyle.None;
            }

            UiItemData barItem = GameArt.UiItem("preview-bar");
            Texture2D barTexture = GameArt.Ui("preview-bar");
            if (barItem != null && barTexture != null)
            {
                stripBar.style.backgroundImage = new StyleBackground(barTexture);
                stripBar.style.unitySliceLeft = barItem.left;
                stripBar.style.unitySliceTop = barItem.top;
                stripBar.style.unitySliceRight = barItem.right;
                stripBar.style.unitySliceBottom = barItem.bottom;
            }

            slotsLayer = Layer("board__slots");
            tilesLayer = Layer("board__tiles");
            VisualElement overlayLayer = Layer("board__overlay");
            Add(backdropLayer);
            Add(slotsLayer);
            Add(tilesLayer);
            Add(overlayLayer);
            overlay = new BoardOverlay(this, overlayLayer, settings);
            applier = new BeatApplier(this);
        }

        public int Columns => columns;

        public int Rows => rows;

        public int PreviewDepth => previewDepth;

        public BoardGeometry Geometry => geometry;

        /// <summary>Bütün taşlar ve halkalar durdu mu.</summary>
        public bool IsAtRest
        {
            get
            {
                if (dying.Count > 0) return false;
                for (int i = 0; i < grid.Length; i++)
                {
                    if (grid[i] != null && !grid[i].Motion.AtRest) return false;
                }

                for (int c = 0; c < strips.Length; c++)
                {
                    for (int i = 0; i < strips[c].Count; i++)
                    {
                        if (!strips[c][i].Motion.AtRest) return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Hücredeki taşın görünümü (boş ya da delikse null).</summary>
        public TileView TileAt(GridPos p)
        {
            if (p.Row < 0 || p.Row >= rows || p.Column < 0 || p.Column >= columns) return null;
            return grid[p.Row * columns + p.Column];
        }

        public bool IsHole(GridPos p)
        {
            if (p.Row < 0 || p.Row >= rows || p.Column < 0 || p.Column >= columns) return true;
            return holes[p.Row * columns + p.Column];
        }

        /// <summary>Şu anki görünür tahtanın çekirdek tahtasıyla karşılaştırılabilir anlık görüntüsü (testler ve doğrulama için).</summary>
        public BoardSnapshot VisualSnapshot()
        {
            Board board = new Board(columns, rows);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    GridPos pos = new GridPos(r, c);
                    TileView tile = grid[r * columns + c];
                    if (holes[r * columns + c]) board.Set(pos, Piece.Hole);
                    else if (tile != null) board.Set(pos, tile.Piece);
                }
            }

            return board.Snapshot();
        }

        /// <summary>Sütunun önizleme şeridindeki taş türleri (yuva 0 önce).</summary>
        public List<int> StripTypes(int column)
        {
            List<int> types = new List<int>();
            if (column < 0 || column >= strips.Length) return types;
            for (int i = 0; i < strips[column].Count; i++) types.Add(strips[column][i].Piece.Type);
            return types;
        }

        // ---- kurulum ve yerleşim ----

        /// <summary>
        /// Seviyeyi kurar: hücre yuvaları, taşlar ve önizleme şeridi. Taşlar görünmez ve tahtanın üstünde bekler;
        /// girişi <see cref="BeginBeat"/> ile <see cref="BeatKind.Entrance"/> vuruşu oynatır.
        /// </summary>
        public void Initialize(PieceRegistry registry, BoardSnapshot start, int depth, Func<int, IReadOnlyList<int>> preview)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (start == null) throw new ArgumentNullException(nameof(start));
            pieces = registry;
            columns = start.Width;
            rows = start.Height;
            previewDepth = depth;
            entrance = null;
            timeline = null;
            overlay.ClearSelection();
            held = null;
            tilesLayer.Clear();
            slotsLayer.Clear();
            slots.Clear();
            dying.Clear();
            grid = new TileView[rows * columns];
            holes = new bool[rows * columns];
            consumed = new int[columns];
            strips = new List<TileView>[columns];

            for (int c = 0; c < columns; c++)
            {
                strips[c] = new List<TileView>();
                for (int r = 0; r < rows; r++)
                {
                    Piece piece = start.Get(r, c);
                    int index = r * columns + c;
                    if (piece.IsHole)
                    {
                        holes[index] = true;
                        IHoleArt holeArt = skin as IHoleArt;
                        VisualElement holeVisual = holeArt == null ? null : holeArt.BuildHole();
                        if (holeVisual != null)
                        {
                            VisualElement hole = new VisualElement();
                            hole.AddToClassList("board__hole");
                            hole.pickingMode = PickingMode.Ignore;
                            hole.style.position = Position.Absolute;
                            hole.Add(holeVisual);
                            slotsLayer.Add(hole);
                            slots.Add(hole);
                            hole.userData = new Vector2Int(c, r);
                        }

                        continue;
                    }

                    VisualElement slot = new VisualElement();
                    slot.AddToClassList("board__slot");
                    slot.pickingMode = PickingMode.Ignore;
                    slot.style.position = Position.Absolute;
                    slotsLayer.Add(slot);
                    slots.Add(slot);
                    slot.userData = new Vector2Int(c, r);

                    if (!piece.IsPiece) continue;
                    TileView tile = CreateTile(piece);
                    tile.PlaceAt(c, r - rows - 1f, 0.6f, 0f);
                    grid[index] = tile;
                    tilesLayer.Add(tile);
                }

                IReadOnlyList<int> types = depth > 0 && preview != null ? preview(c) : null;
                for (int s = 0; types != null && s < types.Count && s < depth; s++)
                {
                    TileView strip = CreateTile(pieces.Create(types[s]));
                    strip.PlaceAt(c, BoardGeometry.StripSlotOriginY(s), BoardGeometry.StripTileScale, 0f);
                    strips[c].Add(strip);
                    tilesLayer.Add(strip);
                }
            }

            if (availableWidth > 0f && availableHeight > 0f) ApplyGeometry(BoardGeometry.Fit(columns, rows, previewDepth, availableWidth, availableHeight));
            else hasGeometry = false;
        }

        /// <summary>Kullanılabilir alana sığdırır (duyarlı yerleşim).</summary>
        public void SetAvailableSize(float width, float height)
        {
            availableWidth = width;
            availableHeight = height;
            if (columns < 1 || rows < 1 || !(width > 0f) || !(height > 0f)) return;
            BoardGeometry fit = BoardGeometry.Fit(columns, rows, previewDepth, width, height);
            if (hasGeometry && Mathf.Approximately(fit.Cell, geometry.Cell)) return;
            ApplyGeometry(fit);
        }

        private void ApplyGeometry(BoardGeometry g)
        {
            geometry = g;
            hasGeometry = true;
            style.width = g.Width;
            style.height = g.Height;
            Vector2 origin = new Vector2(g.OriginX, g.OriginY);
            float size = Mathf.Max(1f, g.Cell - g.Gap);
            for (int i = 0; i < slots.Count; i++)
            {
                Vector2Int cell = (Vector2Int)slots[i].userData;
                slots[i].style.width = size;
                slots[i].style.height = size;
                slots[i].style.left = origin.x + cell.x * g.Cell + g.Gap * 0.5f;
                slots[i].style.top = origin.y + cell.y * g.Cell + g.Gap * 0.5f;
            }

            ApplyBackdrop(g);
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] != null) grid[i].SetMetrics(g.Cell, g.Gap, origin);
            }

            for (int c = 0; c < strips.Length; c++)
            {
                for (int i = 0; i < strips[c].Count; i++) strips[c][i].SetMetrics(g.Cell, g.Gap, origin);
            }

            for (int i = 0; i < dying.Count; i++) dying[i].SetMetrics(g.Cell, g.Gap, origin);
            overlay.ApplyGeometry(g);
        }

        /// <summary>
        /// Arka katmanı yerleştirir: çerçeve ızgaranın çevresine, iç boşluğu ızgarayla hizalı oturur (kesicinin ölçtüğü boşluk, çerçeve
        /// kalınlığına ölçeklenir); şerit çerçevenin üstündeki alana, çikolata zemin ızgaranın arkasına gelir.
        /// </summary>
        private void ApplyBackdrop(BoardGeometry g)
        {
            float gridW = g.Columns * g.Cell;
            float gridH = g.Rows * g.Cell;
            float pad = g.Pad;
            Place(well, g.OriginX - pad * 0.5f, g.OriginY - pad * 0.5f, gridW + pad, gridH + pad);
            if (frameInset != null)
            {
                float average = (frameInset.left + frameInset.top + frameInset.right + frameInset.bottom) * 0.25f;
                float scale = pad / average;
                Place(frame, g.OriginX - frameInset.left * scale, g.OriginY - frameInset.top * scale,
                    gridW + (frameInset.left + frameInset.right) * scale, gridH + (frameInset.top + frameInset.bottom) * scale);
                UiPlates.SetScale(frame, scale);
            }

            if (previewDepth > 0)
            {
                // Plaka taşlara göre kurulur (kart genişliğinden ya da şerit yüksekliğinden değil): görünen gövde taşları her yönde eşit
                // iç boşlukla sarar, yuvarlak kapağa taş girmez. Tam piksele oturur (kesirli kenar tırtıklı görünürdü).
                StripPlate bar = g.StripPlateFor();
                stripBar.style.display = DisplayStyle.Flex;
                Place(stripBar, bar.Left, bar.Top, bar.Width, bar.Height);
                UiPlates.SetScale(stripBar, bar.Scale);
                UiItemData barItem = GameArt.UiItem("preview-bar");
                if (barItem != null)
                {
                    stripBar.style.unitySliceLeft = (int)bar.SideSlice(barItem.left);
                    stripBar.style.unitySliceRight = (int)bar.SideSlice(barItem.right);
                }
            }
            else
            {
                stripBar.style.display = DisplayStyle.None;
            }
        }

        private static void Place(VisualElement element, float x, float y, float width, float height)
        {
            element.style.left = x;
            element.style.top = y;
            element.style.width = width;
            element.style.height = height;
        }

        private static VisualElement Plate(string cls)
        {
            VisualElement plate = new VisualElement();
            plate.AddToClassList(cls);
            plate.pickingMode = PickingMode.Ignore;
            plate.style.position = Position.Absolute;
            return plate;
        }

        private static VisualElement Layer(string cls)
        {
            VisualElement layer = new VisualElement();
            layer.AddToClassList(cls);
            layer.pickingMode = PickingMode.Ignore;
            layer.style.position = Position.Absolute;
            layer.style.left = 0;
            layer.style.top = 0;
            layer.style.right = 0;
            layer.style.bottom = 0;
            return layer;
        }

        // ---- her kare ----

        /// <summary>Tüm taşların ve halkaların yaylarını ilerletir; biten ölü taşları kaldırır.</summary>
        public void Tick(float dt)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                if (grid[i] != null) grid[i].Tick(dt);
            }

            for (int c = 0; c < strips.Length; c++)
            {
                for (int i = 0; i < strips[c].Count; i++) strips[c][i].Tick(dt);
            }

            for (int i = dying.Count - 1; i >= 0; i--)
            {
                dying[i].Tick(dt);
                if (dying[i].IsGone)
                {
                    dying[i].RemoveFromHierarchy();
                    dying.RemoveAt(i);
                }
            }

            overlay.Tick(dt);
        }

        // ---- vuruşlar ----

        /// <summary>
        /// Vuruşu uygular: görünür tahta durumu olaylarla aynı sırayla değişir, taşlara yeni hedefler verilir.
        /// Taşların konumu ve hızı korunur (yarıda tutma). Sonuç vuruşlarını (teklif, bitiş) denetleyici işler.
        /// </summary>
        public IBeatRun BeginBeat(Beat beat, bool catchUp)
        {
            if (beat == null) throw new ArgumentNullException(nameof(beat));
            if (beat.Kind == BeatKind.Entrance)
            {
                entrance = new EntranceRun(this);
                entrance.Advance();
                return entrance;
            }

            return applier.Apply(beat);
        }

        /// <summary>Bir hamlenin önizleme zaman çizelgesi: dolum vuruşları şeridi bununla kaydırır.</summary>
        public void BeginMove(PreviewTimeline moveTimeline)
        {
            timeline = moveTimeline;
            consumed = new int[columns];
        }

        /// <summary>Yarıda tutma: girişte henüz başlamamış sütunlar hemen başlar.</summary>
        public void FastForward()
        {
            if (entrance != null) entrance.StartAll();
        }

        // ---- vuruş uygulayıcılarının görünür tahtaya erişimi (BeatApplier, EntranceRun) ----

        internal PieceRegistry Pieces => pieces;

        internal PreviewTimeline Timeline => timeline;

        /// <summary>Hücredeki taş görünümünü ızgaradan alır (hücre boşalır).</summary>
        internal TileView Take(GridPos p)
        {
            int index = p.Row * columns + p.Column;
            TileView tile = grid[index];
            grid[index] = null;
            return tile;
        }

        internal void Put(GridPos p, TileView tile)
        {
            grid[p.Row * columns + p.Column] = tile;
        }

        internal TileView CreateTile(Piece piece)
        {
            PieceDefinition def = pieces.Get(piece.Type);
            TileView tile = new TileView(piece, TileAppearance.From(def, piece), skin, settings);
            if (hasGeometry) tile.SetMetrics(geometry.Cell, geometry.Gap, new Vector2(geometry.OriginX, geometry.OriginY));
            return tile;
        }

        internal TileAppearance AppearanceOf(Piece piece)
        {
            return TileAppearance.From(pieces.Get(piece.Type), piece);
        }

        /// <summary>Yeni taş görünümünü taş katmanına ekler.</summary>
        internal void AddTileView(TileView tile)
        {
            tilesLayer.Add(tile);
        }

        /// <summary>Kaybolan taş: hareketi bitene kadar çizilir, sonra kaldırılır.</summary>
        internal void Bury(TileView tile)
        {
            dying.Add(tile);
        }

        /// <summary>Sütunun önizleme şeridi (yuva 0 önce; uygulayıcı değiştirir).</summary>
        internal List<TileView> Strip(int column)
        {
            return strips[column];
        }

        /// <summary>Bu hamlede sütundan şimdiye dek tüketilen dolum taşı sayısı.</summary>
        internal int Consumed(int column)
        {
            return consumed[column];
        }

        /// <summary>Sütundan bir dolum taşı tüketir; tüketimden önceki sırayı döner.</summary>
        internal int ConsumeSpawn(int column)
        {
            return consumed[column]++;
        }

        // ---- odak, seçim, tutma ----

        /// <summary>Klavye odağı halkasını hücreye götürür (yayla); <paramref name="visible"/> false ise söner.</summary>
        public void ShowFocus(GridPos? cell, bool visible)
        {
            overlay.ShowFocus(cell, visible);
        }

        /// <summary>Seçili taşı kaldırır (ölçek yayı) ve seçim halkasını gösterir; null seçimi kaldırır.</summary>
        public void ShowSelection(GridPos? cell)
        {
            overlay.ShowSelection(cell);
        }

        /// <summary>Sürüklenen taşın parmağı yayla izlemesi: hedef, hücre + sınırlı kayma (kare birimi).</summary>
        public void Hold(GridPos cell, Vector2 offsetCells)
        {
            TileView tile = TileAt(cell);
            if (tile == null) return;
            held = tile;
            Vector2 clamped = Vector2.ClampMagnitude(offsetCells, HoldReach);
            tile.Motion.X.Role(FeelWords.Follow);
            tile.Motion.Y.Role(FeelWords.Follow);
            tile.Motion.X.Go(cell.Column + clamped.x);
            tile.Motion.Y.Go(cell.Row + clamped.y);
        }

        /// <summary>Tutulan taşı bırakır: hücresine geri yönelir (yay, hız korunur).</summary>
        public void Release(GridPos cell)
        {
            TileView tile = TileAt(cell);
            if (tile != null)
            {
                tile.Motion.X.Role(FeelWords.Swap);
                tile.Motion.Y.Role(FeelWords.Swap);
                tile.Motion.X.Go(cell.Column);
                tile.Motion.Y.Go(cell.Row);
            }

            held = null;
        }

        /// <summary>İki hücreyi (örn. geçerli bir takasın iki taşı) kapsayan dikdörtgen, kart içi yerel piksel; ölçü yoksa boş.</summary>
        public Rect CellsLocalBounds(GridPos a, GridPos b)
        {
            if (!hasGeometry) return default(Rect);
            float x = geometry.OriginX + Math.Min(a.Column, b.Column) * geometry.Cell;
            float y = geometry.OriginY + Math.Min(a.Row, b.Row) * geometry.Cell;
            float w = (Math.Abs(a.Column - b.Column) + 1) * geometry.Cell;
            float h = (Math.Abs(a.Row - b.Row) + 1) * geometry.Cell;
            return new Rect(x, y, w, h);
        }

        /// <summary>Açık Dolum şeridinin kart içi yerel dikdörtgeni: çizilen plakanın görünen gövdesi (taşlara göre kurulan pill); ölçü yoksa boş.</summary>
        public Rect StripLocalBounds()
        {
            if (!hasGeometry || previewDepth < 1) return default(Rect);
            PxRect v = geometry.StripPlateFor().VisibleRect;
            return Rect.MinMaxRect(v.Left, v.Top, v.Right, v.Bottom);
        }

        /// <summary><see cref="CellsLocalBounds"/>'un panel (dünya) koordinatı.</summary>
        public Rect CellsWorldBounds(GridPos a, GridPos b)
        {
            Rect local = CellsLocalBounds(a, b);
            return local.width > 0f ? this.LocalToWorld(local) : default(Rect);
        }

        /// <summary><see cref="StripLocalBounds"/>'un panel (dünya) koordinatı.</summary>
        public Rect StripWorldBounds()
        {
            Rect local = StripLocalBounds();
            return local.width > 0f ? this.LocalToWorld(local) : default(Rect);
        }

        /// <summary>Şeridin yalnız verilen sütun aralığı (ilk..son dahil), kart içi yerel piksel; ölçü yoksa boş.</summary>
        public Rect StripColumnsLocalBounds(int first, int last)
        {
            Rect strip = StripLocalBounds();
            if (!(strip.width > 0f) || first < 0 || last < first || last >= columns) return default(Rect);
            // Sütunlar kendi hizasında (taşlar sütunlarının üstünde), dikeyde plakanın görünen gövdesi: halka plakanın dışına ve
            // "Sıradaki taşlar" açıklamasının üstüne taşmaz (plaka kartın üstünden başlar, açıklama kartın dışındadır).
            return new Rect(geometry.OriginX + first * geometry.Cell, strip.y, (last - first + 1) * geometry.Cell, strip.height);
        }

        /// <summary><see cref="StripColumnsLocalBounds"/>'un panel (dünya) koordinatı.</summary>
        public Rect StripColumnsWorldBounds(int first, int last)
        {
            Rect local = StripColumnsLocalBounds(first, last);
            return local.width > 0f ? this.LocalToWorld(local) : default(Rect);
        }

        /// <summary>Kart içi yerel konumdan hücre; ızgara dışındaysa false.</summary>
        public bool TryCellAt(Vector2 local, out GridPos cell)
        {
            cell = default(GridPos);
            if (!hasGeometry) return false;
            int row;
            int column;
            if (!geometry.TryCellAt(local.x, local.y, out row, out column)) return false;
            cell = new GridPos(row, column);
            return true;
        }
    }
}
