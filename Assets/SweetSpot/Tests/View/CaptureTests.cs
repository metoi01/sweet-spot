using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.View.Hud;
using SweetSpot.ViewEditor;
using SessionState = SweetSpot.Core.Session.SessionState;

namespace SweetSpot.View.Tests
{
    /// <summary>
    /// Oynanış klibi karesi alıcı (README videoları): gerçek oyun mantığı ve gerçek görünümle, sabit zaman adımıyla kare kare PNG yazar.
    /// ScreenshotTests ile aynı yöntemi kullanır (panel RenderTexture'a çizilir, GameController.Tick sabit dt ile sürülür); fark, tek bir kare
    /// yerine her karenin yazılmasıdır. Hareketin hiçbir parçası gerçek zamana bağlı değildir (yaylar yalnız Tick(dt) ile ilerler), bu yüzden
    /// aynı tohumla iki koşu aynı kareleri üretir. Klip başına ilerleme: kare başına <see cref="SubSteps"/> adım x 1/60 sn = 1/30 sn (30 fps).
    /// Grafikli çalışma ister (-nographics OLMADAN), bu yüzden [Explicit]: tools\run-tests.ps1 kapısına girmez.
    /// Ortam değişkenleri: SWEETSPOT_CAPTURE_DIR (kare klasörü; varsayılan sistem geçici klasörü altında sweetspot-capture; repo içine yazılmaz),
    /// SWEETSPOT_CAPTURE_CLIPS (virgülle ayrılmış klip adları; varsayılan hepsi). Tekrar üretim: tools\make-videos.ps1.
    /// </summary>
    [Explicit("Grafikli çalışma gerekir (-nographics olmadan); yalnız README videolarının karelerini yazmak için")]
    public class CaptureTests
    {
        private const float Dt = 1f / 60f;
        private const int SubSteps = 2;
        private const int Width = 390;
        private const int Height = 844;
        private const float Scale = 2f;

        private const string RescueLevel = "id: shot\nmoves: 1\ncontinue: 5\ncolors: 5\npreview: 2\ngoal: collect red 3\ngrid:\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. . B . . . B . .\n. . . . . . . . .\n. . . . B . . . .\n" +
            ". . . . . . . . .\n. . B . . . B . .\n. . . . . . . . .\n. . . . . . . . .\n";

        private sealed class Rig
        {
            public RenderTexture Target;
            public PanelSettings Panel;
            public GameObject Host;
            public GameController Controller;
            public Texture2D Readback;
            public string Dir;
            public int Index;
            public List<string> Notes = new List<string>();
        }

        [UnityTest]
        public IEnumerator CaptureClips()
        {
            string root = Environment.GetEnvironmentVariable("SWEETSPOT_CAPTURE_DIR");
            if (string.IsNullOrEmpty(root)) root = Path.Combine(Path.GetTempPath(), "sweetspot-capture");
            root = Path.GetFullPath(root);
            string wanted = Environment.GetEnvironmentVariable("SWEETSPOT_CAPTURE_CLIPS");
            HashSet<string> clips = new HashSet<string>(string.IsNullOrEmpty(wanted)
                ? new[] { "gameplay", "rescue", "tutorial", "gameplay-dark" }
                : wanted.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            Directory.CreateDirectory(root);

            bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            yield return new EnterPlayMode(false);

            if (clips.Contains("gameplay")) yield return Gameplay(Path.Combine(root, "gameplay"), false);
            if (clips.Contains("gameplay-dark")) yield return Gameplay(Path.Combine(root, "gameplay-dark"), true);
            if (clips.Contains("rescue")) yield return Rescue(Path.Combine(root, "rescue"));
            if (clips.Contains("tutorial")) yield return Tutorial(Path.Combine(root, "tutorial"));

            yield return new ExitPlayMode();
            EditorSettings.enterPlayModeOptionsEnabled = enabled;
            EditorSettings.enterPlayModeOptions = options;
        }

        // ---- klipler ----

        /// <summary>Oyun ekranı: oyuncu iki hamle yapar (oyunun kendi hamle bulucusu); takas, eşleşme, düşüş, şerit ve hedef çipi.</summary>
        private IEnumerator Gameplay(string dir, bool dark)
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            prefs.SetBool(PreferenceKeys.TutorialSeen, true);
            Rig rig = new Rig { Dir = dir };
            yield return Create(rig, dark, new GameConfig { ShowHome = true, Preferences = prefs });
            GameController c = rig.Controller;
            yield return Frames(c, 60);
            c.Play();
            yield return Frames(c, 150);
            Assert.That(c.Page, Is.EqualTo(AppPage.Game));
            Assert.That(c.IsBusy, Is.False, "giriş hareketi bitmeli");

            yield return Record(rig, 20);
            yield return PlayPlannedMove(rig, "1");
            yield return Record(rig, 14);
            yield return PlayPlannedMove(rig, "2");
            yield return Record(rig, 26);

            Finish(rig);
        }

