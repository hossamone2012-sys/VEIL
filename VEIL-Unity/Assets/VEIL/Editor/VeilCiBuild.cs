using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// CI entry points for GitHub Actions (GameCI unity-builder with buildMethod).
    /// The repository ships no ProjectSettings.asset, scenes or Library: the game is
    /// generated inside the editor. Prepare() enables the URP define (needs a fresh
    /// compile in a separate process), Construct() builds all content, and the
    /// Build*() methods run BuildPipeline with fully deterministic output paths.
    /// Every method always exits the editor explicitly.
    /// </summary>
    public static class VeilCiBuild
    {
        private const string UrpDefine = "VEIL_URP";
        private const string UrpPackageMarker = "com.unity.render-pipelines.universal";

        public static void Prepare()
        {
            EnableUrpDefineForAllTargets();
            Debug.Log("VEIL CI: Prepare complete (URP define written to ProjectSettings).");
            EditorApplication.Exit(0);
        }

        public static void Construct()
        {
            RequireUrpDefine(NamedBuildTarget.Standalone);
            PlayerSettings.companyName = "HOSSAM KHALIL";
            PlayerSettings.productName = "VEIL";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 1;
            QualitySettings.shadowDistance = 60f;
            VeilProjectSetup.ConfigurePhysicsLayers();
            VeilProjectSetup.CreateUrP2DPipeline();
            VeilVisualExpansion.EnsureLight2DFeature();
            Debug.Log("VEIL CI: importing and slicing sprites...");
            VeilAssetPipeline.ImportSprites();
            Debug.Log("VEIL CI: configuring audio import settings...");
            VeilAssetPipeline.ImportAudioSettings();
            Debug.Log("VEIL CI: building animation clips and controllers...");
            VeilAssetPipeline.BuildAnimations();
            VeilAssetPipeline.CreateProfiles();
            Debug.Log("VEIL CI: building prefabs...");
            VeilPrefabFactory.BuildAll();
            Debug.Log("VEIL CI: building campaign scenes...");
            VeilWorldBuilder.BuildCampaign();
            AssetDatabase.SaveAssets();
            Debug.Log("VEIL CI: construction complete.");
            EditorApplication.Exit(0);
        }

        public static void BuildStandaloneWindows64()
        {
            BuildPlayer(BuildTarget.StandaloneWindows64, "StandaloneWindows64", "VEIL.exe");
        }

        public static void BuildAndroid()
        {
            BuildPlayer(BuildTarget.Android, "Android", "VEIL.apk");
        }

        public static void BuildStandaloneLinux64()
        {
            BuildPlayer(BuildTarget.StandaloneLinux64, "StandaloneLinux64", "VEIL.x86_64");
        }

        private static void BuildPlayer(BuildTarget target, string folder, string fileName)
        {
            RequireUrpDefine(NamedBuildTarget.Standalone);
            if (target == BuildTarget.Android)
                RequireUrpDefine(NamedBuildTarget.Android);

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("VEIL CI: no enabled scenes in EditorBuildSettings — Construct step did not run.");
                EditorApplication.Exit(1);
            }

            var outputPath = Path.Combine(projectRoot, "build", folder, fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            Debug.Log($"VEIL CI: building {target} ({scenes.Length} scenes) -> {outputPath}");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            });

            var succeeded = report.summary.result == BuildResult.Succeeded && File.Exists(outputPath);
            Debug.Log(succeeded
                ? $"VEIL CI: build succeeded ({report.summary.totalSize} bytes) -> {outputPath}"
                : $"VEIL CI: build failed ({report.summary.result}, {report.summary.totalErrors} errors)");
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        private static void EnableUrpDefineForAllTargets()
        {
            var manifestPath = Path.Combine(Application.dataPath, "..", "Packages", "manifest.json");
            if (!File.Exists(manifestPath) ||
                !File.ReadAllText(manifestPath).Contains(UrpPackageMarker))
            {
                Debug.LogWarning("VEIL CI: URP package missing from manifest — define not set.");
                return;
            }

            foreach (var group in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android })
            {
                var current = PlayerSettings.GetScriptingDefineSymbols(group);
                if (current.Contains(UrpDefine)) continue;
                PlayerSettings.SetScriptingDefineSymbols(
                    group, string.IsNullOrEmpty(current) ? UrpDefine : current + ";" + UrpDefine);
                Debug.Log($"VEIL CI: {UrpDefine} enabled for {group.TargetName}.");
            }
        }

        private static void RequireUrpDefine(NamedBuildTarget group)
        {
            if (PlayerSettings.GetScriptingDefineSymbols(group).Contains(UrpDefine)) return;
            Debug.LogError($"VEIL CI: {UrpDefine} missing for {group.TargetName} — Prepare step did not run.");
            EditorApplication.Exit(1);
        }
    }
}
