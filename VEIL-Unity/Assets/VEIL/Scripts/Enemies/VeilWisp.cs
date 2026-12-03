using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Veil Wisp: floating memory-remnant. Sinusoidal patrol, ranged pulse attack.</summary>
    [RequireComponent(typeof(Hitbox))]
    public class VeilWisp : EnemyBrain
    {
        [SerializeField] private float floatAmplitude = 0.6f;
        [SerializeField] private float floatFrequency = 1.6f;
        [SerializeField] private float pulseRange = 5.5f;
        [SerializeField] private Hitbox pulseHitbox;

        private Vector3 _origin;
        private float _seed;

        protected override void Awake()
        {
            base.Awake();
            _origin = transform.position;
            _seed = Random.value * 10f;
            patrolSpeed = 1.2f;
            chaseSpeed = 3.2f;
            detectRadius = 8f;
            attackRange = pulseRange;
            if (pulseHitbox == null) pulseHitbox = GetComponent<Hitbox>();
            pulseHitbox.Team = Combat.Team.Enemy;
            pulseHitbox.Deactivate();
        }

        protected override void DoPatrol(float dt)
        {
            Body.linearVelocity = new Vector2(Facing * patrolSpeed,
                Mathf.Sin(Time.time * floatFrequency + _seed) * floatAmplitude * 2f);
            if (Mathf.Abs(transform.position.x - _origin.x) > 4f) Face((int)Mathf.Sign(_origin.x - transform.position.x));
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            Vector2 to = (Player.position - transform.position).normalized;
            Body.linearVelocity = to * chaseSpeed;
            Face(to.x >= 0f ? 1 : -1);
        }

        protected override void DoAttack(float dt)
        {
            // Ranged pulse: brief damage window toward the player at the end of startup.
            if (!pulseHitbox.Active && StateTimer >= attackStartup && StateTimer < attackStartup + 0.2f)
            {
                if (Player != null) Face(Player.position.x >= transform.position.x ? 1 : -1);
                pulseHitbox.Knockback = new Vector2(4f, 2f);
                pulseHitbox.Activate(0.2f);
            }
            if (StateTimer >= attackStartup + 0.4f)
            {
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
