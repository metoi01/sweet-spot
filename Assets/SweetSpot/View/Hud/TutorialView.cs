using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.View.Springs;

namespace SweetSpot.View.Hud
{
    /// <summary>Öğretici adımı: her biri oyun ekranındaki gerçek bir öğeyi gösterir.</summary>
    public enum TutorialStep
    {
        /// <summary>Yer değiştirme: oyuncu halkalı iki taşı kendisi değiştirir (adım hamle yapılana dek bekler).</summary>
        Swap = 0,

        /// <summary>Hedef çipleri (az önceki hamlenin ilerlettiği çip).</summary>
        Goals = 1,

        /// <summary>Açık Dolum şeridi ("Sıradaki taşlar"; az önce düşen taşların önceden göründüğü sütunlar).</summary>
        Strip = 2,

        /// <summary>Hamle sayacı.</summary>
        Moves = 3
    }

    /// <summary>Öğretici adımlarının listesi ve metinleri (saf C#): seviyede olmayan şey anlatılmaz (hedef yoksa hedef adımı, şerit yoksa şerit adımı yok).</summary>
    public static class TutorialSteps
    {
        public static List<TutorialStep> For(int goalCount, int previewDepth)
        {
            List<TutorialStep> steps = new List<TutorialStep> { TutorialStep.Swap };
            if (goalCount > 0) steps.Add(TutorialStep.Goals);
            if (previewDepth > 0) steps.Add(TutorialStep.Strip);
            steps.Add(TutorialStep.Moves);
            return steps;
        }

        /// <summary>Hamle öncesi (ya da hamlenin dersi yokken) düz metin.</summary>
        public static string Text(TutorialStep step, int previewDepth)
        {
            return Text(step, previewDepth, null, false);
        }

        /// <summary>
        /// Adımın metni. Hamle oynandıysa (<paramref name="lesson"/>.Played) metin o hamlenin gerçek sonucunu söyler: toplanan miktar ve kalan,
        /// şeritte önceden görünüp düşen taş sayısı (yalnız doğrulananlar), kalan hamle. <paramref name="resumes"/>: öğretici bitince
        /// kesilen oyun mu sürer (yoksa seviye baştan başlar).
        /// </summary>
        public static string Text(TutorialStep step, int previewDepth, TutorialLesson lesson, bool resumes)
        {
            bool played = lesson != null && lesson.Played;
            switch (step)
            {
                case TutorialStep.Goals:
                    return played && lesson.GoalIndex >= 0 && lesson.GoalCollected > 0
                        ? Strings.TutorialGoalsAfter(lesson.GoalPieceId, lesson.GoalKind == SweetSpot.Core.Goals.GoalKind.ClearBlocker, lesson.GoalCollected, lesson.GoalRemaining)
                        : Strings.TutorialGoals;
                case TutorialStep.Strip:
                    return played && lesson.ShownAndFell > 0 ? Strings.TutorialStripAfter(previewDepth, lesson.ShownAndFell) : Strings.TutorialStrip(previewDepth);
                case TutorialStep.Moves:
                    return played ? Strings.TutorialMovesAfter(lesson.MovesAfter, resumes) : Strings.TutorialMoves;
                default:
                    return Strings.TutorialSwap;
            }
        }
    }

    /// <summary>
    /// Öğretici: sade bir kart (düz metin, "İleri" ve her zaman görünür "Geç") ve anlatılan öğenin çevresinde çift halka.
    /// İlk adım oynatarak öğretir: kartta "İleri" yoktur, katman dokunuşu geçirir ve tahta oynanır; adım, halkalı hamle gerçekten yapılıp
    /// oynatması bitince ilerler (denetleyici <see cref="Next"/>'i çağırır). Başka bir hamle denenirse kart kısa bir ipucuna döner
    /// (<see cref="ShowHint"/>; ceza yok). Kart hedefi örtmez: yanında yer varsa (yatay ekran) tahtanın yanına, yoksa hedefin karşı yarısına
    /// yerleşir. Adım değişince halka ve metin "çabuk" saydamlık yayıyla, metin ayrıca "yumuşak" yayla biraz aşağıdan gelir. Geri sayım,
    /// nabız, konfeti yoktur. Halkanın yeri her karede hedefin gerçek yerleşiminden okunur.
    /// </summary>
    public sealed class TutorialView
    {
        /// <summary>Halkanın hedefin çevresinde bıraktığı pay (mantıksal px).</summary>
        public const float RingPad = 6f;

        /// <summary>Kart ile tahta (ya da ekran kenarı) arasındaki boşluk, mantıksal px.</summary>
        public const float CardMargin = 16f;

