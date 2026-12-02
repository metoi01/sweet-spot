using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.BoardView;
using SweetSpot.View.Springs;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.BoardView
{
    /// <summary>Olay oynatma: görünür tahta, her hamle bittiğinde çekirdek tahtasıyla (ve önizleme şeridiyle) aynı olmalı.</summary>
    public class PlaybackTests
    {
        private const float Dt = 1f / 60f;

        private static GameController New(long seed = 20261129, bool reduced = false)
        {
            GameController c = ViewFixtures.NewController(new GameConfig { Seed = seed });
            c.Settings.ReducedMotion = reduced;
            c.RunUntilIdle(15f);
            return c;
        }

        [Test]
        public void Entrance_PlacesEveryTileOnItsCell_AndShowsThePreviewStrip()
        {
            GameController c = New();
            Assert.That(ViewFixtures.Diff(c), Is.Null);
            for (int r = 0; r < c.Board.Rows; r++)
            {
                for (int col = 0; col < c.Board.Columns; col++)
                {
                    TileView tile = c.Board.TileAt(new GridPos(r, col));
                    Assert.That(tile, Is.Not.Null);
                    Assert.That(tile.Motion.X.Value, Is.EqualTo(col));
                    Assert.That(tile.Motion.Y.Value, Is.EqualTo(r));
                    Assert.That(tile.Motion.Alpha.Value, Is.EqualTo(1f));
                    Assert.That(tile.Motion.Scale.Value, Is.EqualTo(1f));
                }
            }

            Assert.That(c.Board.StripTypes(0).Count, Is.EqualTo(2));
        }

        [Test]
        public void ManyMoves_VisibleBoardAlwaysEqualsTheCoreBoard()
        {
            for (long seed = 1; seed <= 4; seed++)
            {
                GameController c = New(seed);
                for (int m = 0; m < 14 && c.Session.State == SessionState.Playing; m++)
                {
                    SwapMove move = c.Session.GetValidMoves()[0];
                    Assert.That(c.OnSwapRequested(move.A, move.B), Is.True);
                    c.RunUntilIdle(30f);
                    Assert.That(c.IsBusy, Is.False, "seed " + seed + " hamle " + m + ": oynatma bitmedi");
                    Assert.That(ViewFixtures.Diff(c), Is.Null, "seed " + seed + " hamle " + m);
                }
            }
        }

        [Test]
        public void MovesCounter_AndGoalChips_FollowTheSession()
        {
            GameController c = New(3);
            for (int m = 0; m < 6 && c.Session.State == SessionState.Playing; m++)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                c.RunUntilIdle(30f);
                Assert.That(c.Hud.MovesText, Is.EqualTo(c.Session.MovesLeft.ToString()));
                int remaining = 0;
                for (int g = 0; g < c.Hud.GoalCount; g++) remaining += c.Hud.GoalRemaining(g);
                Assert.That(remaining, Is.EqualTo(c.Session.Goals.RemainingUnits), "hedef çipleri toplam kalanla uyuşmalı");
            }
        }

        [Test]
        public void MidFlightTouch_FastForwardsTheRest_KeepingPositionAndVelocity()
        {
            GameController c = New(9);
            SwapMove first = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(first.A, first.B);

            // Takas yayları hareket halindeyken (Swap kapısı 0,9'a varmadan) dur.
            TileView moving = c.Board.TileAt(first.B);
            int guard = 0;
            while (guard++ < 60 && Mathf.Abs(moving.Motion.X.Velocity) + Mathf.Abs(moving.Motion.Y.Velocity) < 1f) c.Tick(Dt);
            c.Tick(Dt);
            Assert.That(c.Sequencer.PendingCount, Is.GreaterThan(0), "test önkoşulu: oynatılmamış vuruşlar var");
            float x = moving.Motion.X.Value;
            float y = moving.Motion.Y.Value;
            float vx = moving.Motion.X.Velocity;
            float vy = moving.Motion.Y.Velocity;
            Assert.That(Mathf.Abs(vx) + Mathf.Abs(vy), Is.GreaterThan(0.5f), "test önkoşulu: taş hareket halinde");

            c.OnTouch();

            Assert.That(c.Sequencer.PendingCount, Is.EqualTo(0), "kalan tahta vuruşları hızlanıp uygulandı");
            Assert.That(c.Settings.SpeedUp, Is.EqualTo(FeelWords.CatchUpFrequencyScale));
            Assert.That(ViewFixtures.Diff(c), Is.Null, "yarıda tutunca mantıksal tahta hemen son hâline gelir");
            Assert.That(moving.Motion.X.Value, Is.EqualTo(x), "konum zıpladı");
            Assert.That(moving.Motion.Y.Value, Is.EqualTo(y), "konum zıpladı");
            Assert.That(moving.Motion.X.Velocity, Is.EqualTo(vx), "hız sıfırlandı");
            Assert.That(moving.Motion.Y.Velocity, Is.EqualTo(vy), "hız sıfırlandı");

            c.RunUntilIdle(30f);
            Assert.That(ViewFixtures.Diff(c), Is.Null);
            Assert.That(c.Settings.SpeedUp, Is.EqualTo(1f), "oynatma bitince hız normale döner");
        }

        [Test]
        public void MidFlightTouch_ThenANewMove_StillEndsOnTheCoreBoard()
        {
            GameController c = New(21);
            for (int m = 0; m < 8 && c.Session.State == SessionState.Playing; m++)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                for (int i = 0; i < 10 + m * 3; i++) c.Tick(Dt);
                // Oynatma bitmeden yeni hamle: dokunuş kalanı hızlandırır, hamle hemen işlenir.
                SwapMove next = c.Session.GetValidMoves()[0];
                if (c.Session.State == SessionState.Playing) c.OnSwapRequested(next.A, next.B);
            }

            c.RunUntilIdle(40f);
            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void CatchUp_SettlesFasterThanNormalPlayback()
        {
            float normal = TimeToSettle(false);
            float caught = TimeToSettle(true);
            Assert.That(caught, Is.LessThan(normal), "yarıda tutma oynatmayı hızlandırmalı");
        }

        [Test]
        public void CatchUp_FrequencyGainItself_MakesTheSpringsFaster()
        {
            // Yalnız çarpanın etkisi: iki koşuda da kapılar aynı anda açılır (CatchUp + FastForward); fark yalnız SpeedUp (k·s², c·s).
            // SpeedUp = 1 ya da Faster() devre dışı bırakılırsa iki süre eşitlenir ve test kırmızı olur.
            float gated = TimeToSettleAfterGatesOpen(false);
            float boosted = TimeToSettleAfterGatesOpen(true);
            Assert.That(boosted, Is.LessThan(gated * 0.75f),
                "frekans kazancı oynatmayı hızlandırmalı: kazançlı " + boosted.ToString("0.000") + " sn, kazançsız " + gated.ToString("0.000") + " sn");

            // Aynı koşuda, dokunuştan hemen sonra hareket eden taşın yayı gerçekten hızlandırılmış fizikle çözülür.
            GameController c = New(9);
            SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
            for (int i = 0; i < 3; i++) c.Tick(Dt);
            c.OnTouch();
            SpringParams basis = FeelWords.Swap;
            SpringParams resolved = c.Settings.Resolve(basis, Channel.Position);
            Assert.That(resolved.Stiffness, Is.EqualTo(basis.Stiffness * FeelWords.CatchUpFrequencyScale * FeelWords.CatchUpFrequencyScale).Within(1e-3f));
            Assert.That(resolved.Damping, Is.EqualTo(basis.Damping * FeelWords.CatchUpFrequencyScale).Within(1e-4f));
        }

        private static float TimeToSettleAfterGatesOpen(bool gain)
        {
            GameController c = New(9);
            SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
            for (int i = 0; i < 3; i++) c.Tick(Dt);
            if (gain)
            {
                c.OnTouch();
            }
            else
            {
                c.Sequencer.CatchUp();
                c.Board.FastForward();
            }

            return c.RunUntilIdle(30f);
        }

        private static float TimeToSettle(bool touch)
        {
            GameController c = New(9);
            SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
            for (int i = 0; i < 3; i++) c.Tick(Dt);
            if (touch) c.OnTouch();
            return 3 * Dt + c.RunUntilIdle(30f);
        }

        [Test]
        public void ReducedMotion_PositionsAreInstant_OnlyOpacityTransitionsRemain()
        {
            GameController c = New(9, reduced: true);
            SwapMove move = c.Session.GetValidMoves()[0];
            TileView a = c.Board.TileAt(move.A);
            TileView b = c.Board.TileAt(move.B);
            c.OnSwapRequested(move.A, move.B);
            c.Tick(Dt);
            // Takas vuruşu başladı: iki taş hemen yeni hücresinde (yay yok, yer değiştirme anlık).
            Assert.That(a.Motion.X.Value, Is.EqualTo(move.B.Column));
            Assert.That(a.Motion.Y.Value, Is.EqualTo(move.B.Row));
            Assert.That(b.Motion.X.Value, Is.EqualTo(move.A.Column));
            Assert.That(b.Motion.Y.Value, Is.EqualTo(move.A.Row));

            // Bütün hamle boyunca hiçbir taşın konumu iki hücre arasında kalmaz; yalnız saydamlık geçişleri sürer.
            int guard = 0;
            while (c.IsBusy && guard++ < 3000)
            {
                c.Tick(Dt);
                for (int r = 0; r < c.Board.Rows; r++)
                {
                    for (int col = 0; col < c.Board.Columns; col++)
                    {
                        TileView t = c.Board.TileAt(new GridPos(r, col));
                        if (t == null) continue;
                        Assert.That(t.Motion.X.AtRest && t.Motion.Y.AtRest, Is.True, "reduced-motion: konum yayı hareket etmemeli");
                        Assert.That(t.Motion.Squash.Value, Is.EqualTo(0f), "ezilme yok");
                    }
                }
            }

            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void NormalMotion_TilesTravelBetweenCells_AndLandWithASquash()
        {
            GameController c = New(9);
            SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
            bool sawBetween = false;
            float maxSquash = 0f;
            int guard = 0;
            while (c.IsBusy && guard++ < 3000)
            {
                c.Tick(Dt);
                for (int r = 0; r < c.Board.Rows; r++)
                {
                    for (int col = 0; col < c.Board.Columns; col++)
                    {
                        TileView t = c.Board.TileAt(new GridPos(r, col));
                        if (t == null) continue;
                        if (Mathf.Abs(t.Motion.Y.Value - r) > 0.2f) sawBetween = true;
                        maxSquash = Mathf.Max(maxSquash, Mathf.Abs(t.Motion.Squash.Value));
                    }
                }
            }

            Assert.That(sawBetween, Is.True, "taşlar hücreler arasında yayla hareket etmeli");
            Assert.That(maxSquash, Is.GreaterThan(0.01f), "inişte darbe ezilmeye çevrilmeli");
            Assert.That(maxSquash, Is.LessThan(0.25f));
        }

        [Test]
        public void RejectedSwap_WobblesAndReturns_WithoutSpendingAMove()
        {
            GameController c = New(5);
            GridPos a = new GridPos(0, 0);
            GridPos b = new GridPos(0, 1);
            HashSet<string> valid = new HashSet<string>();
            foreach (SwapMove m in c.Session.GetValidMoves()) valid.Add(m.A + ">" + m.B);
            if (valid.Contains(a + ">" + b) || valid.Contains(b + ">" + a)) b = new GridPos(1, 0);
            Assume.That(c.Session.IsValidMove(a, b), Is.False);
            int moves = c.Session.MovesLeft;

            bool accepted = c.OnSwapRequested(a, b);
            Assert.That(accepted, Is.False);
            float peak = 0f;
            int guard = 0;
            TileView ta = c.Board.TileAt(a);
            while (c.IsBusy && guard++ < 600)
            {
                c.Tick(Dt);
                peak = Mathf.Max(peak, Mathf.Abs(ta.Motion.X.Value - a.Column) + Mathf.Abs(ta.Motion.Y.Value - a.Row));
            }

            Assert.That(peak, Is.GreaterThan(0.05f), "taş itilmeli");
            Assert.That(ta.Motion.X.Value, Is.EqualTo(a.Column));
            Assert.That(ta.Motion.Y.Value, Is.EqualTo(a.Row));
            Assert.That(c.Session.MovesLeft, Is.EqualTo(moves));
            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void NoStrayTilesAreLeftBehind_AfterManyMoves()
        {
            GameController c = New(33);
            for (int m = 0; m < 10 && c.Session.State == SessionState.Playing; m++)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                c.RunUntilIdle(30f);
            }

            int tileElements = 0;
            foreach (VisualElement layer in c.Board.Children())
            {
                if (!layer.ClassListContains("board__tiles")) continue;
                tileElements = layer.childCount;
            }

            int expected = c.Board.Rows * c.Board.Columns + c.Board.Columns * c.Board.PreviewDepth;
            Assert.That(tileElements, Is.EqualTo(expected), "ölü taşlar kaldırılmalı, şerit tam dolu olmalı");
        }
    }
}
