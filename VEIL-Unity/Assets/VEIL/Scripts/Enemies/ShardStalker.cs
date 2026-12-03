using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>Shard Stalker: ground hunter. Telegraphs then lunges with an active hitbox.</summary>
    [RequireComponent(typeof(Hitbox))]
    public class ShardStalker : EnemyBrain
    {
        [SerializeField] private float lungeSpeed = 11f;
        [SerializeField] private Hitbox lungeHitbox;

        private bool _lungeCommitted;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 1.8f;
            chaseSpeed = 4.8f;
            detectRadius = 9f;
            attackRange = 2.4f;
            if (lungeHitbox == null) lungeHitbox = GetComponent<Hitbox>();
            lungeHitbox.Team = Combat.Team.Enemy;
            lungeHitbox.Damage = 1;
            lungeHitbox.Deactivate();
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _lungeCommitted = false;
        }

        protected override void DoAttack(float dt)
        {
            if (!_lungeCommitted && StateTimer >= attackStartup)
            {
                _lungeCommitted = true;
                Body.linearVelocity = new Vector2(Facing * lungeSpeed, 2.5f);
                lungeHitbox.Knockback = new Vector2(7f, 4f);
                lungeHitbox.Activate(0.25f);
            }
            if (StateTimer >= attackStartup + 0.4f)
            {
                AttackTimer = attackCooldown * 1.4f;
                SetState(EnemyState.Chase);
            }
        }
    }
}
