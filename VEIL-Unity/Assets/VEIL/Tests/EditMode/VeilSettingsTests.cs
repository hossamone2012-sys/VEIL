using NUnit.Framework;
using UnityEngine;
using VEIL.Core;

namespace VEIL.Tests
{
    public class VeilSettingsTests
    {
        [SetUp]
        public void SetUp() => VeilSettings.ResetForTests();

        [TearDown]
        public void TearDown() => VeilSettings.ResetForTests();

        [Test]
        public void Defaults_AreSane()
        {
            Assert.That(VeilSettings.MasterVolume, Is.EqualTo(1f));
            Assert.That(VeilSettings.MusicVolume, Is.EqualTo(1f));
            Assert.That(VeilSettings.SfxVolume, Is.EqualTo(1f));
            Assert.That(VeilSettings.CameraShakeEnabled, Is.True);
            Assert.That(VeilSettings.Fullscreen, Is.True);
            Assert.That(VeilSettings.Quality, Is.EqualTo(VeilQualityPreset.High).Or.EqualTo(VeilQualityPreset.Medium));
        }

        [Test]
        public void VolumeChanges_AreClamped()
        {
            VeilSettings.SetSfxVolume(2f);
            Assert.That(VeilSettings.SfxVolume, Is.EqualTo(1f));
            VeilSettings.SetMasterVolume(-1f);
            Assert.That(VeilSettings.MasterVolume, Is.EqualTo(0f));
        }

        [Test]
        public void Settings_PersistAcrossReload()
        {
            VeilSettings.SetSfxVolume(0.4f);
            VeilSettings.SetQuality(VeilQualityPreset.Low);
            VeilSettings.SetCameraShakeEnabled(false);
            VeilSettings.ForgetLoadedStateForTests();
            VeilSettings.EnsureLoaded();
            Assert.That(VeilSettings.SfxVolume, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(VeilSettings.Quality, Is.EqualTo(VeilQualityPreset.Low));
            Assert.That(VeilSettings.CameraShakeEnabled, Is.False);
        }

        [Test]
        public void QualityPresets_ChangeEngineState()
        {
            VeilQuality.ApplyPreset(VeilQualityPreset.Low);
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(0));
            Assert.That(QualitySettings.shadowDistance, Is.EqualTo(0f));

            VeilQuality.ApplyPreset(VeilQualityPreset.High);
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(4));
            Assert.That(QualitySettings.shadowDistance, Is.EqualTo(60f));
            Assert.That(Application.targetFrameRate, Is.EqualTo(60));
        }

        [Test]
        public void Apply_DoesNotThrow_AndReachesAudioListener()
        {
            var go = new GameObject("TestListener", typeof(AudioListener));
            try
            {
                VeilSettings.SetMasterVolume(0.6f);
                Assert.That(AudioListener.volume, Is.EqualTo(0.6f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
