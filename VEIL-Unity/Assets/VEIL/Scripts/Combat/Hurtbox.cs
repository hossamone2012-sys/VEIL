using UnityEngine;

namespace VEIL.Combat
{
    /// <summary>Receives damage. Attached to a child collider of the damageable body.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hurtbox : MonoBehaviour
    {
        [SerializeField] private Health health;

        public Team Team => health != null ? health.Team : Team.Neutral;
        public Health Health => health;

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
        }

        public void Receive(DamageInfo info)
        {
            if (health == null) return;
            health.ApplyDamage(info);
        }
    }
}