        /// <summary>Son hamle: hamle bitince "Hamlen bitti" kurtarma sayfası açılır (üç eşit düğme; gerçek politika).</summary>
        private IEnumerator Rescue(string dir)
        {
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            prefs.SetBool(PreferenceKeys.TutorialSeen, true);
            GameConfig config = new GameConfig
            {
                ShowHome = true,
                Preferences = prefs,
                LevelText = RescueLevel,
                StartingLossStreak = 2,
                Policy = PolicyChoice.FrustrationGated
            };
            Rig rig = new Rig { Dir = dir };
            yield return Create(rig, false, config);
            GameController c = rig.Controller;
            yield return Frames(c, 60);
            c.Play();
            yield return Frames(c, 150);

            SwapMove pick = default(SwapMove);
            bool found = false;
            foreach (SwapMove m in c.Session.GetValidMoves())
            {
                GameSession probe = c.Session.Clone();
                probe.TrySwap(m.A, m.B);
                if (probe.State == SessionState.OutOfMoves && probe.PendingRescue.HasValue)
                {
                    pick = m;
                    found = true;
                    break;
                }
            }

            Assert.That(found, Is.True, "telafi gösterecek hamle bulunamadı");
            yield return Record(rig, 6);
            Assert.That(c.OnSwapRequested(pick.A, pick.B), Is.True);
            int guard = 0;
            while (!c.Sheet.IsOpen && guard++ < 600) yield return Record(rig, 1);
            Assert.That(c.Sheet.IsOpen, Is.True);
            rig.Notes.Add("sheet-open-frame " + rig.Index);
            Assert.That(c.Session.PendingRescue.HasValue, Is.True, "gerçek politika teklif vermeli");
            Assert.That(c.Sheet.BodyText, Is.EqualTo(c.Session.PendingRescue.Value.Reason));
            yield return Record(rig, 66);

            Finish(rig);
        }

        /// <summary>Öğretici: 1. adım (halkalı iki taş, oyuncu takası yapar), hamlenin gerçek sonucunu anlatan kart, sonraki adım kartı.</summary>
        private IEnumerator Tutorial(string dir)
        {
            Rig rig = new Rig { Dir = dir };
            yield return Create(rig, false, new GameConfig { ShowHome = true, Preferences = new MemoryPreferenceStore() });
            GameController c = rig.Controller;
            yield return Frames(c, 60);
            c.Play();
            yield return Frames(c, 150);
            Assert.That(c.Tutorial.IsOpen, Is.True);
            Assert.That(c.Tutorial.AwaitingMove, Is.True);

            yield return Record(rig, 36);
            SwapMove taught = c.Lesson.Move;
            Assert.That(c.OnSwapRequested(taught.A, taught.B), Is.True);
            int guard = 0;
            while (c.Tutorial.AwaitingMove && guard++ < 600) yield return Record(rig, 1);
            Assert.That(c.Tutorial.AwaitingMove, Is.False, "hamle oynayınca adım ilerlemeli");
            rig.Notes.Add("step2-frame " + rig.Index);
            yield return Record(rig, 60);
            c.Tutorial.Next();
            rig.Notes.Add("step3-frame " + rig.Index);
            yield return Record(rig, 66);

            Finish(rig);
        }

        // ---- yardımcılar ----

