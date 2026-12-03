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
            string text = loc.Get(localizationKey);
            dialogue.Show(new UI.DialogueLine(speakerKey, text));
            Core.VeilJournal.Record("memory_" + localizationKey, text);
        }
    }

    public interface IInteractable
    {
        void Interact(Player.VeilPlayer player);
    }
}
