using UnityEngine;

namespace VEIL.Core
{
    /// <summary>
    /// Project-wide quality presets. The platform default baseline is applied at
    /// startup; the settings menu can re-apply a different preset at any time.
    /// </summary>
    public static class VeilQuality
    {
        public static void Apply() => ApplyPreset(
#if UNITY_ANDROID || UNITY_IOS
            VeilQualityPreset.Medium
#else
            VeilQualityPreset.High
#endif
        );

        public static void ApplyPreset(VeilQualityPreset preset)
        {
            switch (preset)
            {
                case VeilQualityPreset.Low:
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.masterTextureLimit = 1;
                    QualitySettings.vSyncCount = 0;
                    break;
                case VeilQualityPreset.Medium:
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadowDistance = 30f;
                    QualitySettings.masterTextureLimit = 0;
                    QualitySettings.vSyncCount = 1;
                    break;
                default:
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.masterTextureLimit = 0;
                    QualitySettings.vSyncCount = 1;
                    break;
            }

            Application.targetFrameRate = 60;
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
