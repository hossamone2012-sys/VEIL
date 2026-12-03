using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Light2D;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Visual expansion integration: installs the Light2D renderer feature
    /// (MIT, com.sss13594.light2d) onto the project's URP 2D renderer so scenes
    /// get GPU dynamic lighting with colored transmission and ambient bounce.
    /// </summary>
    public static class VeilVisualExpansion
    {
        private const string RendererPath = "Assets/VEIL/Settings/VEIL_Renderer2D.asset";

        public static void EnsureLight2DFeature()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (rendererData == null)
            {
                Debug.LogWarning("VEIL visual: renderer asset missing — Light2D feature not installed.");
                return;
            }

            foreach (var existing in rendererData.rendererFeatures)
            {
                if (existing is Light2DUniversalRendererFeature) return;
            }

            var feature = ScriptableObject.CreateInstance<Light2DUniversalRendererFeature>();
            feature.name = "VEIL_Light2D";
            AssetDatabase.AddObjectToAsset(feature, rendererData);

            var so = new SerializedObject(rendererData);
            var features = so.FindProperty("m_RendererFeatures");
            features.InsertArrayElementAtIndex(features.arraySize);
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            var map = so.FindProperty("m_RendererFeaturesMap");
            if (map != null)
            {
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = feature.GetInstanceID();
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
            Debug.Log("VEIL visual: Light2D renderer feature installed.");
        }
    }
}
