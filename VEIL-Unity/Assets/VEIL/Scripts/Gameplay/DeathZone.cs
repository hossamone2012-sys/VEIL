using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Instant-death volume (pits, deep water).</summary>
    public class DeathZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null || player.Health == null) return;
            player.Health.ApplyDamage(new Combat.DamageInfo(999, Vector2.zero, transform.position, Combat.Team.Neutral));
        }
    }
}
