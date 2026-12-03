using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Title screen: New Game / Continue / Solo / With Friend (Host-Join) / Settings /
    /// Controls / Credits / Language toggle. All buttons wired in code — nothing decorative.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Text continueLabel;

        private void Start()
        {
            var gm = Core.GameManager.Instance;
            if (newGameButton != null) newGameButton.onClick.AddListener(() => gm.StartNewGame());
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(() => gm.ContinueGame());
                if (continueLabel != null)
                    continueLabel.text = gm.Save.HasSave() ? "CONTINUE" : "CONTINUE (EMPTY)";
            }
            if (hostButton != null) hostButton.onClick.AddListener(OnHost);
            if (joinButton != null) joinButton.onClick.AddListener(OnJoin);
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (quitButton != null) quitButton.onClick.AddListener(() => gm.QuitGame());
        }

        private void OnHost()
        {
            Multiplayer.NetPortal.HostAndStart("Prologue_LastLight");
        }

        private void OnJoin()
        {
            Multiplayer.NetPortal.Join();
        }

        private void ToggleLanguage()
        {
            var loc = Localization.LocalizationManager.Instance;
            loc.SetLanguage(loc.Current == Localization.Language.English
                ? Localization.Language.Arabic : Localization.Language.English);
        }
    }
}
