using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>Title-screen toggle: chooses which bearer the solo campaign stars as.</summary>
    public class CharacterSelectButton : MonoBehaviour
    {
        private Text _label;

        private void Start()
        {
            _label = GetComponentInChildren<Text>();
            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Toggle);
            Refresh();
        }

        private void Toggle()
        {
            Core.GameManager.SelectedCharacter =
                Core.GameManager.SelectedCharacter == VEIL.Player.CharacterKind.HOSS
                    ? VEIL.Player.CharacterKind.ABDO
                    : Player.CharacterKind.HOSS;
            Refresh();
            Audio.VeilSfx.PlayGlobal("ui");
        }

        private void Refresh()
        {
            if (_label == null) return;
            bool abdo = Core.GameManager.SelectedCharacter == Player.CharacterKind.ABDO;
            _label.text = abdo ? "CHARACTER: ABDO — ECHO-BEARER" : "CHARACTER: HOSS — LIGHT-BEARER";
        }
    }
}
