using UnityEngine;

namespace VEIL.World
{
    /// <summary>
    /// Lightweight secondary motion for decorative props (hanging roots,
    /// chains, foliage): sway driven by the global VeilWind director.
    /// No rigidbody, no per-frame allocations, paused while off-screen.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class WindSway : MonoBehaviour
    {
        [SerializeField] private float amplitudeDegrees = 4f;
        [SerializeField] private float frequency = 0.9f;
        [SerializeField] private float verticalBob = 0.04f;
        [SerializeField] private float id;

        private SpriteRenderer _renderer;
        private float _phase;
        private float _baseRotation;
        private Vector3 _basePosition;
        private bool _captured;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (id == 0f) id = GetInstanceID() * 0.001f;
            _phase = VeilWind.Instance != null ? VeilWind.Instance.SamplePhase(id) : id;
        }

        private void Update()
        {
            if (_renderer == null || !_renderer.isVisible) return;
            if (VeilWind.Instance == null) return;
            if (!_captured)
            {
                _baseRotation = transform.localEulerAngles.z;
                _basePosition = transform.localPosition;
                _captured = true;
            }

            float intensity = VeilWind.Instance.CurrentIntensity();
            float time = Time.time * frequency + _phase;
            float sway = Mathf.Sin(time) * amplitudeDegrees * intensity * VeilWind.Instance.Direction;
            transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotation + sway);
            Vector3 pos = _basePosition;
            pos.y -= Mathf.Abs(Mathf.Sin(time)) * verticalBob * intensity;
            transform.localPosition = pos;
        }
    }
}
