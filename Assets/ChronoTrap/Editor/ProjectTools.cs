using System.IO;
using ChronoTrap.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChronoTrap.EditorTools
{
    // Utilisable depuis le menu ou en ligne de commande :
    //   Unity -batchmode -projectPath . -executeMethod ChronoTrap.EditorTools.ProjectTools.Setup -quit
    //   Unity -batchmode -projectPath . -executeMethod ChronoTrap.EditorTools.ProjectTools.BuildWindows -quit
    public static class ProjectTools
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string PanelSettingsPath = "Assets/ChronoTrap/Resources/UI/PanelSettings.asset";
        private const string ThemePath = "Assets/ChronoTrap/Resources/UI/RuntimeTheme.tss";
        private const string WindowsBuildPath = "Builds/Windows/ChronoTrap.exe";

        [MenuItem("ChronoTrap/Préparer le projet")]
        public static void Setup()
        {
            CreatePanelSettings();
            CreateMainScene();
        }

        private static void CreatePanelSettings()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelSettingsPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
        }

        private static void CreateMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(20, 18, 31, 255);
            camGo.transform.position = new Vector3(0, 0, -10);

            var game = new GameObject("Game");
            var doc = game.AddComponent<UIDocument>();
            doc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            doc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/ChronoTrap/Resources/UI/Game.uxml");
            game.AddComponent<GameController>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ChronoTrap] Scène prête : " + ScenePath);
        }

        [MenuItem("ChronoTrap/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, WindowsBuildPath);

        // Build de développement pour tester sous Linux.
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/ChronoTrap.x86_64");

        private static void Build(BuildTarget target, string path)
        {
            PlayerSettings.productName = "ChronoTrap";
            PlayerSettings.companyName = "ChronoTrap";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
            });
            Debug.Log("[ChronoTrap] Build " + target + " : " + report.summary.result);
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