        /// <summary>
        /// Oyunun kendi hamle bulucusu (TutorialLesson.Plan: hedefi ilerleten, oyunu bitirmeyen, düşen taşları şeridin derinliğini aşmayan ilk
        /// hamle) hamleyi seçer; önce bir kopyada denenir ve gerçek sonuçlar doğrulanır (hedef ilerledi, düşen taşlar şeritte önceden görünüyordu).
        /// Sonra oyuncu o takası yapar ve oynatma bitene kadar kare yazılır.
        /// </summary>
        private IEnumerator PlayPlannedMove(Rig rig, string label)
        {
            GameController c = rig.Controller;
            TutorialLesson plan = TutorialLesson.Plan(c.Session);
            Assert.That(plan, Is.Not.Null, "geçerli hamle yok");
            GameSession probe = c.Session.Clone();
            MoveResult predicted = probe.TrySwap(plan.Move.A, plan.Move.B);
            Assert.That(predicted.Accepted, Is.True);
            plan.Learn(predicted, probe);
            Assert.That(plan.GoalCollected, Is.GreaterThan(0), "hamle hedefi ilerletmeli");
            Assert.That(plan.ShownAndFell, Is.GreaterThan(0), "düşen taşlar şeritte önceden görünmeli");
            rig.Notes.Add("move" + label + " goal+" + plan.GoalCollected + " shown-and-fell " + plan.ShownAndFell + " frame " + rig.Index);

            Assert.That(c.OnSwapRequested(plan.Move.A, plan.Move.B), Is.True);
            int guard = 0;
            do
            {
                yield return Record(rig, 1);
            }
            while (c.IsBusy && guard++ < 900);
            Assert.That(c.IsBusy, Is.False, "oynatma bitmeli");
        }

        private IEnumerator Create(Rig rig, bool dark, GameConfig config)
        {
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(SceneBuilder.LayoutPath);
            StyleSheet theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(SceneBuilder.ThemePath);
            PanelSettings template = AssetDatabase.LoadAssetAtPath<PanelSettings>(SceneBuilder.PanelSettingsPath);
            rig.Target = new RenderTexture(Mathf.RoundToInt(Width * Scale), Mathf.RoundToInt(Height * Scale), 24);
            rig.Target.Create();
            rig.Panel = UnityEngine.Object.Instantiate(template);
            rig.Panel.targetTexture = rig.Target;
            rig.Panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            rig.Panel.scale = Scale;
            rig.Readback = new Texture2D(rig.Target.width, rig.Target.height, TextureFormat.RGBA32, false);

            rig.Host = new GameObject("capture");
            UIDocument doc = rig.Host.AddComponent<UIDocument>();
            doc.panelSettings = rig.Panel;
            doc.visualTreeAsset = layout;
            yield return null;
            yield return null;
            VisualElement root = doc.rootVisualElement;
            root.styleSheets.Add(theme);
            config.StartDark = dark;
            rig.Controller = new GameController(root, config);

            if (Directory.Exists(rig.Dir)) Directory.Delete(rig.Dir, true);
            Directory.CreateDirectory(rig.Dir);
        }

        private static void Finish(Rig rig)
        {
            File.WriteAllLines(Path.Combine(rig.Dir, "notes.txt"), rig.Notes.ToArray());
            UnityEngine.Object.Destroy(rig.Host);
            UnityEngine.Object.Destroy(rig.Panel);
            UnityEngine.Object.Destroy(rig.Readback);
            rig.Target.Release();
        }

        /// <summary>Yazılmayan ilerleme (yerleşim ve giriş hareketi otursun): ScreenshotTests.Frames ile aynı.</summary>
        private static IEnumerator Frames(GameController c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                c.Tick(Dt);
                yield return null;
            }
        }

        /// <summary>Her çıkış karesi için SubSteps adım ilerler, kareyi okur ve f00000.png, f00001.png... olarak yazar.</summary>
        private static IEnumerator Record(Rig rig, int count)
        {
            for (int i = 0; i < count; i++)
            {
                for (int s = 0; s < SubSteps; s++) rig.Controller.Tick(Dt);
                yield return null;
                yield return new WaitForEndOfFrame();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rig.Target;
                rig.Readback.ReadPixels(new Rect(0, 0, rig.Target.width, rig.Target.height), 0, 0);
                rig.Readback.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(rig.Dir, "f" + rig.Index.ToString("D5") + ".png"), rig.Readback.EncodeToPNG());
                rig.Index++;
            }
        }
    }
}
