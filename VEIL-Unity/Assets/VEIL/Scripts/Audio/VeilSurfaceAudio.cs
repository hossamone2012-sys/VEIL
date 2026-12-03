using UnityEngine;

namespace VEIL.Audio
{
    /// <summary>
    /// Distance-accumulated footstep playback for a grounded character. Chooses the
    /// surface profile from the region key and plays no-repeat 3-variant steps.
    /// Footsteps never trigger while airborne.
    /// </summary>
    public class VeilSurfaceAudio : MonoBehaviour
    {
        [SerializeField] private float stepDistance = 1.6f;
        [SerializeField] private float sprintMultiplier = 0.72f;

        private static readonly System.Collections.Generic.Dictionary<string, string> RegionSurface =
            new System.Collections.Generic.Dictionary<string, string>
            {
                { "prologue", "step_stone" },
                { "nave", "step_wet" },
                { "city", "step_stone" },
                { "observatory", "step_metal" },
                { "memorysea", "step_wet" },
                { "kingdom", "step_stone" },
                { "heart", "step_wet" },
            };

        private string _currentSurface = "step_stone";
        private float _accumulated;
        private bool _wasGrounded;
        private bool _sprinting;
        private Vector3 _lastPosition;

        /// <summary>Call from the owner every frame with grounded state.</summary>
        public void Tick(bool grounded, bool sprinting, string regionKey)
        {
            if (!string.IsNullOrEmpty(regionKey) &&
                RegionSurface.TryGetValue(regionKey, out string surface) &&
                surface != _currentSurface)
            {
                _currentSurface = surface;
                _accumulated = 0f;
            }
            _sprinting = sprinting;

            Vector3 pos = transform.position;
            float moved = grounded && _wasGrounded ? Vector2.Distance(new Vector2(pos.x, pos.y), new Vector2(_lastPosition.x, _lastPosition.y)) : 0f;
            _lastPosition = pos;

            if (!grounded)
            {
                _wasGrounded = false;
                _accumulated = 0f;
                return;
            }

            if (!_wasGrounded)
            {
                _wasGrounded = true;
                _accumulated = 0f;
                return;
            }

            float threshold = stepDistance * (_sprinting ? sprintMultiplier : 1f);
            _accumulated += moved;
            if (_accumulated >= threshold)
            {
                _accumulated = 0f;
                Play(_currentSurface, pos);
            }
        }

        /// <summary>Public so cutscenes or forced steps can trigger a footstep.</summary>
        public void Play(string surfaceId, Vector3 position)
        {
            if (VeilAudioManager.Instance != null && VeilAudioManager.Instance.HasEvent(surfaceId))
                VeilAudioManager.PlayVariant(surfaceId, position);
            else
                VeilSfx.PlayGlobal("footstep");
        }
    }
}
