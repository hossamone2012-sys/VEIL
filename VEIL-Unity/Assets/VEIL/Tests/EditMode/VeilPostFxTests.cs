using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VEIL.Tests
{
    /// <summary>
    /// PostFX validation: the seven chapter VolumeProfiles exist with real
    /// (non-null) overrides, each chapter's grading is deliberately distinct,
    /// and every built scene wires its GlobalPostFx volume and camera to the
    /// correct profile.
    /// </summary>
    public class VeilPostFxTests
    {
        private const string Dir = "Assets/VEIL/Materials";

        private static readonly (string scene, string key)[] SceneMap =
        {
            ("Prologue_LastLight", "prologue"),
            ("Ch1_DrownedNave", "nave"),
            ("Ch2_CityThatForgot", "city"),
            ("Ch3_HollowObservatory", "observatory"),
            ("Ch4_MemorySea", "memorysea"),
            ("Ch5_ShatteredKingdom", "kingdom"),
            ("Ch6_HeartOfVeil", "heart"),
            ("Epilogue_WhatRemains", "prologue"),
        };

        private static VolumeProfile Load(string key) =>
            AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Dir}/PostFx_{key}.asset");

        // ---------- Profiles exist with real overrides ----------

        [Test]
        public void AllSevenChapterProfiles_Exist()
        {
            foreach (var key in new[] { "prologue", "nave", "city", "observatory", "memorysea", "kingdom", "heart" })
                Assert.IsNotNull(Load(key), $"PostFx_{key}.asset missing");
        }

        [Test]
        public void EveryProfile_HasBloomVignetteAndColorAdjustments_Overridden()
        {
            foreach (var key in new[] { "prologue", "nave", "city", "observatory", "memorysea", "kingdom", "heart" })
            {
                var profile = Load(key);
                Assert.IsNotNull(profile, $"PostFx_{key}.asset missing");

                var bloom = profile.components.OfType<Bloom>().FirstOrDefault();
                Assert.IsNotNull(bloom, $"{key}: Bloom override missing");
                Assert.IsTrue(bloom.active, $"{key}: Bloom inactive");
                Assert.IsTrue(bloom.intensity.overrideState, $"{key}: Bloom.intensity not overridden");
                Assert.IsTrue(bloom.threshold.overrideState, $"{key}: Bloom.threshold not overridden");

                var vignette = profile.components.OfType<Vignette>().FirstOrDefault();
                Assert.IsNotNull(vignette, $"{key}: Vignette override missing");
                Assert.IsTrue(vignette.intensity.overrideState, $"{key}: Vignette.intensity not overridden");

                var color = profile.components.OfType<ColorAdjustments>().FirstOrDefault();
                Assert.IsNotNull(color, $"{key}: ColorAdjustments override missing");
                Assert.IsTrue(color.contrast.overrideState, $"{key}: contrast not overridden");
                Assert.IsTrue(color.saturation.overrideState, $"{key}: saturation not overridden");

                Assert.IsFalse(profile.components.Any(c => c == null), $"{key}: null component reference");
            }
        }

        [Test]
        public void ChapterGrading_IsDistinctPerRegion()
        {
            var keys = new[] { "prologue", "nave", "city", "observatory", "memorysea", "kingdom", "heart" };
            var bloomIntensities = keys.Select(k => Load(k).components.OfType<Bloom>().First().intensity.value).ToArray();
            var saturations = keys.Select(k => Load(k).components.OfType<ColorAdjustments>().First().saturation.value).ToArray();
            var vignettes = keys.Select(k => Load(k).components.OfType<Vignette>().First().intensity.value).ToArray();

            Assert.AreEqual(bloomIntensities.Length, bloomIntensities.Distinct().Count(),
                "Bloom intensity must differ per chapter");
            Assert.AreEqual(saturations.Length, saturations.Distinct().Count(),
                "Saturation must differ per chapter");
            Assert.AreEqual(vignettes.Length, vignettes.Distinct().Count(),
                "Vignette intensity must differ per chapter");
        }

        [Test]
        public void ChromaticAberration_OnlyWhereJustified()
        {
            Assert.IsNotNull(Load("observatory").components.OfType<ChromaticAberration>().FirstOrDefault(),
                "observatory expects chromatic aberration");
            Assert.IsNotNull(Load("heart").components.OfType<ChromaticAberration>().FirstOrDefault(),
                "heart expects chromatic aberration");
            Assert.IsNull(Load("kingdom").components.OfType<ChromaticAberration>().FirstOrDefault(),
                "kingdom must stay clean of chromatic aberration");
            Assert.IsNull(Load("prologue").components.OfType<ChromaticAberration>().FirstOrDefault(),
                "prologue must stay clean of chromatic aberration");
        }

        [Test]
        public void BloomValues_StayWithinReadableRange()
        {
            foreach (var key in new[] { "prologue", "nave", "city", "observatory", "memorysea", "kingdom", "heart" })
            {
                var bloom = Load(key).components.OfType<Bloom>().First();
                Assert.GreaterOrEqual(bloom.intensity.value, 0.2f, $"{key}: bloom too weak to matter");
                Assert.LessOrEqual(bloom.intensity.value, 1.0f, $"{key}: bloom would wash out silhouettes");
                Assert.GreaterOrEqual(bloom.threshold.value, 0.7f, $"{key}: threshold too low — full-screen haze");
            }
        }

        // ---------- Scene wiring ----------

        [TestCase("Prologue_LastLight", "prologue")]
        [TestCase("Ch1_DrownedNave", "nave")]
        [TestCase("Ch2_CityThatForgot", "city")]
        [TestCase("Ch3_HollowObservatory", "observatory")]
        [TestCase("Ch4_MemorySea", "memorysea")]
        [TestCase("Ch5_ShatteredKingdom", "kingdom")]
        [TestCase("Ch6_HeartOfVeil", "heart")]
        [TestCase("Epilogue_WhatRemains", "prologue")]
        public void Scene_VolumeReferencesCorrectProfile(string sceneName, string key)
        {
            var path = $"Assets/VEIL/Scenes/{sceneName}.unity";
            Assert.IsTrue(File.Exists(path), $"{sceneName}.unity missing");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            var volume = Object.FindFirstObjectByType<Volume>();
            Assert.IsNotNull(volume, $"{sceneName}: GlobalPostFx volume missing");
            Assert.IsTrue(volume.isGlobal, $"{sceneName}: volume must be global");
            Assert.IsNotNull(volume.sharedProfile, $"{sceneName}: volume has no profile assigned");
            Assert.AreEqual(Load(key), volume.sharedProfile, $"{sceneName}: wrong profile assigned");

            var camera = Object.FindFirstObjectByType<UnityEngine.Camera>();
            Assert.IsNotNull(camera, $"{sceneName}: camera missing");
            var data = camera.GetUniversalAdditionalCameraData();
            Assert.IsNotNull(data, $"{sceneName}: UniversalAdditionalCameraData missing");
            Assert.IsTrue(data.renderPostProcessing, $"{sceneName}: camera post-processing disabled");
        }
    }
}
