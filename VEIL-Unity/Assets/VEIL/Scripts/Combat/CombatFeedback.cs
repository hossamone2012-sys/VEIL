using UnityEngine;

namespace VEIL.Combat
{
    /// <summary>
    /// Central combat feedback: hit-stop freezes, impact camera shake and routed
    /// impact VFX/SFX. Static so any Hitbox can raise feedback without wiring.
    /// </summary>
    public static class CombatFeedback
    {
        private static float _hitStopUntilRealtime;
        private static float _savedTimeScale = 1f;

        public static bool InHitStop => Time.realtimeSinceStartup < _hitStopUntilRealtime;

        /// <summary>
        /// Brief global time freeze on heavy impact. Skipped while the game is
        /// paused (timeScale already 0) so pause state is never corrupted.
        /// </summary>
        public static void HitStop(float seconds)
        {
            if (seconds <= 0f || Time.timeScale <= 0f) return;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0.05f;
            _hitStopUntilRealtime = Time.realtimeSinceStartup + seconds;
        }

        /// <summary>Call once per frame from any active scene system.</summary>
        public static void Tick()
        {
            if (!InHitStop) return;
            if (Time.timeScale <= 0f)
            {
                _hitStopUntilRealtime = 0f;
                return;
            }
            if (Time.realtimeSinceStartup >= _hitStopUntilRealtime)
            {
                Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
                _hitStopUntilRealtime = 0f;
            }
        }

        public static void ForceRestore()
        {
            if (_hitStopUntilRealtime > 0f)
            {
                Time.timeScale = _savedTimeScale > 0f ? _savedTimeScale : 1f;
                _hitStopUntilRealtime = 0f;
            }
        }

        /// <summary>Full impact response for a landed hit.</summary>
        public static void PlayImpact(Vector3 position, DamageInfo info, bool heavy)
        {
            Gameplay.VfxPool.Play("vfx_hit", position,
                heavy ? new Color(1f, 0.85f, 0.4f, 1f) : new Color(1f, 0.7f, 0.3f, 0.9f),
                heavy ? 1.1f : 0.8f, heavy ? 10 : 6, heavy ? 20f : 14f);
            Core.CameraRig2DShaker.Request(heavy ? 0.28f : 0.12f);
            Audio.VeilAudioManager.Play(heavy ? "hit" : "attack", position);
            if (heavy) HitStop(0.07f);
        }
    }
}
