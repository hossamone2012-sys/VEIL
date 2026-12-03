using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Memory Stone: interactable lore trigger feeding the DialogueUI.</summary>
    public class MemoryStone : MonoBehaviour, IInteractable
    {
        [SerializeField] private string speakerKey = "HOSSAM";
        [TextArea(2, 6)]
        [SerializeField] private string localizationKey = "memory.example";

        public void Interact(Player.VeilPlayer player)
        {
            var dialogue = FindFirstObjectByType<UI.DialogueUI>();
            if (dialogue == null) return;
            var loc = Localization.LocalizationManager.Instance;
            dialogue.Show(new UI.DialogueLine(speakerKey, loc.Get(localizationKey)));
        }
    }

    public interface IInteractable
    {
        void Interact(Player.VeilPlayer player);
    }
}
