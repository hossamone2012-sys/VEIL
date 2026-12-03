using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Authors the seven chapter VolumeProfiles with distinct, deliberate
    /// grading. Components are registered as profile sub-assets (plain C#
    /// objects added to VolumeProfile.components serialize as null references,
    /// which is how the first generation of profiles ended up empty). Profiles
    /// are updated in place so their GUIDs stay stable across rebuilds.
    /// Epilogue shares the prologue profile by design (visual bookend).
    /// </summary>
    public static class VeilPostFxBuilder
    {
        private const string Dir = "Assets/VEIL/Materials";

        public static readonly string[] ChapterKeys =
        {
            "prologue", "nave", "city", "observatory", "memorysea", "kingdom", "heart"
        };

        private class Grade
        {
            public float bloomThreshold, bloomIntensity, bloomScatter, bloomClamp;
            public float vignetteIntensity, vignetteSmoothness;
            public float postExposure, contrast, hueShift, saturation;
            public float chromaticAberration;
        }

        private static readonly Dictionary<string, Grade> Grades = new Dictionary<string, Grade>
        {
            // Deep blue-black shadows, muted cyan, restrained amber-source glow.
            ["prologue"] = new Grade
            {
                bloomThreshold = 0.85f, bloomIntensity = 0.35f, bloomScatter = 0.50f, bloomClamp = 4f,
                vignetteIntensity = 0.28f, vignetteSmoothness = 0.55f,
                postExposure = 0.05f, contrast = 10f, hueShift = 0f, saturation = -8f,
                chromaticAberration = 0f
            },
            // Deep underwater blue, cyan reflections, cold shadows.
            ["nave"] = new Grade
            {
                bloomThreshold = 0.80f, bloomIntensity = 0.48f, bloomScatter = 0.55f, bloomClamp = 5f,
                vignetteIntensity = 0.32f, vignetteSmoothness = 0.50f,
                postExposure = 0f, contrast = 14f, hueShift = 5f, saturation = -12f,
                chromaticAberration = 0f
            },
            // Blue-black ruins, teal fog, muted world, amber memory highlights.
            ["city"] = new Grade
            {
                bloomThreshold = 0.85f, bloomIntensity = 0.45f, bloomScatter = 0.50f, bloomClamp = 5f,
                vignetteIntensity = 0.34f, vignetteSmoothness = 0.52f,
                postExposure = 0f, contrast = 12f, hueShift = 8f, saturation = -14f,
                chromaticAberration = 0f
            },
            // Deep indigo, cold celestial light, subtle cinematic vignette.
            ["observatory"] = new Grade
            {
                bloomThreshold = 0.82f, bloomIntensity = 0.52f, bloomScatter = 0.55f, bloomClamp = 5f,
                vignetteIntensity = 0.36f, vignetteSmoothness = 0.55f,
                postExposure = -0.05f, contrast = 15f, hueShift = 12f, saturation = -10f,
                chromaticAberration = 0.25f
            },
            // Ethereal memory highlights, soft glow, controlled saturation.
            ["memorysea"] = new Grade
            {
                bloomThreshold = 0.78f, bloomIntensity = 0.60f, bloomScatter = 0.60f, bloomClamp = 6f,
                vignetteIntensity = 0.26f, vignetteSmoothness = 0.60f,
                postExposure = 0.05f, contrast = 8f, hueShift = 4f, saturation = -6f,
                chromaticAberration = 0f
            },
            // Dark desaturated kingdom, strong contrast, muted amber.
            ["kingdom"] = new Grade
            {
                bloomThreshold = 0.92f, bloomIntensity = 0.40f, bloomScatter = 0.45f, bloomClamp = 4f,
                vignetteIntensity = 0.38f, vignetteSmoothness = 0.45f,
                postExposure = -0.10f, contrast = 20f, hueShift = 0f, saturation = -22f,
                chromaticAberration = 0f
            },
            // Rich cyan/teal core, deep shadows, strongest selective glow.
            ["heart"] = new Grade
            {
                bloomThreshold = 0.80f, bloomIntensity = 0.65f, bloomScatter = 0.65f, bloomClamp = 7f,
                vignetteIntensity = 0.33f, vignetteSmoothness = 0.55f,
                postExposure = 0.10f, contrast = 14f, hueShift = 6f, saturation = 2f,
                chromaticAberration = 0.35f
            },
        };

        /// <summary>Ensures all seven chapter profiles exist with full overrides.</summary>
        public static void EnsureAllProfiles()
        {
            foreach (var key in ChapterKeys) EnsureProfile(key);
            AssetDatabase.SaveAssets();
        }

        public static VolumeProfile EnsureProfile(string key)
        {
            if (!Grades.TryGetValue(key, out var grade))
                grade = Grades["prologue"];

            if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
            var path = $"{Dir}/PostFx_{key}.asset";

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            profile.components.RemoveAll(c => c == null);

            ReplaceComponent<Bloom>(profile, c =>
            {
                Set(c.threshold, grade.bloomThreshold);
                Set(c.intensity, grade.bloomIntensity);
                Set(c.scatter, grade.bloomScatter);
                Set(c.clamp, grade.bloomClamp);
                c.highQualityFiltering.overrideState = true;
                c.highQualityFiltering.value = false;
                c.maxIterations.overrideState = true;
                c.maxIterations.value = 2;
            });

            ReplaceComponent<Vignette>(profile, c =>
            {
                Set(c.intensity, grade.vignetteIntensity);
                Set(c.smoothness, grade.vignetteSmoothness);
                c.rounded.overrideState = true;
                c.rounded.value = true;
            });

            ReplaceComponent<ColorAdjustments>(profile, c =>
            {
                Set(c.postExposure, grade.postExposure);
                Set(c.contrast, grade.contrast);
                Set(c.hueShift, grade.hueShift);
                Set(c.saturation, grade.saturation);
            });

            if (grade.chromaticAberration > 0f)
                ReplaceComponent<ChromaticAberration>(profile, c =>
                    Set(c.intensity, grade.chromaticAberration));
            else
                RemoveComponent<ChromaticAberration>(profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>Repairs scene wiring: GlobalPostFx volume profile + camera post-processing.</summary>
        public static void RepairSceneWiring()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled) continue;
                var sceneName = Path.GetFileNameWithoutExtension(scene.path);
                if (!SceneToKey.TryGetValue(sceneName, out var key)) continue;

                var opened = EditorSceneManager.OpenScene(scene.path, OpenSceneMode.Single);
                var volume = Object.FindFirstObjectByType<Volume>();
                if (volume == null)
                {
                    var go = new GameObject("GlobalPostFx", typeof(Volume));
                    volume = go.GetComponent<Volume>();
                }
                volume.isGlobal = true;
                volume.blendDistance = 0f;
                volume.weight = 1f;
                var profile = EnsureProfile(key);
                if (volume.sharedProfile != profile)
                {
                    volume.sharedProfile = profile;
                    EditorUtility.SetDirty(volume);
                }

                foreach (var cam in Object.FindObjectsByType<UnityEngine.Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var data = cam.GetUniversalAdditionalCameraData();
                    if (data != null && !data.renderPostProcessing)
                    {
                        data.renderPostProcessing = true;
                        EditorUtility.SetDirty(cam);
                    }
                }

                EditorSceneManager.SaveScene(opened, scene.path);
            }
            AssetDatabase.SaveAssets();
        }

        private static readonly Dictionary<string, string> SceneToKey =
            new Dictionary<string, string>
            {
                ["Prologue_LastLight"] = "prologue",
                ["Ch1_DrownedNave"] = "nave",
                ["Ch2_CityThatForgot"] = "city",
                ["Ch3_HollowObservatory"] = "observatory",
                ["Ch4_MemorySea"] = "memorysea",
                ["Ch5_ShatteredKingdom"] = "kingdom",
                ["Ch6_HeartOfVeil"] = "heart",
                ["Epilogue_WhatRemains"] = "prologue",
            };

        private static void ReplaceComponent<T>(VolumeProfile profile,
            System.Action<T> configure) where T : VolumeComponent
        {
            RemoveComponent<T>(profile);
            var component = ScriptableObject.CreateInstance<T>();
            component.name = typeof(T).Name;
            component.active = true;
            configure(component);
            profile.components.Add(component);
            AssetDatabase.AddObjectToAsset(component, profile);
            component.hideFlags = HideFlags.HideInHierarchy;
        }

        private static void RemoveComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            for (int i = profile.components.Count - 1; i >= 0; i--)
            {
                if (profile.components[i] is T existing)
                {
                    profile.components.RemoveAt(i);
                    AssetDatabase.RemoveObjectFromAsset(existing);
                    Object.DestroyImmediate(existing, true);
                }
            }
        }

        private static void Set(ClampedFloatParameter param, float value)
        {
            param.overrideState = true;
            param.value = value;
        }

        private static void Set(FloatParameter param, float value)
        {
            param.overrideState = true;
            param.value = value;
        }

        private static void Set(IntParameter param, int value)
        {
            param.overrideState = true;
            param.value = value;
        }
    }
}
