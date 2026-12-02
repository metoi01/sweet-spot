using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SessionState = SweetSpot.Core.Session.SessionState;
using SweetSpot.Core.Session;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests
{
    /// <summary>
    /// Ekran görüntüsü alıcı: oyun ekranı, telafi alt sayfası, ana ekran, ayarlar ve öğretici; telefon (390x844 mantıksal) ve masaüstü
    /// (1280x800), açık ve koyu tema; ayrıca iki yatay pencere boyunda oyun ekranı (949x730, 1920x1080).
    /// Grafikli çalışma ister (-nographics OLMADAN), bu yüzden [Explicit]: tools\run-tests.ps1 kapısına girmez.
    /// Komut: Unity -batchmode -projectPath ... -runTests -testPlatform EditMode -testFilter SweetSpot.View.Tests.ScreenshotTests
    /// PNG'ler Assets dışındaki screenshots\ klasörüne yazılır. Panel RenderTexture'a çizilir (Game görünümü boyutuna bağlı değil).
    /// Süre: yaklaşık 7600 kare oynatır ve Play Mode'a girer. Ölçülen: batch (-nographics olmadan) ~14 sn; Editor penceresi (komut satırından
    /// açılmış) ~38 sn. Unity Test Runner penceresinden elle çalıştırıldığında 180 sn'lik varsayılan zaman aşımına düşmüştür (kare hızı
    /// pencere durumuna bağlı; kilitlenme mi yavaşlık mı olduğu doğrulanamadı); bu yüzden [Timeout] 15 dk'dır. Yine de bu testi Test
    /// Runner penceresinden değil, yukarıdaki komutla koşun. Ad önekiyle geniş filtre (örn. SweetSpot.View.Tests) [Explicit] testleri de
    /// seçebilir; her zaman tam sınıf adını verin. Koşudan sonra screenshots\ ve ProjectSettings\EditorSettings.asset değişir: gözden geçirin.
    /// </summary>
    [Explicit("Grafikli çalışma gerekir (-nographics olmadan); yalnız ekran görüntüsü almak için")]
    public class ScreenshotTests
    {
        private sealed class Shot
        {
            public string Name;
            public int Width;
            public int Height;
            public float Scale;
            public bool Dark;
            public bool GameOnly;
        }

        private static readonly Shot[] Shots =
        {
            new Shot { Name = "telefon-acik", Width = 390, Height = 844, Scale = 2f, Dark = false },
            new Shot { Name = "masaustu-acik", Width = 1280, Height = 800, Scale = 1f, Dark = false },
            new Shot { Name = "telefon-koyu", Width = 390, Height = 844, Scale = 2f, Dark = true },
            new Shot { Name = "masaustu-koyu", Width = 1280, Height = 800, Scale = 1f, Dark = true },
            new Shot { Name = "masaustu-949x730-acik", Width = 949, Height = 730, Scale = 1f, Dark = false, GameOnly = true },
            new Shot { Name = "masaustu-1920x1080-acik", Width = 1920, Height = 1080, Scale = 1f, Dark = false, GameOnly = true }
        };

        private enum Mode
        {
            Game,
            Rescue,
            Menus
        }

        private const string RescueLevel = "id: shot\nmoves: 1\ncontinue: 5\ncolors: 5\npreview: 2\ngoal: collect red 3\ngrid:\n" +
            ". . . . . . . . .\n. . . . . . . . .\n. . B . . . B . .\n. . . . . . . . .\n. . . . B . . . .\n" +
            ". . . . . . . . .\n. . B . . . B . .\n. . . . . . . . .\n. . . . . . . . .\n";

        [UnityTest, Timeout(900000)]
        public IEnumerator CaptureScreens()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "screenshots"));
            Directory.CreateDirectory(dir);
            bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            yield return new EnterPlayMode(false);

            foreach (Shot shot in Shots)
            {
                yield return Run(shot, dir, Mode.Game);
                if (shot.GameOnly) continue;
                yield return Run(shot, dir, Mode.Rescue);
                yield return Run(shot, dir, Mode.Menus);
            }

            yield return new ExitPlayMode();
            EditorSettings.enterPlayModeOptionsEnabled = enabled;
            EditorSettings.enterPlayModeOptions = options;
        }

        private IEnumerator Run(Shot shot, string dir, Mode mode)
        {
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(SceneBuilder.LayoutPath);
            StyleSheet theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(SceneBuilder.ThemePath);
            PanelSettings template = AssetDatabase.LoadAssetAtPath<PanelSettings>(SceneBuilder.PanelSettingsPath);
            RenderTexture rt = new RenderTexture(Mathf.RoundToInt(shot.Width * shot.Scale), Mathf.RoundToInt(shot.Height * shot.Scale), 24);
            rt.Create();
            PanelSettings panel = Object.Instantiate(template);
            panel.targetTexture = rt;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = shot.Scale;

            GameObject go = new GameObject("shot");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.panelSettings = panel;
            doc.visualTreeAsset = layout;
            yield return null;
            yield return null;
            VisualElement root = doc.rootVisualElement;
            root.styleSheets.Add(theme);

            GameConfig config = new GameConfig { StartDark = shot.Dark };
            if (mode == Mode.Menus)
            {
                config.ShowHome = true;
                config.Preferences = new MemoryPreferenceStore();
            }

            if (mode == Mode.Rescue)
            {
                config.LevelText = RescueLevel;
                config.StartingLossStreak = 2;
                // Gerçek politika: gerekçe satırı FrustrationGatedPolicy'nin kendi Reason metnidir (fikstür metni değil).
                config.Policy = PolicyChoice.FrustrationGated;
            }

            GameController c = new GameController(root, config);
            yield return Frames(c, 150);

            if (mode == Mode.Menus)
            {
                yield return Save(rt, Path.Combine(dir, shot.Name + "-ana-ekran.png"));
                // İlk Oyna: öğretici açılır (ilk adım: oyuncu halkalı iki taşı kendisi değiştirir).
                c.Play();
                yield return Frames(c, 150);
                yield return Save(rt, Path.Combine(dir, shot.Name + "-ogretici.png"));
                // Oyuncunun hamlesi oynar; öğretici hamlenin gerçek sonucunu anlatır (hedef, sonra şerit).
                SwapMove taught = c.Lesson.Move;
                c.OnSwapRequested(taught.A, taught.B);
                yield return Frames(c, 300);
                yield return Save(rt, Path.Combine(dir, shot.Name + "-ogretici-hedef.png"));
                c.Tutorial.Next();
                yield return Frames(c, 90);
                yield return Save(rt, Path.Combine(dir, shot.Name + "-ogretici-serit.png"));
                c.Tutorial.Skip();
                yield return Frames(c, 60);
                c.OpenSettings();
                yield return Frames(c, 150);
                yield return Save(rt, Path.Combine(dir, shot.Name + "-ayarlar.png"));
            }
            else if (mode == Mode.Game)
            {
                yield return Save(rt, Path.Combine(dir, shot.Name + "-oyun.png"));
                if (shot.GameOnly)
                {
                    Object.Destroy(go);
                    Object.Destroy(panel);
                    rt.Release();
                    yield break;
                }

                // Hareket halinde bir kare: takas başladıktan kısa süre sonra.
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                yield return Frames(c, 14);
                yield return Save(rt, Path.Combine(dir, shot.Name + "-hareket.png"));
                yield return Frames(c, 200);
            }
            else
            {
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
                c.OnSwapRequested(pick.A, pick.B);
                yield return Frames(c, 400);
                Assert.That(c.Sheet.IsOpen, Is.True);
                Assert.That(c.Session.PendingRescue.HasValue, Is.True, "gerçek politika teklif vermeli");
                Assert.That(c.Sheet.BodyText, Is.EqualTo(c.Session.PendingRescue.Value.Reason));
                Assert.That(c.Sheet.BodyText, Does.Contain("ücretsiz +3 hamle"));
                yield return Save(rt, Path.Combine(dir, shot.Name + "-telafi.png"));
            }

            Object.Destroy(go);
            Object.Destroy(panel);
            rt.Release();
        }

        private static IEnumerator Frames(GameController c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                c.Tick(1f / 60f);
                yield return null;
            }
        }

        private static IEnumerator Save(RenderTexture rt, string path)
        {
            yield return new WaitForEndOfFrame();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
