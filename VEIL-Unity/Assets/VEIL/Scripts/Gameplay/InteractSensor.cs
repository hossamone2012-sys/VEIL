using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Detects IInteractable in front of the player and triggers on interact input.</summary>
    public class InteractSensor : MonoBehaviour
    {
        [SerializeField] private float radius = 1.8f;
        [SerializeField] private LayerMask interactMask = ~0;

        private Player.VeilPlayer _player;

        private void Awake() => _player = GetComponentInParent<Player.VeilPlayer>();

        private void Update()
        {
            if (!VEIL.Input.VeilInput.InteractPressed) return;
            var state = Core.GameManager.Instance != null ? Core.GameManager.Instance.State : null;
            if (state == null || !state.IsPlayable) return;
            var hit = Physics2D.OverlapCircle(transform.position, radius, interactMask);
            if (hit == null) return;
            var interactable = hit.GetComponentInParent<IInteractable>();
            interactable?.Interact(_player);
        }
    }
}
