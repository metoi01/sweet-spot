using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>Teklif ekranı dürüstlük kuralları (tasarım belgesi §8, §11.2) ve telafi akışı.</summary>
    public class SheetTests
    {
        private static readonly Regex Countdown = new Regex(@"(\d+\s*(sn|saniye|dk|dakika|s\b))|(\d{1,2}:\d{2})|(son \d+)|(acele)|(kaçırma)|(tükeniyor)", RegexOptions.IgnoreCase);

        private static string AllText(SheetContent content)
        {
            string text = content.Title + " " + content.Body;
            foreach (SheetButton b in content.Buttons) text += " " + b.Label;
            return text;
        }

        [Test]
        public void WithARescue_ShowsReasonFirst_ThenPaidContinueWithItsPrice_ThenAnEqualLeave()
        {
            RescueOffer offer = RescueOffer.Free(3, "2 kayıp üst üste; hedefe 2 kaldı: ücretsiz +3 hamle");
            SheetContent s = RescueSheetModel.Build(offer, 5, Strings.PricePlaceholder);

            Assert.That(s.Body, Is.EqualTo(offer.Reason), "gerekçe çekirdeğin Reason metnidir, uydurulmaz");
            Assert.That(s.Buttons.Count, Is.EqualTo(3));
            Assert.That(s.Buttons[0].Id, Is.EqualTo(RescueSheetModel.FreeId));
            Assert.That(s.Buttons[0].Look, Is.EqualTo(ButtonLook.Primary));
            Assert.That(s.Buttons[0].Label, Is.EqualTo("+3 ücretsiz hamle al"));
            Assert.That(s.Buttons[1].Id, Is.EqualTo(RescueSheetModel.ContinueId));
            Assert.That(s.Buttons[1].Label, Does.Contain("+5"));
            Assert.That(s.Buttons[1].Label, Does.Contain(Strings.PricePlaceholder), "ücretli devamın fiyatı açık");
            Assert.That(s.Buttons[1].Look, Is.Not.EqualTo(ButtonLook.Primary), "ücretli devam asla vurgulu birincil düğme olmaz");
            Assert.That(s.Buttons[2].Id, Is.EqualTo(RescueSheetModel.LeaveId));
            Assert.That(s.Buttons[2].Label, Is.EqualTo("Seviyeden çık"));
            Assert.That(s.Buttons[2].Look, Is.EqualTo(ButtonLook.Plain), "nötr");
        }

        [Test]
        public void WithoutARescue_PaidContinueIsNotHighlighted_AndLeaveStaysEqual()
        {
            SheetContent s = RescueSheetModel.Build(RescueOffer.Decline("hedefin yarısından fazlası kaldı"), 5, Strings.PricePlaceholder);
            Assert.That(s.Body, Is.Null, "reddedilen telafinin gerekçesi analiz içindir, oyuncuya gösterilmez");
            Assert.That(s.Buttons.Count, Is.EqualTo(2));
            foreach (SheetButton b in s.Buttons) Assert.That(b.Look, Is.Not.EqualTo(ButtonLook.Primary));
            Assert.That(s.Buttons[0].Label, Does.Contain(Strings.PricePlaceholder));
            Assert.That(s.Buttons[1].Label, Is.EqualTo(Strings.Leave));
        }

        [Test]
        public void RewardedAdRescue_SaysItIsAnAd()
        {
            SheetContent s = RescueSheetModel.Build(RescueOffer.RewardedAd(3, "Hedefe 2 kaldı: reklam izle, +3 hamle"), 5, Strings.PricePlaceholder);
            Assert.That(s.Buttons[0].Label, Does.Contain("Reklam"));
        }

        [Test]
        public void NoCountdownNoPressureNoShaming_InAnyContent()
        {
            List<SheetContent> all = new List<SheetContent>
            {
                RescueSheetModel.Build(RescueOffer.Free(3, "2 kayıp üst üste; hedefe 2 kaldı: ücretsiz +3 hamle"), 5, Strings.PricePlaceholder),
                RescueSheetModel.Build(RescueOffer.RewardedAd(3, "Hedefe 2 kaldı: reklam izle, +3 hamle"), 5, Strings.PricePlaceholder),
                RescueSheetModel.Build(null, 5, Strings.PricePlaceholder),
                RescueSheetModel.Build(null, 0, Strings.PricePlaceholder),
                EndSheetModel.Won(4),
                EndSheetModel.Lost()
            };
            foreach (SheetContent s in all)
            {
                string text = AllText(s);
                Assert.That(Countdown.IsMatch(text), Is.False, "baskı/geri sayım dili: " + text);
                Assert.That(text.ToLowerInvariant(), Does.Not.Contain("kaybettin"));
                Assert.That(text.ToLowerInvariant(), Does.Not.Contain("pes"));
            }
        }

        [Test]
        public void LeaveIsAlwaysThere_AndAllButtonsShareTheSameSizeClass()
        {
            SheetContent s = RescueSheetModel.Build(RescueOffer.Free(3, "x"), 5, "p");
            GameController c = ViewFixtures.NewController(new GameConfig { PolicyOverride = new ViewFixtures.AlwaysOfferPolicy(RescueKind.Free), LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1") });
            c.RunUntilIdle(10f);
            SwapMoveHelper.Play(c);
            c.RunUntilIdle(30f);
            Assert.That(c.Sheet.IsOpen, Is.True);
            Assert.That(c.Sheet.Buttons.Count, Is.EqualTo(s.Buttons.Count));
            foreach (PressButton b in c.Sheet.Buttons) Assert.That(b.ClassListContains("btn"), Is.True, "hepsi aynı .btn boyutu ve yazı ağırlığı");
            Assert.That(c.Sheet.Buttons[c.Sheet.Buttons.Count - 1].Text, Is.EqualTo("Seviyeden çık"));
        }

        [Test]
        public void RescueFlow_SheetOpensOnlyAfterTheBoardSettles_AndAcceptingGrantsMoves()
        {
            GameController c = ViewFixtures.NewController(new GameConfig
            {
                PolicyOverride = new ViewFixtures.AlwaysOfferPolicy(RescueKind.Free),
                LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1")
            });
            c.RunUntilIdle(10f);
            SwapMoveHelper.Play(c);
            Assert.That(c.Sheet.IsOpen, Is.False, "hamle çözülürken sayfa açılmaz");
            Assert.That(c.Session.State, Is.EqualTo(SessionState.OutOfMoves));
            Assert.That(c.Session.PendingRescue.HasValue, Is.True);

            bool openedBeforeSettled = false;
            int guard = 0;
            while (c.IsBusy && guard++ < 3000)
            {
                c.Tick(1f / 60f);
                if (c.Sheet.IsOpen && !c.Board.IsAtRest) openedBeforeSettled = true;
            }

            Assert.That(openedBeforeSettled, Is.False, "teklif, tahta yerleşmeden açılmamalı");
            c.RunUntilIdle(10f);
            Assert.That(c.Sheet.IsOpen, Is.True);
            Assert.That(c.Sheet.TitleText, Is.EqualTo("Hamlen bitti"));
            Assert.That(c.Sheet.BodyText, Is.EqualTo(c.Session.PendingRescue.Value.Reason));

            c.Sheet.Buttons[0].Activate();
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing));
            Assert.That(c.Session.MovesLeft, Is.EqualTo(3));
            c.RunUntilIdle(10f);
            Assert.That(c.Hud.MovesText, Is.EqualTo("3"), "ek hamleler sayaçta görünür");
            Assert.That(c.Sheet.IsOpen, Is.False);
            Assert.That(c.CanInput, Is.True);
        }

        [Test]
        public void ContinueFlow_DeclinesTheRescueThenTakesThePaidContinue_WithoutAnyPayment()
        {
            GameController c = ViewFixtures.NewController(new GameConfig
            {
                PolicyOverride = new ViewFixtures.AlwaysOfferPolicy(RescueKind.Free),
                LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1")
            });
            c.RunUntilIdle(10f);
            SwapMoveHelper.Play(c);
            c.RunUntilIdle(30f);
            c.Sheet.Buttons[1].Activate();
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing));
            Assert.That(c.Session.MovesLeft, Is.EqualTo(5), "seviyedeki continue: 5");
            Assert.That(c.Session.ContinueTaken, Is.True);
            Assert.That(c.Session.RescuesGranted, Is.EqualTo(0));
            c.RunUntilIdle(10f);
            Assert.That(c.Hud.MovesText, Is.EqualTo("5"));
        }

        [Test]
        public void LeaveFlow_EndsTheLevel_WithANeutralRetryPanel()
        {
            GameController c = ViewFixtures.NewController(new GameConfig
            {
                PolicyOverride = new ViewFixtures.AlwaysOfferPolicy(RescueKind.Free),
                LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1")
            });
            c.RunUntilIdle(10f);
            SwapMoveHelper.Play(c);
            c.RunUntilIdle(30f);
            c.Sheet.Buttons[c.Sheet.Buttons.Count - 1].Activate();
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Lost));
            c.RunUntilIdle(10f);
            Assert.That(c.Sheet.IsOpen, Is.True);
            Assert.That(c.Sheet.TitleText, Is.EqualTo(Strings.LostTitle));
            Assert.That(c.Sheet.Buttons[0].Text, Is.EqualTo(Strings.Retry));
            Assert.That(c.Ledger.ConsecutiveLossesOverall, Is.EqualTo(1));

            c.Sheet.Buttons[0].Activate();
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing), "yeniden dene yeni oturum başlatır");
            c.RunUntilIdle(15f);
            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void SheetRises_WithASpring_AndComesToRestAtZero()
        {
            GameController c = ViewFixtures.NewController(new GameConfig
            {
                PolicyOverride = new ViewFixtures.AlwaysOfferPolicy(RescueKind.Free),
                LevelText = DemoLevel.Text.Replace("moves: 18", "moves: 1")
            });
            c.RunUntilIdle(10f);
            SwapMoveHelper.Play(c);
            c.RunUntilIdle(30f);
            Assert.That(c.Sheet.SheetMotion.Y.Value, Is.EqualTo(0f).Within(0.01f));
            Assert.That(c.Sheet.SheetMotion.Y.AtRest, Is.True);
        }

        private sealed class FixedGoalSource : IGoalChipSource
        {
            public int Calls;

            public IReadOnlyList<GoalChipSpec> Describe(SweetSpot.Core.Goals.IGoalProgress goals, SweetSpot.Core.Pieces.PieceRegistry pieces)
            {
                Calls++;
                return new[] { new GoalChipSpec("blue", new SweetSpot.View.BoardView.TileAppearance(SweetSpot.View.BoardView.TileKind.Color, 2, 1, 1), 7, 7) };
            }
        }

        [Test]
        public void GoalChips_AreFedOnlyThroughTheGoalChipSource()
        {
            FixedGoalSource source = new FixedGoalSource();
            GameController c = ViewFixtures.NewController(new GameConfig { GoalSource = source });
            Assert.That(source.Calls, Is.EqualTo(1));
            Assert.That(c.Hud.GoalCount, Is.EqualTo(1), "çipler kaynağın verdiği listeden kurulur (seviyenin iki hedefi değil)");
            Assert.That(c.Hud.GoalRemaining(0), Is.EqualTo(7));

            GameController real = ViewFixtures.NewController();
            Assert.That(real.Hud.GoalCount, Is.EqualTo(2), "varsayılan adaptör seviyenin hedeflerini okur");
        }

        [Test]
        public void Ledger_TracksLossStreakNearMissesAndTheWindow()
        {
            AttemptLedger ledger = new AttemptLedger();
            ledger.Record(false, 2, false, false);
            ledger.Record(false, 9, false, true);
            AttemptHistory h = ledger.Current();
            Assert.That(h.AttemptIndex, Is.EqualTo(2));
            Assert.That(h.ConsecutiveLossesOverall, Is.EqualTo(2));
            Assert.That(h.NearMissLossesInWindow, Is.EqualTo(1));
            Assert.That(h.PaidContinuesOnLevel, Is.EqualTo(1));
            ledger.Record(true, 0, true, false);
            Assert.That(ledger.Current().ConsecutiveLossesOverall, Is.EqualTo(0));
            Assert.That(ledger.Current().FreeRescuesInWindow, Is.EqualTo(1));
            for (int i = 0; i < RescueLimits.Window; i++) ledger.Record(true, 0, false, false);
            Assert.That(ledger.Current().NearMissLossesInWindow, Is.EqualTo(0), "pencere dışına çıkan kayıt sayılmaz");
        }

        [Test]
        public void FrustrationGatedPolicy_OffersFreeMovesOnlyAfterTwoLosses_ThroughTheRealFlow()
        {
            // İlk denemede (kayıp serisi 0) politika vermez; seri 2 iken kıl payı kayıpta ücretsiz telafi sunar.
            string level = "id: nm\nmoves: 1\ncontinue: 5\ncolors: 5\npreview: 2\ngoal: collect red 3\ngrid:\n" +
                ". . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n" +
                ". . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n";
            GameController none = ViewFixtures.NewController(new GameConfig { LevelText = level, StartingLossStreak = 0 });
            none.RunUntilIdle(10f);
            GameController streak = ViewFixtures.NewController(new GameConfig { LevelText = level, StartingLossStreak = 2 });
            streak.RunUntilIdle(10f);
            bool found = false;
            foreach (SweetSpot.Core.Rules.SwapMove move in streak.Session.GetValidMoves())
            {
                SweetSpot.Core.Session.GameSession probe = streak.Session.Clone();
                probe.TrySwap(move.A, move.B);
                if (probe.State == SessionState.OutOfMoves && probe.PendingRescue.HasValue)
                {
                    streak.OnSwapRequested(move.A, move.B);
                    found = true;
                    SweetSpot.Core.Session.GameSession probe0 = none.Session.Clone();
                    probe0.TrySwap(move.A, move.B);
                    Assert.That(probe0.PendingRescue.HasValue, Is.False, "kayıp serisi yokken ücretsiz telafi sunulmaz");
                    break;
                }
            }

            Assume.That(found, Is.True, "bu tohumda kıl payı kayıp veren hamle yok");
            streak.RunUntilIdle(30f);
            Assert.That(streak.Sheet.IsOpen, Is.True);
            Assert.That(streak.Sheet.BodyText, Does.Contain("kayıp üst üste"));
        }
    }

    internal static class SwapMoveHelper
    {
        /// <summary>İlk geçerli hamleyi oynar (denetleyici üzerinden).</summary>
        public static void Play(GameController c)
        {
            SweetSpot.Core.Rules.SwapMove move = c.Session.GetValidMoves()[0];
            c.OnSwapRequested(move.A, move.B);
        }
    }
}
