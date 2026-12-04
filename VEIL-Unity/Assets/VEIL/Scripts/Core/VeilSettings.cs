using System;
using UnityEngine;

namespace VEIL.Core
{
    public enum VeilQualityPreset
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Persisted player settings: quality preset, audio channels, fullscreen and
    /// camera shake. Stored in PlayerPrefs under a versioned prefix and applied
    /// through VeilQuality, AudioListener and SettingsChanged subscribers
    /// (RegionAmbience music/ambience beds, VeilSfx one-shots, camera shake gate).
    /// </summary>
    public static class VeilSettings
    {
        private const string Prefix = "veil.settings.v1.";

        public static VeilQualityPreset Quality { get; private set; } = DefaultQuality;
        public static float MasterVolume { get; private set; } = 1f;
        public static float MusicVolume { get; private set; } = 1f;
        public static float SfxVolume { get; private set; } = 1f;
        public static bool Fullscreen { get; private set; } = true;
        public static bool CameraShakeEnabled { get; private set; } = true;
        public static float TouchOpacity { get; private set; } = 0.8f;
        public static float TouchScale { get; private set; } = 1f;

        /// <summary>Raised after any setting changes and is applied.</summary>
        public static event Action SettingsChanged;

        private static bool _loaded;

        private static VeilQualityPreset DefaultQuality =>
#if UNITY_ANDROID || UNITY_IOS
            VeilQualityPreset.Medium;
#else
            VeilQualityPreset.High;
#endif

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            Quality = ReadQuality();
            MasterVolume = PlayerPrefs.GetFloat(Prefix + "master", 1f);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "music", 1f);
            SfxVolume = PlayerPrefs.GetFloat(Prefix + "sfx", 1f);
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", 1) == 1;
            CameraShakeEnabled = PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            TouchOpacity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "touchOpacity", 0.8f), 0.25f, 1f);
            TouchScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "touchScale", 1f), 0.7f, 1.6f);
        }

        public static void SetQuality(VeilQualityPreset value)
        {
            Quality = value;
            SaveAndApply();
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            SaveAndApply();
        }

        public static void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            SaveAndApply();
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            SaveAndApply();
        }

        public static void SetFullscreen(bool value)
        {
            Fullscreen = value;
            SaveAndApply();
        }

        public static void SetCameraShakeEnabled(bool value)
        {
            CameraShakeEnabled = value;
            SaveAndApply();
        }

        public static void SetTouchOpacity(float value)
        {
            TouchOpacity = Mathf.Clamp(value, 0.25f, 1f);
            SaveAndApply();
        }

        public static void SetTouchScale(float value)
        {
            TouchScale = Mathf.Clamp(value, 0.7f, 1.6f);
            SaveAndApply();
        }

        /// <summary>Applies current settings to the engine. Idempotent, safe to call repeatedly.</summary>
        public static void Apply()
        {
            EnsureLoaded();
            VeilQuality.ApplyPreset(Quality);
            AudioListener.volume = MasterVolume;
            try
            {
                if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"VeilSettings: fullscreen apply skipped ({e.Message})");
            }
        }

        private static void SaveAndApply()
        {
            PlayerPrefs.SetInt(Prefix + "quality", (int)Quality);
            PlayerPrefs.SetFloat(Prefix + "master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "sfx", SfxVolume);
            PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "shake", CameraShakeEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "touchOpacity", TouchOpacity);
            PlayerPrefs.SetFloat(Prefix + "touchScale", TouchScale);
            PlayerPrefs.Save();
            Apply();
            SettingsChanged?.Invoke();
        }

        private static VeilQualityPreset ReadQuality()
        {
            int stored = PlayerPrefs.GetInt(Prefix + "quality", (int)DefaultQuality);
            return stored >= 0 && stored <= (int)VeilQualityPreset.High
                ? (VeilQualityPreset)stored
                : DefaultQuality;
        }

#if UNITY_INCLUDE_TESTS
        /// <summary>Test hook: forget persisted values and reset to defaults.</summary>
        public static void ResetForTests()
        {
            PlayerPrefs.DeleteKey(Prefix + "quality");
            PlayerPrefs.DeleteKey(Prefix + "master");
            PlayerPrefs.DeleteKey(Prefix + "music");
            PlayerPrefs.DeleteKey(Prefix + "sfx");
            PlayerPrefs.DeleteKey(Prefix + "fullscreen");
            PlayerPrefs.DeleteKey(Prefix + "shake");
            Quality = DefaultQuality;
            MasterVolume = 1f;
            MusicVolume = 1f;
            SfxVolume = 1f;
            Fullscreen = true;
            CameraShakeEnabled = true;
            _loaded = false;
        }

        /// <summary>Test hook: simulate process restart (drops static cache, keeps PlayerPrefs).</summary>
        public static void ForgetLoadedStateForTests()
        {
            _loaded = false;
        }
#endif
    }
}
