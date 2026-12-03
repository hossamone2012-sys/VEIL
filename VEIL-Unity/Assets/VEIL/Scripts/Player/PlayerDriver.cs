using VEIL.Core;
using VEIL.Input;
using UnityEngine;

namespace VEIL.Player
{
    /// <summary>Bridges VeilInput to VeilPlayer each frame; respects game state.</summary>
    [RequireComponent(typeof(VeilPlayer), typeof(PlayerCombat))]
    public class PlayerDriver : MonoBehaviour
    {
        private VeilPlayer _player;
        private PlayerCombat _combat;

        private void Awake()
        {
            _player = GetComponent<VeilPlayer>();
            _combat = GetComponent<PlayerCombat>();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RegisterPlayer(_player);
        }

        private void Update()
        {
            var state = GameManager.Instance != null ? GameManager.Instance.State : null;
            bool playable = state != null && state.IsPlayable;
            if (!playable)
            {
                _player.FeedInput(Vector2.zero, false, false, false);
                return;
            }
            Vector2 move = VeilInput.Move;
            bool jumpPressed = VeilInput.JumpPressed;
            bool jumpHeld = VeilInput.JumpHeld;
            bool dashPressed = VeilInput.DashPressed;
            _player.FeedInput(move, jumpPressed, jumpHeld, dashPressed);
            if (VeilInput.AttackPressed) _combat.RequestAttack();
        }
    }
}
