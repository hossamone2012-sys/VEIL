using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Drowned Remnant: slow, heavy. Shockwave slam with long telegraph and wide hitbox.</summary>
    [RequireComponent(typeof(Hitbox))]
    public class DrownedRemnant : EnemyBrain
    {
        [SerializeField] private float shockwaveRadius = 3.2f;
        [SerializeField] private Hitbox slamHitbox;

        private bool _slamDone;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 0.9f;
            chaseSpeed = 2.4f;
            detectRadius = 7.5f;
            attackRange = 2.8f;
            attackStartup = 0.55f;
            attackCooldown = 2.4f;
            hurtStaggerTime = 0.15f;
            if (slamHitbox == null) slamHitbox = GetComponent<Hitbox>();
            slamHitbox.Team = Combat.Team.Enemy;
            slamHitbox.Damage = 2;
            slamHitbox.Deactivate();
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _slamDone = false;
        }

        protected override void DoAttack(float dt)
        {
            if (!_slamDone && StateTimer >= attackStartup)
            {
                _slamDone = true;
                if (slamHitbox.TryGetComponent<CircleCollider2D>(out var circle))
                {
                    circle.radius = shockwaveRadius;
                }
                slamHitbox.Knockback = new Vector2(9f, 6f);
                slamHitbox.Activate(0.18f);
                Core.CameraRig2DShaker.Request(0.35f);
            }
            if (StateTimer >= attackStartup + 0.5f)
            {
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
