using UnityEngine;

namespace VEIL.Abilities
{
    /// <summary>Reads the ability input and activates the attached ability.</summary>
    [RequireComponent(typeof(Player.VeilPlayer))]
    public class AbilityDriver : MonoBehaviour
    {
        [SerializeField] private AbilityBase ability;

        private Player.VeilPlayer _player;

        private void Awake()
        {
            _player = GetComponent<Player.VeilPlayer>();
            if (ability == null) ability = GetComponentInChildren<AbilityBase>();
        }

        private void Update()
        {
            if (!VEIL.Input.VeilInput.AbilityPressed) return;
            var state = Core.GameManager.Instance != null ? Core.GameManager.Instance.State : null;
            if (state == null || !state.IsPlayable) return;
            ability?.TryActivate(_player);
        }
    }
}
