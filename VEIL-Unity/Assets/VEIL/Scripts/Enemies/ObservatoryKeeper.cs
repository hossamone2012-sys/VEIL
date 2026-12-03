using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>
    /// Observatory Keeper: study-cloaked ranged enemy. Focuses a prism beam down a
    /// lane toward the player after a visible telegraph.
    /// </summary>
    public class ObservatoryKeeper : EnemyBrain
    {
        [SerializeField] private float beamWidth = 1.2f;
        [SerializeField] private float beamRange = 12f;
        [SerializeField] private int beamDamage = 1;

        private bool _beamFired;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 1.1f;
            chaseSpeed = 2.2f;
            detectRadius = 11f;
            attackRange = beamRange;
            attackStartup = 0.7f;
            attackCooldown = 3.2f;
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            float dx = Player.position.x - transform.position.x;
            Face(dx > 0 ? 1 : -1);
            if (Mathf.Abs(dx) < beamRange * 0.65f)
            {
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (AttackTimer <= 0f) SetState(EnemyState.Attack);
            }
            else
            {
                Body.linearVelocity = new Vector2(Mathf.Sign(dx) * chaseSpeed, Body.linearVelocity.y);
            }
        }

        protected override void BeginAttack()
        {
            base.BeginAttack();
            _beamFired = false;
            if (Player != null) Face(Player.position.x > transform.position.x ? 1 : -1);
        }

        protected override void DoAttack(float dt)
        {
            if (!_beamFired && StateTimer >= attackStartup)
            {
                _beamFired = true;
                if (Player != null)
                {
                    Vector2 toPlayer = Player.position - transform.position;
                    if (Vector2.Dot(((Vector2)toPlayer).normalized, new Vector2(Facing, 0f)) > 0.8f &&
                        toPlayer.magnitude < beamRange &&
                        Mathf.Abs(toPlayer.y) < beamWidth + 1.2f)
                    {
                        var health = Player.GetComponent<Combat.Health>();
                        if (health != null)
                            health.ApplyDamage(new Combat.DamageInfo(beamDamage,
                                new Vector2(Facing * 6f, 4f), transform.position, Combat.Team.Enemy));
                    }
                }
                Core.CameraRig2DShaker.Request(0.2f);
            }
            if (StateTimer >= attackStartup + 0.4f)
            {
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
