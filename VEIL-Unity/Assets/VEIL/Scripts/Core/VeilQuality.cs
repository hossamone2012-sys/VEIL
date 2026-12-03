using UnityEngine;

namespace VEIL.Core
{
    /// <summary>Project-wide quality baseline applied once at startup.</summary>
    public static class VeilQuality
    {
        private static bool _applied;

        public static void Apply()
        {
            if (_applied) return;
            _applied = true;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

#if UNITY_ANDROID || UNITY_IOS
            QualitySettings.antiAliasing = 2;
#else
            QualitySettings.antiAliasing = 4;
#endif
            QualitySettings.shadowDistance = 60f;
            QualitySettings.masterTextureLimit = 0;

            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;

            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
