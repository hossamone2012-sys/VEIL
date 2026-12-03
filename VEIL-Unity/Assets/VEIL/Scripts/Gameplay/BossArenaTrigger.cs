using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Engages the boss when the player enters the arena volume.</summary>
    public class BossArenaTrigger : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            var boss = FindFirstObjectByType<Bosses.BossBase>();
            if (boss != null && !boss.Engaged)
            {
                boss.Engage();
                var gm = Core.GameManager.Instance;
                if (gm != null) gm.State.SetState(Core.GameStateId.BossFight);
            }
        }
    }
}
