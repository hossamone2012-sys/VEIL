using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if VEIL_URP
using UnityEngine.Rendering.Universal;
#endif

namespace VEIL.EditorTools
{
    /// <summary>
    /// One-click project setup: creates the URP 2D pipeline assets (when URP is present),
    /// assigns them to quality/graphics settings and sets physics layers used by VEIL.
    /// Menu: VEIL > Setup
    /// </summary>
    public static class VeilProjectSetup
    {
        [MenuItem("VEIL/Setup/Create URP 2D Pipeline", priority = 0)]
        public static void CreateUrP2DPipeline()
        {
#if VEIL_URP
            string dir = "Assets/VEIL/Settings";
            Directory.CreateDirectory(dir);

            var rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
            rendererData.name = "VEIL_Renderer2D";
            AssetDatabase.CreateAsset(rendererData, $"{dir}/VEIL_Renderer2D.asset");

            var pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            pipeline.name = "VEIL_URP_2D";
            var scriptableData = new SerializedObject(pipeline);
            scriptableData.FindProperty("m_RendererDataList").InsertArrayElementAtIndex(0);
            scriptableData.ApplyModifiedProperties();
            AssetDatabase.CreateAsset(pipeline, $"{dir}/VEIL_URP_2D.asset");
            // Wire renderer reference after both assets exist.
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            AssetDatabase.SaveAssets();
            Debug.Log("VEIL: URP 2D pipeline created and assigned.");
#else
            Debug.LogWarning("VEIL: URP package not detected. Install com.unity.render-pipelines.universal first.");
#endif
        }

        [MenuItem("VEIL/Setup/Configure Physics Layers", priority = 1)]
        public static void ConfigurePhysicsLayers()
        {
            EnsureLayer("Ground");
            EnsureLayer("OneWayPlatform");
            EnsureLayer("Player");
            EnsureLayer("Enemy");
            EnsureLayer("Interactable");
            Debug.Log("VEIL: physics layers configured (Ground, OneWayPlatform, Player, Enemy, Interactable).");
        }

        private static void EnsureLayer(string name)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return;
            }
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                {
                    layers.GetArrayElementAtIndex(i).stringValue = name;
                    tagManager.ApplyModifiedProperties();
                    return;
                }
            }
            Debug.LogWarning($"VEIL: no free layer slot for '{name}'.");
        }
    }
}
