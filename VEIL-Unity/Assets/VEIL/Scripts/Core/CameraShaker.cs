using System;

namespace VEIL.Core
{
    /// <summary>Global camera shake requests; decoupled from the camera implementation.
    /// Honors the accessibility camera-shake toggle.</summary>
    public static class CameraRig2DShaker
    {
        public static event Action<float> ShakeRequested;
        public static void Request(float trauma)
        {
            if (!Core.VeilSettings.CameraShakeEnabled) return;
            ShakeRequested?.Invoke(trauma);
        }
    }
}
