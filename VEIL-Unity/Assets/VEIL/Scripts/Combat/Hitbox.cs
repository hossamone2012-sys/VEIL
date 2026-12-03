using UnityEngine;

namespace VEIL.Combat
{
    /// <summary>Deals damage on contact. Enable during attack windows only.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private Vector2 knockback = new Vector2(4f, 2f);
        [SerializeField] private Team team = Team.Player;
        [SerializeField] private bool damageOncePerActivation = true;

        public bool Active { get; private set; }
        public int Damage { get => damage; set => damage = Mathf.Max(0, value); }
        public Vector2 Knockback { get => knockback; set => knockback = value; }
        public Team Team { get => team; set => team = value; }
        public DamageType DamageType { get; set; } = DamageType.Physical;

        /// <summary>Raised once per landed hit with the resolved damage event.</summary>
        public event System.Action<DamageInfo, Hurtbox> HitLanded;

        private readonly System.Collections.Generic.HashSet<Collider2D> _alreadyHit = new();
        private Collider2D _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            SetActiveImmediate(false);
        }

        public void Activate(float seconds)
        {
            _alreadyHit.Clear();
            Active = true;
            _collider.enabled = true;
            if (seconds > 0f) StartCoroutine(DeactivateAfter(seconds));
        }

        public void Deactivate()
        {
            Active = false;
            if (_collider != null) _collider.enabled = false;
        }

        public void SetActiveImmediate(bool value)
        {
            Active = value;
            if (_collider != null) _collider.enabled = value;
        }

        private System.Collections.IEnumerator DeactivateAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            Deactivate();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!Active) return;
            if (damageOncePerActivation && _alreadyHit.Contains(other)) return;
            var hurtbox = other.GetComponent<Hurtbox>();
            if (hurtbox == null || hurtbox.Team == team) return;
            var ownerBody = GetComponentInParent<Rigidbody2D>();
            float dir = ownerBody != null && ownerBody.position.x > hurtbox.transform.position.x ? -1f : 1f;
            var info = new DamageInfo(damage, new Vector2(knockback.x * dir, knockback.y),
                transform.position, team, ownerBody != null ? ownerBody.GetInstanceID() : 0, DamageType);
            hurtbox.Receive(info);
            _alreadyHit.Add(other);
            HitLanded?.Invoke(info, hurtbox);
        }
    }
}
