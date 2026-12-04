using UnityEngine;

namespace VEIL.Camera
{
    /// <summary>
    /// Damped follow camera with look-ahead, vertical framing offset, region limits
    /// and trauma-based shake. Orthographic 2D.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class CameraRig2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Transform secondaryTarget;
        [SerializeField] private Vector2 framingOffset = new Vector2(1.6f, 1.2f);
        [SerializeField] private float positionDamping = 0.35f;
        [SerializeField] private float verticalDamping = 0.7f;
        [SerializeField] private float verticalDeadZone = 0.85f;
        [SerializeField] private float maxLookAhead = 2.2f;
        [SerializeField] private float shakeRecovery = 1.4f;

        public Vector2 LimitMin = new Vector2(-1000f, -1000f);
        public Vector2 LimitMax = new Vector2(1000f, 1000f);

        private UnityEngine.Camera _camera;
        private Vector3 _velocity;
        private Vector3 _velocityY;
        private Vector3 _desired;
        private float _trauma;
        private float _frozenTimer;
        private float _impactOffset;
        private float _impactVelocity;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        /// <summary>Optional second follow target (co-op): camera frames the midpoint.</summary>
        public Transform SecondaryTarget
        {
            get => secondaryTarget;
            set => secondaryTarget = value;
        }

        private void OnEnable()
        {
            Core.CameraRig2DShaker.ShakeRequested += AddShake;
            Core.CameraRig2DShaker.ImpactRequested += AddImpact;
        }

        private void OnDisable()
        {
            Core.CameraRig2DShaker.ShakeRequested -= AddShake;
            Core.CameraRig2DShaker.ImpactRequested -= AddImpact;
        }

        private void Awake()
        {
            _camera = GetComponent<UnityEngine.Camera>();
            if (!_camera.orthographic)
            {
                _camera.orthographic = true;
                _camera.orthographicSize = 7.5f;
            }
            if (target != null) SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            Vector3 p = ComputeDesired(target.position);
            transform.position = new Vector3(p.x, p.y, transform.position.z);
        }

        public void AddShake(float trauma)
        {
            if (!Core.VeilSettings.CameraShakeEnabled) return;
            _trauma = Mathf.Clamp01(_trauma + trauma);
        }

        public void Freeze(float seconds) => _frozenTimer = seconds;

        /// <summary>Short vertical framing dip (landing feel) without full-screen shake.</summary>
        private void AddImpact(float strength)
        {
            if (!Core.VeilSettings.CameraShakeEnabled) return;
            _impactVelocity -= strength;
        }

        private Vector3 ComputeDesired(Vector3 targetPos)
        {
            if (secondaryTarget != null)
            {
                targetPos = (targetPos + secondaryTarget.position) * 0.5f;
            }
            float vx = 0f;
            if (target != null && target.TryGetComponent(out Rigidbody2D rb)) vx = rb.linearVelocity.x;
            float lookahead = Mathf.Clamp(vx * 0.25f, -maxLookAhead, maxLookAhead);
            float dir = target.localScale.x >= 0f ? 1f : -1f;
            return new Vector3(targetPos.x + framingOffset.x * dir + lookahead,
                targetPos.y + framingOffset.y, 0f);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_frozenTimer > 0f)
            {
                _frozenTimer -= Time.deltaTime;
                return;
            }
            _desired = ComputeDesired(target.position);
            Vector3 current = transform.position;

            float smoothedX = Mathf.SmoothDamp(current.x, _desired.x, ref _velocity.x, Mathf.Max(0.01f, positionDamping));

            float verticalDelta = _desired.y - current.y;
            float verticalGoal = Mathf.Abs(verticalDelta) > verticalDeadZone
                ? _desired.y - Mathf.Sign(verticalDelta) * verticalDeadZone
                : current.y;
            float smoothedY = Mathf.SmoothDamp(current.y, verticalGoal, ref _velocityY.y, Mathf.Max(0.01f, verticalDamping));

            _impactVelocity += -_impactOffset * 34f * Time.deltaTime;
            _impactVelocity *= Mathf.Clamp01(1f - 9f * Time.deltaTime);
            _impactOffset += _impactVelocity * Time.deltaTime;

            Vector3 smoothed = new Vector3(smoothedX, smoothedY + _impactOffset, 0f);

            if (_trauma > 0f)
            {
                _trauma = Mathf.Max(0f, _trauma - Time.deltaTime * shakeRecovery);
                float shake = _trauma * _trauma;
                smoothed += new Vector3(
                    (Mathf.PerlinNoise(Time.time * 22f, 0f) - 0.5f) * 0.9f * shake,
                    (Mathf.PerlinNoise(0f, Time.time * 22f) - 0.5f) * 0.9f * shake, 0f);
            }

            float halfH = _camera.orthographicSize;
            float halfW = halfH * _camera.aspect;
            smoothed.x = Mathf.Clamp(smoothed.x, LimitMin.x + halfW, LimitMax.x - halfW);
            smoothed.y = Mathf.Clamp(smoothed.y, LimitMin.y + halfH, LimitMax.y - halfH);
            transform.position = new Vector3(smoothed.x, smoothed.y, transform.position.z);
        }
    }
}
