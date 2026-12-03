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

        private void Start()
        {
            var gm = Core.GameManager.Instance;
            if (resumeButton != null) resumeButton.onClick.AddListener(() => gm.Resume());
            if (respawnButton != null) respawnButton.onClick.AddListener(() => { gm.Resume(); gm.RespawnPlayer(); });
            if (titleButton != null) titleButton.onClick.AddListener(() => gm.ReturnToTitle());
            if (quitButton != null) quitButton.onClick.AddListener(() => gm.QuitGame());
        }
    }
}
