using System.IO;
using ChronoTrap.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChronoTrap.EditorTools
{
    /// <summary>
    /// Outils éditeur utilisables depuis le menu ou en ligne de commande (-batchmode -executeMethod) :
    ///  - ChronoTrap.EditorTools.ProjectTools.CreateMainScene
    ///  - ChronoTrap.EditorTools.ProjectTools.BuildWindows
    /// </summary>
    public static class ProjectTools
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string WindowsBuildPath = "Builds/Windows/ChronoTrap.exe";

        [MenuItem("ChronoTrap/Créer la scène principale")]
        public static void CreateMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("Game").AddComponent<GameRunner>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[ChronoTrap] Scène créée : " + ScenePath);
        }

        [MenuItem("ChronoTrap/Build Windows")]
        public static void BuildWindows()
        {
            PlayerSettings.productName = "ChronoTrap";
            PlayerSettings.companyName = "ChronoTrap";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[ChronoTrap] Build Windows : " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " Mo)");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
