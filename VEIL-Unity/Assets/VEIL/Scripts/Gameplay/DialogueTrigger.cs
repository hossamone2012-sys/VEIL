using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>One-shot story trigger: plays a region's localized dialogue lines.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private string regionId;
        [SerializeField] private int firstLine;
        [SerializeField] private int lineCount = 99;
        [SerializeField] private bool oneShot = true;

        private bool _fired;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (oneShot && _fired) return;
            if (other.GetComponentInParent<Player.VeilPlayer>() == null) return;

            var lines = UI.DialogueLibrary.Load(regionId);
            if (lines.Count == 0) return;

            int start = Mathf.Clamp(firstLine, 0, lines.Count - 1);
            int end = Mathf.Min(lines.Count, start + Mathf.Max(1, lineCount));

            var ui = FindFirstObjectByType<UI.DialogueUI>();
            if (ui == null) return;
            ui.ShowAll(lines.GetRange(start, end - start));
            _fired = true;
        }
    }
}
