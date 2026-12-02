using System;
using System.Collections.Generic;

namespace SweetSpot.View.BoardView
{
    /// <summary>Başlamış bir vuruşun hareket durumu (yayların durumu). Sayaç ya da süre değil, durum sorgulanır.</summary>
    public interface IBeatRun
    {
        /// <summary>Her karede, yaylar adımlandıktan sonra çağrılır (aşamalı başlayan hareketler için).</summary>
        void Advance();

        /// <summary>Hareket yolun en az <paramref name="fraction"/> kadarını gelmişse (ya da hiç hareket yoksa) true.</summary>
        bool Released(float fraction);

        /// <summary>Bütün yaylar hedeflerinde durmuşsa true.</summary>
        bool Settled { get; }
    }

    /// <summary>Vuruşu başlatan (tahtaya ve arayüze uygulayan) taraf.</summary>
    public interface IBeatHandler
    {
        /// <summary>
        /// Vuruşu uygular ve hareketini başlatır. <paramref name="catchUp"/> true ise (yarıda tutma) vuruş kapısız ve hızlı oynatılıyordur:
        /// mantıksal durum hemen son hâline gelir, yaylar hızlarını koruyarak son konumlarına yönelir.
        /// </summary>
        IBeatRun Begin(Beat beat, bool catchUp);
    }

    /// <summary>
    /// Olay oynatıcının zamanlama modeli (saf C#, Unity'siz test edilir). Vuruşlar sırayla başlar; bir sonraki vuruş,
    /// öncekinin yayları yolun <see cref="Beat.ReleaseFraction"/> kadarını gelince başlar. Sonuç vuruşları (teklif, bitiş)
    /// bütün hareket durunca başlar. Zamanlayıcı yoktur: ilerleyen tek şey yaylardır.
    /// <see cref="CatchUp"/> kalan tahta vuruşlarını kapısız başlatır (yarıda tutma).
    /// </summary>
    public sealed class BeatSequencer
    {
        private readonly IBeatHandler handler;
        private readonly List<Beat> pending = new List<Beat>();
        private readonly List<IBeatRun> active = new List<IBeatRun>();
        private IBeatRun lastRun;
        private Beat lastBeat;
        private bool wasBusy;

        public BeatSequencer(IBeatHandler handler)
        {
            this.handler = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        /// <summary>Bütün vuruşlar bitip hareket durunca bir kez tetiklenir.</summary>
        public event Action Idle;

        public int PendingCount => pending.Count;

        public int ActiveCount => active.Count;

        public bool IsBusy => pending.Count > 0 || active.Count > 0;

        /// <summary>Yarıda tutma etkin mi (Idle'a kadar).</summary>
        public bool CatchingUp { get; private set; }

        public void Enqueue(IEnumerable<Beat> beats)
        {
            if (beats == null) throw new ArgumentNullException(nameof(beats));
            foreach (Beat b in beats) pending.Add(b);
            if (pending.Count > 0) wasBusy = true;
        }

        /// <summary>Her şeyi bırakır (seviye yeniden başlarken).</summary>
        public void Clear()
        {
            pending.Clear();
            active.Clear();
            lastRun = null;
            lastBeat = null;
            wasBusy = false;
            CatchingUp = false;
        }

        /// <summary>Her karede, yaylar adımlandıktan sonra çağrılır.</summary>
        public void Tick()
        {
            for (int i = 0; i < active.Count; i++) active[i].Advance();
            Prune();

            while (pending.Count > 0)
            {
                Beat next = pending[0];
                if (!CanStart(next)) break;
                pending.RemoveAt(0);
                Start(next, false);
                Prune();
            }

            if (wasBusy && !IsBusy)
            {
                wasBusy = false;
                CatchingUp = false;
                Action handlerIdle = Idle;
                if (handlerIdle != null) handlerIdle();
            }
        }

        /// <summary>
        /// Yarıda tutma: sıradaki tahta vuruşlarının hepsi kapısız, sırayla hemen başlar. Sonuç vuruşları (teklif, bitiş) sırada kalır;
        /// tahta yerleşince başlarlar.
        /// </summary>
        public void CatchUp()
        {
            if (pending.Count == 0) return;
            CatchingUp = true;
            while (pending.Count > 0 && pending[0].IsBoardBeat)
            {
                Beat next = pending[0];
                pending.RemoveAt(0);
                Start(next, true);
            }
        }

        private bool CanStart(Beat next)
        {
            if (next.WaitsForSettle) return active.Count == 0;
            if (lastRun == null || lastBeat == null) return true;
            return lastRun.Released(lastBeat.ReleaseFraction);
        }

        private void Start(Beat beat, bool catchUp)
        {
            IBeatRun run = handler.Begin(beat, catchUp);
            if (run == null) run = EmptyRun.Instance;
            active.Add(run);
            lastRun = run;
            lastBeat = beat;
        }

        private void Prune()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i].Settled) active.RemoveAt(i);
            }
        }

        private sealed class EmptyRun : IBeatRun
        {
            public static readonly EmptyRun Instance = new EmptyRun();

            public void Advance()
            {
            }

            public bool Released(float fraction)
            {
                return true;
            }

            public bool Settled => true;
        }
    }
}
