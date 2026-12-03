using System;

namespace VEIL.Core
{
    /// <summary>Global camera shake requests; decoupled from the camera implementation.</summary>
    public static class CameraRig2DShaker
    {
        public static event Action<float> ShakeRequested;
        public static void Request(float trauma) => ShakeRequested?.Invoke(trauma);
    }
}
