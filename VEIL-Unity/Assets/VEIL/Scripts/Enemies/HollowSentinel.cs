using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Hollow Sentinel: hovering guardian. Telegraphs a vertical slam dive.</summary>
    [RequireComponent(typeof(Hitbox))]
    public class HollowSentinel : EnemyBrain
    {
        [SerializeField] private float hoverAmplitude = 0.8f;
        [SerializeField] private float diveSpeed = 13f;
        [SerializeField] private Hitbox diveHitbox;

        private float _hoverPhase;
        private bool _diving;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 1.4f;
            chaseSpeed = 3.6f;
            detectRadius = 8f;
            attackRange = 3f;
            attackCooldown = 2.2f;
            Body.gravityScale = 0f;
            if (diveHitbox == null) diveHitbox = GetComponent<Hitbox>();
            diveHitbox.Team = Combat.Team.Enemy;
            diveHitbox.Damage = 1;
            diveHitbox.Deactivate();
        }

        protected override void DoPatrol(float dt)
        {
            _hoverPhase += dt * 2.2f;
            Body.linearVelocity = new Vector2(Mathf.Cos(_hoverPhase * 0.4f) * patrolSpeed,
                Mathf.Sin(_hoverPhase) * hoverAmplitude * 2f);
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            Vector3 target = Player.position + Vector3.up * 2.2f;
            Body.linearVelocity = (target - transform.position).normalized * chaseSpeed;
            Face(Player.position.x > transform.position.x ? 1 : -1);
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _diving = false;
            Body.linearVelocity = Vector2.zero;
        }

        protected override void DoAttack(float dt)
        {
            if (!_diving && StateTimer >= attackStartup)
            {
                _diving = true;
                Body.linearVelocity = Vector2.down * diveSpeed;
                diveHitbox.Knockback = new Vector2(4f, -3f);
                diveHitbox.Activate(0.5f);
            }
            if (_diving && (StateTimer >= attackStartup + 0.6f || GroundAhead()))
            {
                Body.linearVelocity = Vector2.zero;
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
