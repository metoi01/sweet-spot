using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Events;
using SweetSpot.View.BoardView;

namespace SweetSpot.View.Tests.BoardView
{
    /// <summary>Olay oynatıcının zamanlama modeli: zamanlayıcı yok, yalnız yay durumu kapıları.</summary>
    public class BeatSequencerTests
    {
        private sealed class FakeRun : IBeatRun
        {
            public float Progress;
            public bool IsSettled;
            public int Advances;
            public float LastAskedFraction = -1f;

            public void Advance()
            {
                Advances++;
            }

            public bool Released(float fraction)
            {
                LastAskedFraction = fraction;
                return IsSettled || Progress >= fraction;
            }

            public bool Settled => IsSettled;
        }

        private sealed class FakeHandler : IBeatHandler
        {
            public readonly List<Beat> Started = new List<Beat>();
            public readonly List<bool> CatchUpFlags = new List<bool>();
            public readonly List<FakeRun> Runs = new List<FakeRun>();

            public IBeatRun Begin(Beat beat, bool catchUp)
            {
                Started.Add(beat);
                CatchUpFlags.Add(catchUp);
                FakeRun run = new FakeRun();
                Runs.Add(run);
                return run;
            }
        }

        private static Beat B(BeatKind kind)
        {
            return new Beat(kind, 0, new BoardEvent[0]);
        }

        [Test]
        public void NextBeatWaitsForTheGate_NotForATimer()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            seq.Enqueue(new[] { B(BeatKind.Swap), B(BeatKind.Clear), B(BeatKind.Drop) });

            for (int i = 0; i < 1000; i++) seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(1), "kapı açılmadan yeni vuruş başlamamalı (ne kadar beklenirse beklensin)");

            handler.Runs[0].Progress = 0.5f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(1), "Swap kapısı 0,9");
            handler.Runs[0].Progress = 0.91f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(2));
            Assert.That(handler.Started[1].Kind, Is.EqualTo(BeatKind.Clear));
        }

        [Test]
        public void EachBeat_IsReleasedAtItsOwnFraction()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            seq.Enqueue(new[] { B(BeatKind.Clear), B(BeatKind.Drop), B(BeatKind.Clear) });
            seq.Tick();
            handler.Runs[0].Progress = 0.61f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(2), "Clear %60'ta bırakır");
            handler.Runs[1].Progress = 0.9f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(2), "Drop %95'e kadar tutar");
            handler.Runs[1].Progress = 0.96f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(3));
        }

        [Test]
        public void OutcomeBeats_WaitUntilEverythingIsSettled()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            seq.Enqueue(new[] { B(BeatKind.Drop), B(BeatKind.Offer) });
            seq.Tick();
            handler.Runs[0].Progress = 1f;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(1), "Progress 1 ama hâlâ hareket ediyor: teklif açılmamalı");
            handler.Runs[0].IsSettled = true;
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(2));
            Assert.That(handler.Started[1].Kind, Is.EqualTo(BeatKind.Offer));
        }

        [Test]
        public void CatchUp_StartsAllBoardBeatsAtOnce_ButNotOutcomeBeats()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            seq.Enqueue(new[] { B(BeatKind.Swap), B(BeatKind.Clear), B(BeatKind.Drop), B(BeatKind.Clear), B(BeatKind.Drop), B(BeatKind.Ended) });
            seq.Tick();
            Assert.That(handler.Started.Count, Is.EqualTo(1));

            seq.CatchUp();

            Assert.That(handler.Started.Count, Is.EqualTo(5), "kalan tahta vuruşlarının hepsi kapısız başlar");
            Assert.That(seq.PendingCount, Is.EqualTo(1), "sonuç vuruşu sırada kalır");
            Assert.That(handler.CatchUpFlags[0], Is.False);
            for (int i = 1; i < 5; i++) Assert.That(handler.CatchUpFlags[i], Is.True);
            Assert.That(seq.CatchingUp, Is.True);
        }

        [Test]
        public void Idle_FiresOnceWhenEverythingFinished_AndResetsCatchUp()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            int idle = 0;
            seq.Idle += () => idle++;
            seq.Enqueue(new[] { B(BeatKind.Swap), B(BeatKind.Clear) });
            seq.Tick();
            seq.CatchUp();
            foreach (FakeRun r in handler.Runs) r.IsSettled = true;
            seq.Tick();
            seq.Tick();
            Assert.That(idle, Is.EqualTo(1));
            Assert.That(seq.IsBusy, Is.False);
            Assert.That(seq.CatchingUp, Is.False);
        }

        [Test]
        public void ActiveRuns_AreAdvancedEveryTick()
        {
            FakeHandler handler = new FakeHandler();
            BeatSequencer seq = new BeatSequencer(handler);
            seq.Enqueue(new[] { B(BeatKind.Swap) });
            seq.Tick();
            seq.Tick();
            seq.Tick();
            Assert.That(handler.Runs[0].Advances, Is.GreaterThanOrEqualTo(2));
        }
    }
}
