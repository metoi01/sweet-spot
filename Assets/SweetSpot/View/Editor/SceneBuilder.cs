using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SweetSpot.View;

namespace SweetSpot.ViewEditor
{
    /// <summary>
    /// Main.unity sahnesini koddan üretir (elle sahne düzenlemesi yok; sahne yeniden üretilebilir).
    /// Sahne: kamera, UIDocument (PanelSettings + Main.uxml) ve GameBootstrap (Theme.uss, ayarlar).
    /// Komut satırı: Unity -batchmode -projectPath ... -executeMethod SweetSpot.ViewEditor.SceneBuilder.BuildBatch
    /// Build Settings sahne listesi şefindir (ProjectSettings bu pakette değişmez); gerekirse rapora yazılır.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/SweetSpot/Scenes/Main.unity";
        public const string PanelSettingsPath = "Assets/SweetSpot/View/Settings/SweetSpotPanelSettings.asset";
        public const string LayoutPath = "Assets/SweetSpot/View/Layout/Main.uxml";
        public const string ThemePath = "Assets/SweetSpot/View/Layout/Theme.uss";
        public const string ThemeTssPath = "Assets/SweetSpot/View/Layout/SweetSpot.tss";

        [MenuItem("SweetSpot/Build Main Scene")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EnsurePanelSettings();

            // Önce yeni sahne: NewScene kullanılmayan varlıkları bellekten atar; varlıklar ondan SONRA yüklenmezse
            // sahneye yazılan başvurular boşa düşer.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            StyleSheet theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(ThemePath);
            if (panel == null) throw new InvalidOperationException("PanelSettings yüklenemedi: " + PanelSettingsPath);
            if (layout == null) throw new InvalidOperationException("Main.uxml yüklenemedi: " + LayoutPath);
            if (theme == null) throw new InvalidOperationException("Theme.uss yüklenemedi: " + ThemePath);

            GameObject cameraObject = new GameObject("Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.957f, 0.945f, 0.918f, 1f);
            camera.orthographic = true;
            cameraObject.tag = "MainCamera";

            GameObject game = new GameObject("SweetSpot");
            UIDocument document = game.AddComponent<UIDocument>();
            GameBootstrap bootstrap = game.AddComponent<GameBootstrap>();
            SerializedObject so = new SerializedObject(bootstrap);
            so.FindProperty("document").objectReferenceValue = document;
            so.FindProperty("layout").objectReferenceValue = layout;
            so.FindProperty("theme").objectReferenceValue = theme;
            so.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject docSo = new SerializedObject(document);
            docSo.FindProperty("m_PanelSettings").objectReferenceValue = panel;
            docSo.FindProperty("sourceAsset").objectReferenceValue = layout;
            docSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);
            EditorUtility.SetDirty(document);
            Debug.Log("[SceneBuilder] bagli: layout=" + (bootstrap.Layout != null) + " theme=" + (bootstrap.Theme != null) + " panel=" + (document.panelSettings != null));
            System.IO.Directory.CreateDirectory("Assets/SweetSpot/Scenes");
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("sahne kaydedilemedi: " + ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneBuilder] sahne üretildi: " + ScenePath);
        }

        /// <summary>-executeMethod girişi: sahneyi üretir, hata olursa çıkış kodu 1.</summary>
        public static void BuildBatch()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[SceneBuilder] " + e);
                EditorApplication.Exit(1);
            }
        }

        private static PanelSettings EnsurePanelSettings()
        {
            PanelSettings existing = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            ThemeStyleSheet tss = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemeTssPath);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<PanelSettings>();
                System.IO.Directory.CreateDirectory("Assets/SweetSpot/View/Settings");
                AssetDatabase.CreateAsset(existing, PanelSettingsPath);
            }

            existing.themeStyleSheet = tss;
            existing.scaleMode = PanelScaleMode.ConstantPixelSize;
            existing.scale = 1f;
            existing.sortingOrder = 0;
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            return existing;
        }
    }
}
