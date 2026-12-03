using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Kinematic platform the player controller carries on (velocity-based carry).</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector2 offset = new Vector2(6f, 0f);
        [SerializeField] private float period = 4f;

        private Rigidbody2D _body;
        private Vector2 _start;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _start = transform.position;
        }

        private void FixedUpdate()
        {
            float t = (Mathf.Sin((Time.time / Mathf.Max(0.1f, period)) * Mathf.PI * 2f) + 1f) * 0.5f;
            Vector2 target = _start + offset * t;
            _body.linearVelocity = (target - (Vector2)transform.position) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            _body.position = target;
        }
    }
}