        /// <summary>Kartın yan yerleşimde en çok genişliği (mantıksal px); yanda bundan az yer varsa kart alta/üste gider.</summary>
        public const float SideCardWidth = 340f;

        /// <summary>Yanda en az bu kadar yer varsa kart tahtanın yanına konur.</summary>
        public const float MinSideCardWidth = 260f;

        /// <summary>İpucunda metnin aşağı itilme hızı (yay darbesi; süre değil).</summary>
        public const float HintKick = 200f;

        private readonly PageView page;
        private readonly VisualElement layer;
        private readonly VisualElement ring;
        private readonly VisualElement dock;
        private readonly VisualElement card;
        private readonly Label text;
        private readonly ElementMotion ringMotion;
        private readonly ElementMotion textMotion;
        private readonly Func<TutorialStep, Rect> target;
        private Func<TutorialStep, string> textFor = s => Strings.TutorialSwap;
        private List<TutorialStep> steps = new List<TutorialStep>();
        private int index;
        private bool ringShown = true;

        /// <param name="target">Adımın gösterdiği öğenin dünya (panel) koordinatındaki dikdörtgeni; bilinmiyorsa genişliği 0 olan dikdörtgen.</param>
        /// <param name="board">Tahtanın dünya dikdörtgeni (kart tahtayı örtmesin diye); bilinmiyorsa genişliği 0.</param>
        /// <param name="avoid">Kartın yan yerleşimde örtmemesi gereken alan (yatay ekranda HUD sütunu); yoksa genişliği 0.</param>
        public TutorialView(VisualElement root, MotionSettings settings, InputModality modality, Func<TutorialStep, Rect> target, Func<Rect> board = null,
            Func<Rect> avoid = null)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            this.target = target ?? throw new ArgumentNullException(nameof(target));
            Board = board ?? (() => default(Rect));
            Avoid = avoid ?? (() => default(Rect));
            layer = root.Q<VisualElement>("tutorial");
            ring = root.Q<VisualElement>("tutorial-ring");
            dock = root.Q<VisualElement>("tutorial-dock");
            card = root.Q<VisualElement>("tutorial-card");
            text = root.Q<Label>("tutorial-text");
            VisualElement buttonHost = root.Q<VisualElement>("tutorial-buttons");
            if (layer == null || ring == null || dock == null || card == null || text == null || buttonHost == null)
                throw new InvalidOperationException("Main.uxml'de öğretici öğeleri (tutorial, tutorial-ring, tutorial-dock, tutorial-card, tutorial-text, tutorial-buttons) eksik");

            page = new PageView(layer, null, null, settings, false, true);
            NextButton = new PressButton(settings, modality, Strings.Next, ButtonLook.Primary);
            SkipButton = new PressButton(settings, modality, Strings.Skip, ButtonLook.Plain);
            NextButton.AddToClassList("tutorial__button");
            SkipButton.AddToClassList("tutorial__button");
            buttonHost.Add(NextButton);
            buttonHost.Add(SkipButton);
            page.AddButton(NextButton);
            page.AddButton(SkipButton);
            NextButton.Clicked += Next;
            SkipButton.Clicked += Skip;

            ringMotion = new ElementMotion(ring, settings, 1f, 0.001f);
            ringMotion.Alpha.Role(FeelWords.Fade);
            ringMotion.Place(0f, 0f, 1f, 0f);
            textMotion = new ElementMotion(text, settings, 1f, 0.05f);
            textMotion.Y.Role(FeelWords.Panel);
            textMotion.Alpha.Role(FeelWords.Fade);
        }

        /// <summary>Öğretici bitti: true = "Geç" (ya da Esc) ile, false = son adımdan sonra.</summary>
        public event Action<bool> Finished;

        public bool IsOpen => page.IsOpen;

        public bool IsVisible => page.IsVisible;

        public PressButton NextButton { get; }

        public PressButton SkipButton { get; }

        public string Text => text.text;

        public int Index => index;

        public IReadOnlyList<TutorialStep> Steps => steps;

        public TutorialStep Current => steps.Count == 0 ? TutorialStep.Swap : steps[Math.Min(index, steps.Count - 1)];

        /// <summary>İlk adım: oyuncunun halkalı hamleyi yapması bekleniyor ("İleri" yok, tahta oynanır).</summary>
        public bool AwaitingMove => IsOpen && Current == TutorialStep.Swap;

        /// <summary>Kart ekranda tahtanın yanında mı (yatay ekran).</summary>
        public bool CardBeside { get; private set; }

        /// <summary>Kart üstte mi (dikey yerleşimde hedef alt yarıda).</summary>
        public bool CardOnTop { get; private set; }

