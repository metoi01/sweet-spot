using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using SweetSpot.Core.Rules;
using SessionState = SweetSpot.Core.Session.SessionState;
using SweetSpot.Core.Session;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests
{
    public class SceneAndHygieneTests
    {
        private static string ProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        [Test]
        public void MainScene_Exists_WithABootstrapWiredToLayoutThemeAndPanelSettings()
        {
            Assert.That(File.Exists(Path.Combine(ProjectRoot(), SceneBuilder.ScenePath)), Is.True, "Main.unity yok");
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            GameBootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<GameBootstrap>();
            Assert.That(bootstrap, Is.Not.Null, "sahnede GameBootstrap yok");
            Assert.That(bootstrap.Layout, Is.Not.Null, "layout bağlı değil");
            Assert.That(bootstrap.Theme, Is.Not.Null, "tema bağlı değil");
            Assert.That(bootstrap.Document, Is.Not.Null);
            Assert.That(bootstrap.Document.panelSettings, Is.Not.Null, "PanelSettings bağlı değil");
            Assert.That(bootstrap.Document.panelSettings.themeStyleSheet, Is.Not.Null, "çalışma zamanı teması yok");
            Assert.That(bootstrap.Document.visualTreeAsset, Is.SameAs(bootstrap.Layout));
        }

        [Test]
        public void MainScene_BootstrapBuilds_LoadsALevel_PlaysAMove_WithoutExceptions()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            GameBootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<GameBootstrap>();
            VisualElement root = new VisualElement();
            bootstrap.Layout.CloneTree(root);
            MemoryPreferenceStore prefs = new MemoryPreferenceStore();
            bootstrap.PreferencesOverride = prefs;

            GameController c = bootstrap.Build(root, bootstrap.MakeConfig());
            c.Board.SetAvailableSize(360f, 520f);
            c.RunUntilIdle(15f);
            // Sahne ana ekranla açılır; "Oyna" seviyeyi başlatır, ilk açılışta öğretici bir kez gelir.
            Assert.That(c.Page, Is.EqualTo(AppPage.Home));
            Assert.That(c.CanInput, Is.False, "ana ekrandayken hamle yapılamaz");
            c.Menus.PlayButton.Activate();
            Assert.That(c.Page, Is.EqualTo(AppPage.Game));
            Assert.That(c.Tutorial.IsOpen, Is.True, "ilk açılışta öğretici");
            c.Tutorial.SkipButton.Activate();
            Assert.That(prefs.GetBool(PreferenceKeys.TutorialSeen, false), Is.True);
            c.RunUntilIdle(15f);

            Assert.That(c.Session.Level.Id, Is.EqualTo(DemoLevel.Id));
            Assert.That(c.Session.State, Is.EqualTo(SessionState.Playing));
            SwapMove move = c.Session.GetValidMoves()[0];
            int before = c.Session.MovesLeft;
            Assert.DoesNotThrow(() =>
            {
                Assert.That(c.OnSwapRequested(move.A, move.B), Is.True);
                c.RunUntilIdle(30f);
            });
            Assert.That(c.Session.MovesLeft, Is.EqualTo(before - 1));
            Assert.That(ViewFixtures.Diff(c), Is.Null);
        }

        [Test]
        public void ANewLevel_PlaysEndToEnd_ThroughTheSameController()
        {
            GameController c = ViewFixtures.NewController(new GameConfig { Seed = 77 });
            c.RunUntilIdle(15f);
            int guard = 0;
            while (c.Session.State == SessionState.Playing && guard++ < 40)
            {
                SwapMove move = c.Session.GetValidMoves()[0];
                c.OnSwapRequested(move.A, move.B);
                c.RunUntilIdle(30f);
                Assert.That(ViewFixtures.Diff(c), Is.Null, "hamle " + guard);
            }

            Assert.That(c.Session.State, Is.Not.EqualTo(SessionState.Playing), "seviye bir sonuca varmalı (kazan, kaybet ya da teklif)");
        }

        // ---- gölgeleme (CS0118) ve katman sınırları ----

        private static readonly string[] ForbiddenNamespaceParts = { "Board", "Input", "Motion", "UI", "Layout", "Editor" };

        [Test]
        public void Namespaces_DoNotShadowTypesOrUnityNamespaces_Cs0118()
        {
            Assembly[] assemblies = { typeof(GameController).Assembly, typeof(SceneBuilder).Assembly };
            HashSet<string> namespaceParts = new HashSet<string>();
            foreach (Assembly asm in assemblies)
            {
                foreach (Type t in asm.GetTypes())
                {
                    if (t.Namespace == null) continue;
                    foreach (string part in t.Namespace.Split('.')) namespaceParts.Add(part);
                }
            }

            foreach (string part in namespaceParts)
            {
                Assert.That(ForbiddenNamespaceParts, Does.Not.Contain(part), "yasak ad alanı parçası: " + part);
            }

            // Hiçbir tür adı bir ad alanı parçasıyla çakışmaz (SweetSpot.View.BoardView ad alanı ile BoardView sınıfı gibi).
            foreach (Assembly asm in assemblies)
            {
                foreach (Type t in asm.GetTypes())
                {
                    if (t.IsNested || t.Namespace == null || !t.Namespace.StartsWith("SweetSpot", StringComparison.Ordinal)) continue;
                    Assert.That(namespaceParts.Contains(t.Name), Is.False, "tür adı ad alanı parçasıyla aynı: " + t.FullName);
                }
            }

            // Çekirdek tür adlarıyla da çakışmaz (örn. Core.Model.Board).
            HashSet<string> coreTypeNames = new HashSet<string>(typeof(SweetSpot.Core.Model.Board).Assembly.GetTypes().Select(t => t.Name));
            foreach (string part in namespaceParts) Assert.That(coreTypeNames.Contains(part), Is.False, "ad alanı parçası çekirdek türüyle aynı: " + part);

            // Ad alanları klasör yapısıyla uyuşur: dört alt ad alanı dışında yalnız kök ve ViewEditor var.
            HashSet<string> allowed = new HashSet<string> { "SweetSpot.View", "SweetSpot.View.BoardView", "SweetSpot.View.Springs", "SweetSpot.View.Hud", "SweetSpot.View.InputHandling", "SweetSpot.ViewEditor" };
            foreach (Assembly asm in assemblies)
            {
                foreach (Type t in asm.GetTypes())
                {
                    if (t.Namespace == null || t.IsNested) continue;
                    if (t.Namespace.Contains("<")) continue;
                    Assert.That(allowed.Contains(t.Namespace), Is.True, "beklenmeyen ad alanı: " + t.Namespace + " (" + t.Name + ")");
                }
            }
        }

        [Test]
        public void LayoutFolder_HasOnlyUxmlAndUss_NoCSharp()
        {
            string layout = Path.Combine(ProjectRoot(), "Assets/SweetSpot/View/Layout");
            foreach (string file in Directory.GetFiles(layout, "*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                Assert.That(new[] { ".uxml", ".uss", ".tss", ".meta" }, Does.Contain(ext), "Layout/ içinde yalnız UXML/USS olmalı: " + file);
            }
        }

        [Test]
        public void CoreDoesNotKnowTheView_DependencyIsOneWay()
        {
            string[] coreRefs = typeof(SweetSpot.Core.Session.GameSession).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            Assert.That(coreRefs, Does.Not.Contain("SweetSpot.View"));
            string[] viewRefs = typeof(GameController).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            Assert.That(viewRefs, Does.Contain("SweetSpot.Core"));
            Assert.That(viewRefs, Does.Not.Contain("SweetSpot.Sim"));
            Assert.That(viewRefs, Does.Not.Contain("SweetSpot.Cohort"));
            string asmdef = File.ReadAllText(Path.Combine(ProjectRoot(), "Assets/SweetSpot/Core/SweetSpot.Core.asmdef"));
            Assert.That(asmdef, Does.Not.Contain("SweetSpot.View"));
        }

        // ---- hareket kuralı bekçisi (feel: süre, ease, zamanlayıcı yok; her hareket kütle + yay + sönümlemeden) ----
        // feel'in audit.mjs'i .cs/.uss dosyalarını taramaz (teyit edildi): View için tek bekçi bu listedir.

        /// <summary>USS/UXML'de yasak kalıplar: geçiş ve animasyonun bütün yazımları, ease anahtar sözcükleri, eğri işlevleri.</summary>
        public static readonly KeyValuePair<string, Regex>[] ForbiddenStyle =
        {
            Rule("transition / transition-*", @"\btransition(-[a-z-]+)?\s*:"),
            Rule("animation / animation-*", @"\banimation(-[a-z-]+)?\s*:"),
            Rule("@keyframes", @"@keyframes"),
            Rule("cubic-bezier()", @"cubic-bezier\s*\("),
            Rule("steps()", @"\bsteps\s*\("),
            Rule("ease anahtar sözcüğü", @"\bease(-in-out|-in|-out)?\b"),
            Rule("UXML satır içi transition", @"style\s*=\s*""[^""]*transition"),
        };

        /// <summary>C#'ta yasak kalıplar: ara değer (Lerp/SmoothStep), zamanlayıcı, korutin, zamanla elle hareket, eğri, tween, USS geçişi.</summary>
        public static readonly KeyValuePair<string, Regex>[] ForbiddenCode =
        {
            Rule("Lerp (Mathf/Vector/Color/Quaternion, LerpUnclamped)", @"\b\w*\.Lerp(Unclamped)?\s*\(|\bLerpUnclamped\b|\bInverseLerp\b"),
            Rule("SmoothDamp", @"\bSmoothDamp(Angle)?\b"),
            Rule("SmoothStep", @"\bSmoothStep\b"),
            Rule("MoveTowards", @"\bMoveTowards(Angle)?\s*\("),
            Rule("WaitForSeconds", @"\bWaitForSeconds(Realtime)?\b"),
            Rule("StartCoroutine", @"\bStartCoroutine\b"),
            Rule("IEnumerator (korutin)", @"\bIEnumerator\b"),
            Rule("schedule.Execute / ExecuteLater / Every / StartingIn", @"\bschedule\s*\.\s*Execute\b|\bExecuteLater\b|\.\s*Every\s*\(|\.\s*StartingIn\s*\(|\.\s*ForDuration\s*\("),
            Rule("Time.* süresi (deltaTime, unscaledDeltaTime, time, unscaledTime, realtimeSinceStartup...)",
                @"\bTime\s*\.\s*(deltaTime|unscaledDeltaTime|smoothDeltaTime|fixedDeltaTime|time|unscaledTime|timeAsDouble|realtimeSinceStartup|realtimeSinceStartupAsDouble|timeSinceLevelLoad)\b"),
            Rule("Stopwatch / DateTime.Now ile zamanlama", @"\bStopwatch\b|\bDateTime\s*\.\s*(Now|UtcNow)\b"),
            Rule("AnimationCurve", @"\bAnimationCurve\b"),
            Rule("DOTween / Tween", @"\bDOTween\b|\bTween\w*|\w+Tween\b"),
            Rule("Easing / EasingMode / EasingFunction", @"\bEasing\w*"),
            Rule("USS geçişi C#'tan (style.transition*)", @"\btransition(Property|Duration|TimingFunction|Delay)\b|\bStyleList<TimeValue>|\bTimeValue\b"),
            Rule("UI Toolkit deneysel animasyon", @"\bexperimental\s*\.\s*animation\b|\bValueAnimation\b"),
            Rule("Invoke / InvokeRepeating (MonoBehaviour, gecikmeli)", @"(?<!\.)\bInvoke(Repeating)?\s*\(\s*(nameof|"")"),
        };

        /// <summary>
        /// Açık istisnalar: dosya (View köküne göre) + kural adı + izin verilen tam sayı + gerekçe. Sayı tam tutmalı: istisna fazlası da,
        /// kullanılmayan (bayat) istisna da kırmızıdır.
        /// </summary>
        public static readonly (string File, string Rule, int Count, string Why)[] Allowed =
        {
            ("GameBootstrap.cs", "Time.* süresi (deltaTime, unscaledDeltaTime, time, unscaledTime, realtimeSinceStartup...)", 1,
                "Time.unscaledDeltaTime yalnız yaylara kare süresini (dt) verir; hareketin süresi ve eğrisi yaydan gelir, sabit süre değildir."),
            ("Hud/SheetView.cs", "schedule.Execute / ExecuteLater / Every / StartingIn", 1,
                "schedule.Execute gecikmesiz, tek seferlik: sayfa açılınca ilk düğmeye odağı bir sonraki güncellemede verir; hiçbir şeyi hareket ettirmez."),
        };

        private static KeyValuePair<string, Regex> Rule(string name, string pattern)
        {
            return new KeyValuePair<string, Regex>(name, new Regex(pattern));
        }

        /// <summary>Kökteki .uss/.uxml/.cs dosyalarını tarar; istisnaları düşerek ihlalleri döner (boş = temiz).</summary>
        public static List<string> ScanForHandPickedMotion(string root, IEnumerable<(string File, string Rule, int Count, string Why)> allowed)
        {
            List<string> problems = new List<string>();
            Dictionary<string, int> allowance = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var a in allowed) allowance[a.File + "|" + a.Rule] = a.Count;

            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                KeyValuePair<string, Regex>[] rules;
                if (ext == ".uss" || ext == ".uxml" || ext == ".tss") rules = ForbiddenStyle;
                else if (ext == ".cs") rules = ForbiddenCode;
                else continue;
                string rel = file.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                string text = StripComments(File.ReadAllText(file));
                foreach (KeyValuePair<string, Regex> rule in rules)
                {
                    int count = rule.Value.Matches(text).Count;
                    string key = rel + "|" + rule.Key;
                    int permitted;
                    if (allowance.TryGetValue(key, out permitted))
                    {
                        used.Add(key);
                        if (count != permitted) problems.Add(rel + ": '" + rule.Key + "' " + count + " kez (istisna tam " + permitted + " izin verir)");
                    }
                    else if (count > 0)
                    {
                        problems.Add(rel + ": '" + rule.Key + "' -> " + rule.Value.Match(text).Value);
                    }
                }
            }

            foreach (string key in allowance.Keys)
            {
                if (!used.Contains(key)) problems.Add("bayat istisna (dosya yok): " + key);
            }

            return problems;
        }

        [Test]
        public void NoHandPickedDurationsOrEasings_InCodeOrStyles()
        {
            string view = Path.Combine(ProjectRoot(), "Assets/SweetSpot/View");
            List<string> problems = ScanForHandPickedMotion(view, Allowed);
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
            foreach (var a in Allowed) Assert.That(a.Why, Is.Not.Empty, "istisnanın gerekçesi yazılmalı: " + a.File);
        }

        /// <summary>Gizli mutantlar: her yasak kalıp geçici bir dosyada yakalanmalı; istisna yalnız kendi dosyasında ve sayısında geçerli.</summary>
        [Test]
        public void MotionGuard_CatchesEveryForbiddenPattern_InHiddenMutants()
        {
            string[] styleMutants =
            {
                ".screen { transition: opacity 0.2s; }",
                ".screen { transition-duration: 0.2s; }",
                ".screen { transition-property: opacity; }",
                ".screen { transition-timing-function: ease-out; }",
                ".screen { transition-delay: 0.1s; }",
                ".screen { animation: pulse 1s; }",
                ".screen { animation-duration: 1s; }",
                "@keyframes pulse { }",
                ".a { -x: cubic-bezier(0.2, 0, 0, 1); }",
                ".a { -x: steps(4); }",
                ".a { -x: ease; }",
                ".a { -x: ease-in-out; }",
            };
            string[] codeMutants =
            {
                "var a = Mathf.Lerp(0f, 1f, t);",
                "var a = Vector2.Lerp(x, y, t);",
                "var a = Color.Lerp(x, y, t);",
                "var a = Vector3.LerpUnclamped(x, y, t);",
                "var a = Mathf.InverseLerp(0f, 1f, v);",
                "var a = Mathf.SmoothDamp(x, y, ref v, 0.3f);",
                "var a = Mathf.SmoothStep(0f, 1f, t);",
                "var a = Mathf.MoveTowards(x, y, 0.1f);",
                "yield return new WaitForSeconds(0.2f);",
                "StartCoroutine(Run());",
                "IEnumerator Run() { yield break; }",
                "el.schedule.Execute(Move).Every(16);",
                "el.schedule.Execute(Move).StartingIn(200);",
                "x += speed * Time.deltaTime;",
                "x += speed * Time.unscaledDeltaTime;",
                "float t = Time.time;",
                "float t = Time.unscaledTime;",
                "float t = Time.realtimeSinceStartup;",
                "var w = Stopwatch.StartNew();",
                "var c = new AnimationCurve();",
                "DOTween.To(() => x, v => x = v, 1f, 0.3f);",
                "transform.DOMoveTween(1f);",
                "var e = EasingMode.EaseOut;",
                "el.style.transitionDuration = new StyleList<TimeValue>(list);",
                "el.style.transitionProperty = props;",
                "el.style.transitionTimingFunction = fns;",
                "el.experimental.animation.Start(0f, 1f, 300, (e, v) => { });",
                "Invoke(\"Hide\", 0.3f);",
            };

            string dir = Path.Combine(Path.GetTempPath(), "sweetspot-motion-guard-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                for (int i = 0; i < styleMutants.Length; i++)
                {
                    string path = Path.Combine(dir, "m" + i + ".uss");
                    File.WriteAllText(path, styleMutants[i]);
                    Assert.That(ScanForHandPickedMotion(dir, new (string, string, int, string)[0]), Is.Not.Empty, "yakalanmadı (USS): " + styleMutants[i]);
                    File.Delete(path);
                }

                for (int i = 0; i < codeMutants.Length; i++)
                {
                    string path = Path.Combine(dir, "m" + i + ".cs");
                    File.WriteAllText(path, "class M { void F() { " + codeMutants[i] + " } }");
                    Assert.That(ScanForHandPickedMotion(dir, new (string, string, int, string)[0]), Is.Not.Empty, "yakalanmadı (C#): " + codeMutants[i]);
                    File.Delete(path);
                }

                // Aynı kalıp yorumdaysa sayılmaz; masum sözcükler (Release, Between) yakalanmaz.
                File.WriteAllText(Path.Combine(dir, "clean.cs"), "class M { // Mathf.Lerp yok\n /* transition */ void Release() { int between = 0; } }");
                File.WriteAllText(Path.Combine(dir, "clean.uss"), "/* transition: x; */ .a { color: #000000; }");
                Assert.That(ScanForHandPickedMotion(dir, new (string, string, int, string)[0]), Is.Empty);

                // İstisna yalnız kendi sayısında: ikinci bir unscaledDeltaTime kırmızıdır.
                File.WriteAllText(Path.Combine(dir, "GameBootstrap.cs"), "class B { void U() { a(Time.unscaledDeltaTime); b(Time.unscaledDeltaTime); } }");
                Assert.That(ScanForHandPickedMotion(dir, Allowed), Is.Not.Empty, "istisna sayısı aşıldı ama yakalanmadı");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void ThemeTypography_NothingTiny_EveryFontSizeAtLeast14px()
        {
            // image-prompts "nothing tiny": masaüstünde en küçük metin >= 14 px; telefon aynı mantıksal px'i 2x ölçekte çizer (>= 13 mantıksal).
            UssSheet uss = UssSheet.LoadTheme();
            int checkedCount = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> rule in uss.Rules)
            {
                string size;
                if (!rule.Value.TryGetValue("font-size", out size)) continue;
                checkedCount++;
                Assert.That(UssSheet.ParsePx(size), Is.GreaterThanOrEqualTo(14f), rule.Key + " font-size " + size);
            }

            Assert.That(checkedCount, Is.GreaterThanOrEqualTo(8), "test önkoşulu: tema yazı boylarını tanımlıyor");
            string[] code = Directory.GetFiles(Path.Combine(ProjectRoot(), "Assets/SweetSpot/View"), "*.cs", SearchOption.AllDirectories);
            foreach (string file in code) Assert.That(File.ReadAllText(file), Does.Not.Contain("fontSize"), "yazı boyu yalnız Theme.uss'te: " + file);
        }

        private static string StripComments(string text)
        {
            text = Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            return Regex.Replace(text, @"//[^\n]*", string.Empty);
        }

        [Test]
        public void TextsAreTurkish_AndKeepTheirSpecialCharacters()
        {
            Assert.That(SweetSpot.View.Hud.Strings.Leave, Is.EqualTo("Seviyeden çık"));
            Assert.That(SweetSpot.View.Hud.Strings.SheetTitle, Is.EqualTo("Hamlen bitti"));
            Assert.That(SweetSpot.View.Hud.Strings.StripCaption, Is.EqualTo("Sıradaki taşlar"));
            Assert.That(SweetSpot.View.Hud.Strings.HowToPlay, Is.EqualTo("Nasıl oynanır"));
            Assert.That(SweetSpot.View.Hud.Strings.Next, Is.EqualTo("İleri"));
            Assert.That(SweetSpot.View.Hud.Strings.Skip, Is.EqualTo("Geç"));
            Assert.That(SweetSpot.View.Hud.Strings.TutorialStrip(2), Does.Contain("sonraki 2 taş"));
            Assert.That(SweetSpot.View.Hud.Strings.Chain(3), Is.EqualTo("Zincir ×3"));
            // Kültürden bağımsız biçimleme: tr-TR altında da aynı.
            System.Globalization.CultureInfo old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
                Assert.That(SweetSpot.View.Hud.Strings.FreeRescue(3), Is.EqualTo("+3 ücretsiz hamle al"));
                Assert.That(SweetSpot.View.Hud.Strings.GoalCount(12), Is.EqualTo("× 12"));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = old;
            }
        }
    }
}
