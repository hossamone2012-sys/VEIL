using System.IO;
using UnityEditor;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// One-command full project construction: pipeline setup, sprite import/slicing,
    /// animation clips and controllers, prefabs, the complete campaign scenes and
    /// build settings. Menu: VEIL > Build Everything
    /// Batch mode: -executeMethod VEIL.EditorTools.VeilAutoBuild.Run
    /// Run it twice: the first pass enables VEIL_URP (pipeline code compiles), the
    /// second pass builds the URP 2D pipeline assets with the rest of the game.
    /// </summary>
    public static class VeilAutoBuild
    {
        private const string UrpDefine = "VEIL_URP";
        private const string UrpPackageMarker = "com.unity.render-pipelines.universal";

        [MenuItem("VEIL/Build Everything", priority = 0)]
        public static void Run()
        {
            if (!EnsureUrpDefine()) return;

            Debug.Log("VEIL: [1/6] project setup (layers, URP 2D pipeline)...");
            PlayerSettings.companyName = "HOSSAM KHALIL";
            PlayerSettings.productName = "VEIL";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 1;
            QualitySettings.shadowDistance = 60f;
            VeilProjectSetup.ConfigurePhysicsLayers();
            VeilProjectSetup.CreateUrP2DPipeline();

            Debug.Log("VEIL: [2/6] importing and slicing sprites...");
            VeilAssetPipeline.ImportSprites();

            Debug.Log("VEIL: [3/6] building animation clips and controllers...");
            VeilAssetPipeline.BuildAnimations();
            VeilAssetPipeline.CreateProfiles();

            Debug.Log("VEIL: [4/6] building prefabs...");
            VeilPrefabFactory.BuildAll();

            Debug.Log("VEIL: [5/6] building campaign scenes...");
            VeilWorldBuilder.BuildCampaign();

            Debug.Log("VEIL: [6/6] done. Project built successfully.");
            EditorApplication.Exit(0);
        }

        /// <summary>First pass only: enables the VEIL_URP define and recompiles.</summary>
        [MenuItem("VEIL/Setup/Enable URP Define", priority = 2)]
        public static void EnsureUrpDefineMenu() => EnsureUrpDefine();

        private static bool EnsureUrpDefine()
        {
            string manifest = File.ReadAllText("Packages/manifest.json");
            bool urpPackage = manifest.Contains(UrpPackageMarker);
            if (!urpPackage)
            {
                Debug.LogWarning("VEIL: URP package missing from manifest.");
                return true;
            }

            string current = PlayerSettings.GetScriptingDefineSymbols(
                UnityEditor.Build.NamedBuildTarget.Standalone);
            if (current.Contains(UrpDefine)) return true;

            PlayerSettings.SetScriptingDefineSymbols(
                UnityEditor.Build.NamedBuildTarget.Standalone, current + ";" + UrpDefine);
            Debug.Log("VEIL: VEIL_URP define enabled — recompile triggered. Run the build method again.");
            return false;
        }
    }
}
