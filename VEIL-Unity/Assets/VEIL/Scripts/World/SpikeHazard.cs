using UnityEngine;

namespace VEIL.World
{
    /// <summary>Environmental spike hazard: damages and knocks back the player.</summary>
    public class SpikeHazard : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 7f;
        [SerializeField] private float respawnPush = 1.5f;

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            var health = player.GetComponent<Combat.Health>();
            if (health == null || health.IsDead) return;
            Vector2 away = new Vector2(-player.Facing * knockback * 0.6f, knockback);
            health.ApplyDamage(new Combat.DamageInfo(damage, away, transform.position, Combat.Team.Neutral));
            player.ApplyKnockback(away);
            player.RespawnAt(player.transform.position + new Vector3(-player.Facing * respawnPush, respawnPush, 0f));
            Audio.VeilSfx.PlayGlobal("hurt");
        }
    }
}
