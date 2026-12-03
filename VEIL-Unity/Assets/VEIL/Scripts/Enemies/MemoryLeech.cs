using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Memory Leech: swift drifting feeder. Homes in, drains on contact and heals itself.</summary>
    [RequireComponent(typeof(Hitbox))]
    public class MemoryLeech : EnemyBrain
    {
        [SerializeField] private float driftSpeed = 3.4f;
        [SerializeField] private float lungeSpeed = 8.5f;
        [SerializeField] private Hitbox drainHitbox;

        private bool _latched;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = driftSpeed;
            chaseSpeed = lungeSpeed;
            detectRadius = 10f;
            attackRange = 1.2f;
            attackCooldown = 1.2f;
            Body.gravityScale = 0f;
            Body.drag = 0.5f;
            if (drainHitbox == null) drainHitbox = GetComponent<Hitbox>();
            drainHitbox.Team = Combat.Team.Enemy;
            drainHitbox.Damage = 1;
            drainHitbox.Deactivate();
        }

        protected override void DoPatrol(float dt)
        {
            Body.linearVelocity = Vector2.Lerp(Body.linearVelocity,
                new Vector2(Mathf.Sin(Time.time * 0.7f) * driftSpeed, Mathf.Cos(Time.time * 0.9f) * driftSpeed * 0.6f),
                dt * 2f);
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            Body.linearVelocity = Vector2.Lerp(Body.linearVelocity,
                ((Vector2)(Player.position - transform.position)).normalized * lungeSpeed, dt * 3f);
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _latched = false;
        }

        protected override void DoAttack(float dt)
        {
            if (!_latched && StateTimer >= attackStartup * 0.4f)
            {
                _latched = true;
                drainHitbox.Knockback = new Vector2(-2f, 2f);
                drainHitbox.Activate(0.35f);
                if (HealthComponent != null && HealthComponent.Current < HealthComponent.MaxHealth)
                    HealthComponent.RestoreFull();
            }
            if (StateTimer >= attackStartup + 0.4f)
            {
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
