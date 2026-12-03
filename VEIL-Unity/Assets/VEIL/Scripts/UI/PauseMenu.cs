using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>Pause menu: resume, restart checkpoint, return to title, quit.</summary>
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button respawnButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button journalButton;

        private void Awake()
        {
            // Fallback: J always opens the journal even when no button is wired in the scene.
            if (journalButton == null)
            {
                var parent = transform.parent != null ? transform.parent : transform;
                var go = new GameObject("JournalButton", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                var rect = go.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(0f, -260f);
                rect.sizeDelta = new Vector2(260f, 44f);
                go.GetComponent<Image>().color = new Color(0.08f, 0.14f, 0.22f, 0.9f);
                var label = new GameObject("Label", typeof(Text));
                label.transform.SetParent(go.transform, false);
                var text = label.GetComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 22;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = new Color(0.85f, 0.92f, 1f);
                text.text = "JOURNAL (J)";
                var labelRect = text.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.sizeDelta = Vector2.zero;
                var button = go.GetComponent<Button>();
                button.onClick.AddListener(() => JournalScreen.Toggle());
            }
        }

        private void Start()
        {
            var gm = Core.GameManager.Instance;
            if (resumeButton != null) resumeButton.onClick.AddListener(() => gm.Resume());
            if (respawnButton != null) respawnButton.onClick.AddListener(() => { gm.Resume(); gm.RespawnPlayer(); });
            if (titleButton != null) titleButton.onClick.AddListener(() => gm.ReturnToTitle());
            if (quitButton != null) quitButton.onClick.AddListener(() => gm.QuitGame());
            if (journalButton != null) journalButton.onClick.AddListener(() => JournalScreen.Toggle());
        }
    }
}
