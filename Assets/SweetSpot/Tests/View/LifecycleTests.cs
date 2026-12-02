using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.UIElements;
using SweetSpot.Core.Rules;
using SweetSpot.View.Hud;
using SweetSpot.View.Tests.Support;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests
{
    /// <summary>
    /// Yaşam döngüsü: UIDocument kapanıp açılınca kökü yeniden klonlar; GameBootstrap eski denetleyiciyi çözer, yenisini yeni ağaca bağlar.
    /// Alt sayfa kapalıyken stil her kare yeniden yazılmaz.
    /// </summary>
    public class LifecycleTests
    {
        private const float Dt = 1f / 60f;

        private static GameBootstrap SceneBootstrap()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            GameBootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<GameBootstrap>();
            Assert.That(bootstrap, Is.Not.Null);
            // Testler oyuncunun PlayerPrefs'ine yazmaz.
            bootstrap.PreferencesOverride = new MemoryPreferenceStore();
            return bootstrap;
        }

        [Test]
        public void Bootstrap_RecloneOfTheRoot_DisposesTheOldController_AndBindsANewOne()
        {
            GameBootstrap bootstrap = SceneBootstrap();
            VisualElement root = new VisualElement();
            bootstrap.Layout.CloneTree(root);

            Assert.That(bootstrap.EnsureBuilt(root), Is.True, "ilk kurulum");
            GameController first = bootstrap.Controller;
            first.Board.SetAvailableSize(360f, 520f);
            first.RunUntilIdle(15f);
            Assert.That(bootstrap.EnsureBuilt(root), Is.False, "aynı ağaçta yeniden kurulmaz");
            Assert.That(bootstrap.Controller, Is.SameAs(first));

            // UIDocument yeniden etkinleşince yaptığı gibi: kök boşaltılıp ağaç yeniden klonlanır.
            root.Clear();
            bootstrap.Layout.CloneTree(root);
            Assert.That(root.Q<VisualElement>("screen"), Is.Not.SameAs(first.Screen), "önkoşul: ağaç yeniden klonlandı");

            Assert.That(bootstrap.EnsureBuilt(root), Is.True, "yeni ağaç için yeni denetleyici kurulmalı");
            GameController second = bootstrap.Controller;
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(first.IsDisposed, Is.True, "eski denetleyici çözülmeli");
            Assert.That(second.IsDisposed, Is.False);
            Assert.That(second.Screen, Is.SameAs(root.Q<VisualElement>("screen")), "yeni denetleyici yeni ağaca bağlı");

            // Eski denetleyici artık hiçbir şey yapmaz: girdi kapalı, Tick boş.
            Assert.That(first.Input.CanInput(), Is.False);
            Assert.DoesNotThrow(() => first.Tick(Dt));

            // Yenisi oynanır (sahne ana ekranla açılır: "Oyna", ilk açılış öğreticisi geçilir).
            Assert.That(second.Page, Is.EqualTo(AppPage.Home));
            second.Play();
            second.Tutorial.Skip();
            second.Board.SetAvailableSize(360f, 520f);
            second.RunUntilIdle(15f);
            SwapMove move = second.Session.GetValidMoves()[0];
            Assert.That(second.OnSwapRequested(move.A, move.B), Is.True);
            second.RunUntilIdle(30f);
            Assert.That(ViewFixtures.Diff(second), Is.Null);
        }

        [Test]
        public void Bootstrap_Teardown_DisposesAndReleasesTheController()
        {
            GameBootstrap bootstrap = SceneBootstrap();
            VisualElement root = new VisualElement();
            bootstrap.Layout.CloneTree(root);
            bootstrap.EnsureBuilt(root);
            GameController c = bootstrap.Controller;

            bootstrap.Teardown();
            Assert.That(bootstrap.Controller, Is.Null);
            Assert.That(c.IsDisposed, Is.True);
            Assert.That(c.Board.parent, Is.Null, "tahta ağaçtan kaldırılır");
            Assert.DoesNotThrow(() => bootstrap.Teardown(), "tekrar çağrılabilir");

            // Yeniden etkinleşme: aynı kök için yeni denetleyici kurulur (eski çözülmüş olduğu için).
            Assert.That(bootstrap.EnsureBuilt(root), Is.True);
            Assert.That(bootstrap.Controller, Is.Not.SameAs(c));
        }

        [Test]
        public void ClosedSheet_DoesNotRewriteItsStyleEveryFrame()
        {
            GameController c = ViewFixtures.NewController();
            c.RunUntilIdle(15f);
            VisualElement layer = FindLayer(c);
            c.Sheet.Show(EndSheetModel.Lost());
            c.RunUntilIdle(10f);
            Assert.That(layer.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            c.Sheet.Hide();
            c.RunUntilIdle(10f);
            Assert.That(c.Sheet.IsVisible, Is.False);
            Assert.That(layer.style.display.value, Is.EqualTo(DisplayStyle.None), "kapanınca bir kez gizlenir");

            // Dışarıdan bir değer yazılırsa kapalı sayfa her kare onu ezmez: stil yalnız değişimde yazılır.
            layer.style.display = DisplayStyle.Flex;
            for (int i = 0; i < 5; i++) c.Tick(Dt);
            Assert.That(layer.style.display.value, Is.EqualTo(DisplayStyle.Flex), "kapalı sayfa her kare display yazıyor");
        }

        private static VisualElement FindLayer(GameController c)
        {
            return c.Root.Q<VisualElement>("sheet-layer");
        }
    }
}