        /// <summary>Kartın panel (dünya) koordinatındaki yeri (testler ve yerleşim için).</summary>
        public Rect CardBounds => card.worldBound;

        private Func<Rect> Board { get; }

        private Func<Rect> Avoid { get; }

        /// <param name="texts">Adımın o anki metni (hamleden sonra gerçek sonuçla değişir).</param>
        public void Start(List<TutorialStep> stepList, Func<TutorialStep, string> texts)
        {
            if (stepList == null || stepList.Count == 0) throw new ArgumentException("öğretici adımı yok", nameof(stepList));
            steps = stepList;
            textFor = texts ?? (s => TutorialSteps.Text(s, 0));
            index = 0;
            page.Show();
            ShowStep();
        }

        /// <summary>Sonraki adım ("İleri"). İlk adımda işlemez: o adım ancak oyuncunun hamlesiyle geçer (<see cref="MoveDone"/>).</summary>
        public void Next()
        {
            if (!page.IsOpen || AwaitingMove) return;
            Advance();
        }

        /// <summary>Oyuncu halkalı hamleyi yaptı ve oynatma bitti: ilk adımdan sonrakine geçilir.</summary>
        public void MoveDone()
        {
            if (AwaitingMove) Advance();
        }

        private void Advance()
        {
            index++;
            if (index >= steps.Count)
            {
                index = steps.Count - 1;
                Finish(false);
                return;
            }

            ShowStep();
        }

        public void Skip()
        {
            if (!page.IsOpen) return;
            Finish(true);
        }

        /// <summary>Yanlış hamle denendi: kart kısa, net bir ipucuna döner; metin hafifçe itilip yerine oturur (yay; ceza yok).</summary>
        public void ShowHint()
        {
            if (!AwaitingMove) return;
            text.text = Strings.TutorialSwapHint;
            textMotion.Y.Kick(HintKick);
            ringMotion.Alpha.Go(1f);
        }

        /// <summary>Halka görünür mü (oyuncunun hamlesi oynarken söner, sonraki adımda yeniden gelir).</summary>
        public void ShowRing(bool shown)
        {
            ringShown = shown;
            ringMotion.Alpha.Go(shown ? 1f : 0f);
        }

        /// <summary>Her kare: halkayı hedefin güncel yerine koyar, kartı yerleştirir, yayları ilerletir.</summary>
        public bool Tick(float dt)
        {
            bool moving = page.Tick(dt);
            if (page.IsVisible) Place();
            moving |= ringMotion.Step(dt);
            moving |= textMotion.Step(dt);
            return moving;
        }

        private void ShowStep()
        {
            TutorialStep step = steps[index];
            text.text = textFor(step);
            bool awaiting = step == TutorialStep.Swap;
            NextButton.style.display = awaiting ? DisplayStyle.None : DisplayStyle.Flex;
            NextButton.SetText(index == steps.Count - 1 ? Strings.Begin : Strings.Next);
            ringShown = true;
            ringMotion.Alpha.Snap(0f);
            ringMotion.MarkDirty();
            ringMotion.Alpha.Go(1f);
            textMotion.Place(0f, 8f, 1f, 0f);
            textMotion.Y.Go(0f);
            textMotion.Alpha.Go(1f);
            page.Replay();
            Place();
        }

        private static bool Known(Rect r)
        {
            return r.width > 0f && r.height > 0f && !float.IsNaN(r.x) && !float.IsNaN(r.y);
        }

        private void Place()
        {
            Rect world = target(Current);
            bool known = Known(world);
            Rect local = known ? layer.WorldToLocal(world) : default(Rect);
            known &= !float.IsNaN(local.x) && !float.IsNaN(local.y);
            ring.style.display = known && ringShown ? DisplayStyle.Flex : DisplayStyle.None;
            float width = layer.resolvedStyle.width;
            float height = layer.resolvedStyle.height;
            if (known)
            {
                ring.style.left = local.x - RingPad;
                ring.style.top = local.y - RingPad;
                ring.style.width = local.width + 2f * RingPad;
                ring.style.height = local.height + 2f * RingPad;
            }

            Rect boardWorld = Board();
            Rect boardLocal = Known(boardWorld) ? layer.WorldToLocal(boardWorld) : default(Rect);
            float cardHeight = card.resolvedStyle.height;
            Rect avoidWorld = Avoid();
            Rect avoidLocal = Known(avoidWorld) ? layer.WorldToLocal(avoidWorld) : default(Rect);
            CardPlacement place = PlaceCard(new Vector2(width, height), boardLocal, known ? local : default(Rect), cardHeight, avoidLocal);
            CardBeside = place.Beside;
            CardOnTop = place.OnTop;
            if (place.Beside)
            {
                dock.style.left = place.X;
                dock.style.width = place.Width;
                dock.style.right = StyleKeyword.Auto;
                dock.style.top = place.Y;
                dock.style.bottom = StyleKeyword.Auto;
                dock.style.paddingLeft = 0f;
                dock.style.paddingRight = 0f;
                dock.style.paddingTop = 0f;
                dock.style.paddingBottom = 0f;
                return;
            }

            dock.style.left = 0f;
            dock.style.right = 0f;
            dock.style.width = StyleKeyword.Auto;
            dock.style.paddingLeft = StyleKeyword.Null;
            dock.style.paddingRight = StyleKeyword.Null;
            dock.style.paddingTop = StyleKeyword.Null;
            dock.style.paddingBottom = StyleKeyword.Null;
            dock.style.top = place.OnTop ? new StyleLength(0f) : new StyleLength(StyleKeyword.Auto);
            dock.style.bottom = place.OnTop ? new StyleLength(StyleKeyword.Auto) : new StyleLength(0f);
        }

