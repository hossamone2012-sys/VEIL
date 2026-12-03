using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Checkpoint trigger: saves progress and updates the respawn point.</summary>
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "checkpoint";
        [SerializeField] private Vector2 spawnOffset = new Vector2(0f, 0.5f);

        private bool _triggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered) return;
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            _triggered = true;
            Core.VeilTweens.PunchScale(this, 0.35f, 0.6f);
            Gameplay.VfxPool.Play("vfx_checkpoint", transform.position + Vector3.up * 0.4f,
                new Color(1f, 0.8f, 0.45f), 1.1f, 6, 12f);
            Audio.VeilAudioManager.Play("save", transform.position);
            var gm = Core.GameManager.Instance;
            if (gm != null)
            {
                gm.Checkpoint = (Vector2)transform.position + spawnOffset;
                gm.SaveGame(gameObject.scene.name);
            }
            Core.GameEvents.RaiseCheckpointReached(checkpointId);
        }

        public void ResetTrigger() => _triggered = false;
    }
}
