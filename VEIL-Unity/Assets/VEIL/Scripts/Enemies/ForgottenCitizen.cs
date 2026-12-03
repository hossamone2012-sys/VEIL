using UnityEngine;

namespace VEIL.Enemies
{
    /// <summary>
    /// Forgotten Citizen: a grief-warped remnant of the City That Forgot.
    /// Shambles toward the player and releases a despairing wail — a close-range AoE.
    /// </summary>
    public class ForgottenCitizen : EnemyBrain
    {
        [SerializeField] private float wailRadius = 2.8f;
        [SerializeField] private int wailDamage = 1;

        protected override void Awake()
        {
            base.Awake();
            patrolSpeed = 0.9f;
            chaseSpeed = 2.6f;
            detectRadius = 7.5f;
            attackRange = wailRadius * 0.7f;
            attackStartup = 0.55f;
            attackCooldown = 2.8f;
        }

        protected override void DoChase(float dt)
        {
            if (Player == null) return;
            int dir = Player.position.x > transform.position.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * chaseSpeed, Body.linearVelocity.y);
            Face(dir);
        }

        protected override void DoAttack(float dt)
        {
            if (StateTimer >= attackStartup)
            {
                if (Player != null && Vector2.Distance(transform.position, Player.position) < wailRadius)
                {
                    var health = Player.GetComponent<Combat.Health>();
                    if (health != null)
                        health.ApplyDamage(new Combat.DamageInfo(wailDamage,
                            new Vector2(Facing * 5f, 3f), transform.position, Combat.Team.Enemy));
                }
                Core.CameraRig2DShaker.Request(0.15f);
                AttackTimer = attackCooldown;
                SetState(EnemyState.Chase);
            }
        }
    }
}
