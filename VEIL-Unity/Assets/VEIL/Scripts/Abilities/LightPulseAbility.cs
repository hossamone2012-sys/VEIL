using UnityEngine;

namespace VEIL.Abilities
{
    /// <summary>
    /// HOSS — Light-Bearer ability: reveal pulse. Illuminates hidden objects and
    /// briefly pushes back nearby enemies (light-based combat utility).
    /// </summary>
    public class LightPulseAbility : AbilityBase
    {
        [SerializeField] private float revealRadius = 6f;
        [SerializeField] private float pushForce = 8f;

        protected override bool OnActivate(Player.VeilPlayer player)
        {
            var enemies = Physics2D.OverlapCircleAll(player.transform.position, revealRadius);
            foreach (var col in enemies)
            {
                var enemy = col.GetComponentInParent<Enemies.EnemyBrain>();
                if (enemy == null) continue;
                var body = enemy.GetComponent<Rigidbody2D>();
                if (body != null)
                {
                    Vector2 dir = (enemy.transform.position - player.transform.position).normalized;
                    body.AddForce(dir * pushForce, ForceMode2D.Impulse);
                }
            }
            Core.CameraRig2DShaker.Request(0.15f);
            return true;
        }
    }
}
