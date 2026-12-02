using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.BoardView;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;

namespace SweetSpot.View.Tests.Hud
{
    /// <summary>
    /// Hedef çipleri yalnız çekirdeğin salt okunur API'sinden (GameSession.Goals → GoalInfo) kurulur: taş adı (PieceId) kayıttan
    /// doğru taşa eşlenir, hedef ve kalan sayı doğrudur, oyun ilerledikçe çip ile çekirdek aynı kalır. 10 seviyenin hepsi denenir.
    /// </summary>
    public class GoalChipSourceTests
    {
        private const float Dt = 1f / 60f;

        private const string RedAndBoxLevel = "id: chips\nmoves: 20\ncontinue: 5\ncolors: 5\npreview: 2\n" +
            "goal: collect red 12\ngoal: clear box 6\ngrid:\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n. . . . . . . . .\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. B . . B . . B .\nB . . B . . . B .\n";

        private static readonly Regex GoalLine = new Regex(@"^goal:\s*(collect|clear)\s+(\S+)\s+(\d+)", RegexOptions.Multiline);

        [Test]
        public void CollectRed12_AndClearBox6_GiveTwoChips_WithTheRightPieceIconAndCount()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { LevelText = RedAndBoxLevel, Seed = 5 });
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            int red;
            int box;
            Assert.That(pieces.TryGetById(DefaultPieces.RedId, out red), Is.True);
            Assert.That(pieces.TryGetById(DefaultPieces.BoxId, out box), Is.True);

            Assert.That(c.Hud.GoalCount, Is.EqualTo(2));
            GoalChipSpec first = c.Hud.GoalSpec(0);
            GoalChipSpec second = c.Hud.GoalSpec(1);
            Assert.That(first.PieceId, Is.EqualTo("red"));
            Assert.That(first.Target, Is.EqualTo(12));
            Assert.That(first.Icon.Kind, Is.EqualTo(TileKind.Color));
            Assert.That(first.Icon.ColorId, Is.EqualTo(pieces.Get(red).ColorId), "kırmızı çipin simgesi kırmızı taş olmalı");
            Assert.That(c.Hud.GoalRemaining(0), Is.EqualTo(12));

            Assert.That(second.PieceId, Is.EqualTo("box"));
            Assert.That(second.Target, Is.EqualTo(6));
            Assert.That(second.Icon.Kind, Is.EqualTo(TileKind.Blocker), "kutu çipinin simgesi engel olmalı");
            Assert.That(second.Icon.MaxHp, Is.EqualTo(pieces.Get(box).MaxHp));
            Assert.That(c.Hud.GoalRemaining(1), Is.EqualTo(6));
        }

        [Test]
        public void ChipsFollowTheCoreGoals_AsTheLevelProgresses()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { LevelText = RedAndBoxLevel, Seed = 11 });
            c.RunUntilIdle(15f);
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            SessionGoalChipSource source = new SessionGoalChipSource();
            bool changed = false;
            for (int m = 0; m < 12 && c.Session.State == SessionState.Playing; m++)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                c.RunUntilIdle(30f);
                IReadOnlyList<GoalChipSpec> fresh = source.Describe(c.Session.Goals, pieces);
                for (int i = 0; i < c.Session.Goals.GoalCount; i++)
                {
                    int remaining = c.Session.Goals.GetGoal(i).Remaining;
                    Assert.That(c.Hud.GoalRemaining(i), Is.EqualTo(remaining), "hamle " + m + " hedef " + i + ": çip çekirdekten farklı");
                    Assert.That(fresh[i].Remaining, Is.EqualTo(remaining), "kaynak güncel kalan sayıyı vermeli");
                    if (remaining != c.Session.Goals.GetGoal(i).Target) changed = true;
                }
            }

            Assert.That(changed, Is.True, "test önkoşulu: en az bir hedef ilerlemeli (yoksa test bir şey ölçmüyor)");
        }

        [Test]
        public void EveryShippedLevel_GetsChipsMatchingItsGoalLines()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "SweetSpot", "Levels"));
            string[] files = Directory.GetFiles(dir, "*.level.txt");
            Assert.That(files.Length, Is.EqualTo(10), "10 seviye bekleniyor");
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                MatchCollection lines = GoalLine.Matches(text);
                GameController c = ViewFixtures.NewController(new GameConfig { LevelText = text });
                Assert.That(c.Hud.GoalCount, Is.EqualTo(lines.Count), file);
                for (int i = 0; i < lines.Count; i++)
                {
                    string verb = lines[i].Groups[1].Value;
                    string id = lines[i].Groups[2].Value;
                    int target = int.Parse(lines[i].Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                    GoalChipSpec spec = c.Hud.GoalSpec(i);
                    string where = Path.GetFileName(file) + " hedef " + i;
                    Assert.That(spec.PieceId, Is.EqualTo(id), where);
                    Assert.That(spec.Target, Is.EqualTo(target), where);
                    Assert.That(c.Hud.GoalRemaining(i), Is.EqualTo(target), where + ": seviye başında kalan = hedef");
                    int type;
                    Assert.That(pieces.TryGetById(id, out type), Is.True, where);
                    if (verb == "collect")
                    {
                        Assert.That(spec.Icon.Kind, Is.EqualTo(TileKind.Color), where);
                        Assert.That(spec.Icon.ColorId, Is.EqualTo(pieces.Get(type).ColorId), where + ": simge yanlış renk");
                    }
                    else
                    {
                        Assert.That(spec.Icon.Kind, Is.EqualTo(TileKind.Blocker), where);
                    }
                }
            }
        }

        [Test]
        public void UnknownPieceId_DrawsTheOtherIcon_InsteadOfThrowing()
        {
            PieceRegistry pieces = DefaultPieces.CreateRegistry();
            IReadOnlyList<GoalChipSpec> specs = new SessionGoalChipSource().Describe(new OneGoal("ghost", 4, 1), pieces);
            Assert.That(specs.Count, Is.EqualTo(1));
            Assert.That(specs[0].PieceId, Is.EqualTo("ghost"));
            Assert.That(specs[0].Icon.Kind, Is.EqualTo(TileKind.Other));
            Assert.That(specs[0].Target, Is.EqualTo(4));
            Assert.That(specs[0].Remaining, Is.EqualTo(3));
            Assert.Throws<System.ArgumentNullException>(() => new SessionGoalChipSource().Describe(null, pieces));
        }

        /// <summary>Tek hedefli sahte salt okunur görünüm (yalnız public IGoalProgress sözleşmesi).</summary>
        private sealed class OneGoal : SweetSpot.Core.Goals.IGoalProgress
        {
            private readonly SweetSpot.Core.Goals.GoalInfo info;

            public OneGoal(string id, int target, int progress)
            {
                info = new SweetSpot.Core.Goals.GoalInfo(SweetSpot.Core.Goals.GoalKind.CollectColor, id, target, progress, System.Math.Max(0, target - progress));
            }

            public int TotalUnits => info.Target;

            public int RemainingUnits => info.Remaining;

            public bool IsComplete => info.Remaining == 0;

            public int GoalCount => 1;

            public int[] ProgressSnapshot()
            {
                return new[] { info.Progress };
            }

            public SweetSpot.Core.Goals.GoalInfo GetGoal(int index)
            {
                if (index != 0) throw new System.ArgumentOutOfRangeException(nameof(index));
                return info;
            }
        }
    }
}