        /// <summary>Kartın yeri: tahtanın yanında (x, y, genişlik) ya da dikey yerleşimde üstte/altta.</summary>
        public struct CardPlacement
        {
            public bool Beside;
            public bool OnTop;
            public float X;
            public float Y;
            public float Width;
        }

        /// <summary>
        /// Kartın yeri (saf hesap; katman yerel koordinatı). Tahtanın yanında en az <see cref="MinSideCardWidth"/> yer varsa (yatay ekran)
        /// kart o yana, hedefin yüksekliğine (ekran içinde kalarak) konur: tahtayı hiç örtmez. Yoksa dikey yerleşim: hedef alt yarıdaysa kart
        /// üste, değilse alta (hedefi örtmez).
        /// </summary>
        public static CardPlacement PlaceCard(Vector2 layer, Rect board, Rect target, float cardHeight, Rect avoid = default(Rect))
        {
            CardPlacement p = new CardPlacement();
            bool targetKnown = Known(target);
            bool layoutKnown = Known(board) && layer.x > 0f && layer.y > 0f;
            float right = layoutKnown ? layer.x - board.xMax - 2f * CardMargin : 0f;
            float left = layoutKnown ? board.xMin - 2f * CardMargin : 0f;
            float space = Mathf.Max(right, left);
            if (layoutKnown && space >= MinSideCardWidth)
            {
                if (float.IsNaN(cardHeight) || cardHeight < 1f) cardHeight = 180f;
                p.Beside = true;
                p.Width = Mathf.Min(SideCardWidth, space);
                p.X = right >= left ? board.xMax + CardMargin : board.xMin - CardMargin - p.Width;
                float centre = targetKnown ? target.center.y : board.center.y;
                p.Y = Mathf.Clamp(centre - cardHeight * 0.5f, CardMargin, Mathf.Max(CardMargin, layer.y - cardHeight - CardMargin));
                // Yandaki HUD sütununu (logo, çipler) örtmesin: altında yer varsa alta, yoksa üstüne.
                if (Known(avoid) && new Rect(p.X, p.Y, p.Width, cardHeight).Overlaps(avoid))
                {
                    if (avoid.yMax + CardMargin + cardHeight <= layer.y - CardMargin) p.Y = avoid.yMax + CardMargin;
                    else if (avoid.yMin - CardMargin - cardHeight >= CardMargin) p.Y = avoid.yMin - CardMargin - cardHeight;
                }

                return p;
            }

            p.OnTop = targetKnown && layer.y > 0f && target.center.y > layer.y * 0.5f;
            if (!layoutKnown) return p;

            // Dikey ekran: kart tahtanın (şerit ve çerçeve dahil) dışına, sığdığı ve hedefi örtmediği yarıya. Öncelik alt (öğreticide grup
            // üste toplanır, alt boşluk kart içindir).
            if (float.IsNaN(cardHeight) || cardHeight < 1f) cardHeight = 180f;
            bool fitsBelow = layer.y - board.yMax >= cardHeight + CardMargin;
            bool fitsAbove = board.yMin >= cardHeight + CardMargin;
            bool targetBelow = targetKnown && target.yMin >= board.yMax;
            bool targetAbove = targetKnown && target.yMax <= board.yMin;
            if (fitsBelow && !targetBelow) p.OnTop = false;
            else if (fitsAbove && !targetAbove) p.OnTop = true;
            return p;
        }

        private void Finish(bool skipped)
        {
            page.Hide();
            Action<bool> handler = Finished;
            if (handler != null) handler(skipped);
        }
    }
}
