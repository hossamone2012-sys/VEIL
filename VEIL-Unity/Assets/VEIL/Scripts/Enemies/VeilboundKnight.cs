using VEIL.Combat;
using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>
    /// Veilbound Knight: elite armored hunter of the Shattered Kingdom.
    /// Advances behind its guard, then unleashes a wide two-step cleave.
    /// </summary>
    [RequireComponent(typeof(Hitbox))]
    public class VeilboundKnight : EnemyBrain
    {
        [SerializeField] private float cleaveRange = 3.2f;
        [SerializeField] private float cleaveSpeedBonus = 3f;
        [SerializeField] private Hitbox cleaveHitbox;

        private int _cleaveStep;
        private bool _swung;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 1.2f;
            chaseSpeed = 3.2f;
            detectRadius = 10f;
            attackRange = cleaveRange;
            attackStartup = 0.5f;
            attackCooldown = 1.8f;
            if (cleaveHitbox == null) cleaveHitbox = GetComponent<Hitbox>();
            cleaveHitbox.Team = Combat.Team.Enemy;
            cleaveHitbox.Damage = 2;
            cleaveHitbox.Deactivate();
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            float dx = Player.position.x - transform.position.x;
            Face(dx > 0 ? 1 : -1);
            Body.linearVelocity = new Vector2(Facing * (chaseSpeed + cleaveSpeedBonus * 0.4f), Body.linearVelocity.y);
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _swung = false;
        }

        protected override void DoAttack(float dt)
        {
            if (!_swung && StateTimer >= attackStartup)
            {
                _swung = true;
                _cleaveStep = (_cleaveStep + 1) % 2;
                Body.linearVelocity = new Vector2(Facing * cleaveSpeedBonus, Body.linearVelocity.y);
                cleaveHitbox.Knockback = new Vector2(8f, 5f);
                cleaveHitbox.Damage = _cleaveStep == 0 ? 1 : 2;
                cleaveHitbox.Activate(0.28f);
                Core.CameraRig2DShaker.Request(0.2f);
            }
            if (StateTimer >= attackStartup + 0.55f)
            {
                AttackTimer = _cleaveStep == 0 ? 0.35f : attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
