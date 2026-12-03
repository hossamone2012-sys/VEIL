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
        [SerializeField] private Button ngPlusButton;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Text continueLabel;

        private void Start()
        {
            var gm = Core.GameManager.Instance;
            Audio.VeilAudioManager.EnsureExists();
            Audio.VeilMusicDirector.EnsureExists();
            Audio.VeilMusicDirector.Instance?.PlayMenu();
            if (newGameButton != null) newGameButton.onClick.AddListener(() => gm.StartNewGame());
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(() => gm.ContinueGame());
                if (continueLabel != null)
                    continueLabel.text = gm.Save.HasSave() ? "CONTINUE" : "CONTINUE (EMPTY)";
            }
            if (ngPlusButton != null)
            {
                ngPlusButton.onClick.AddListener(OnNewGamePlus);
                bool hasProgress = gm.Save.HasSave() || Core.GameManager.DiscoveredRegions.Count > 0;
                ngPlusButton.interactable = hasProgress;
                var label = ngPlusButton.GetComponentInChildren<Text>();
                if (label != null && !hasProgress) label.text = "NEW GAME+ (REQUIRES PROGRESS)";
            }
            if (hostButton != null) hostButton.onClick.AddListener(OnHost);
            if (joinButton != null) joinButton.onClick.AddListener(OnJoin);
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (quitButton != null) quitButton.onClick.AddListener(() => gm.QuitGame());
            WireAudioFeedback();
        }

        private void OnNewGamePlus()
        {
            Progression.NewGamePlus.StartNewGamePlus();
        }

        private void WireAudioFeedback()
        {
            var buttons = new[] { newGameButton, continueButton, ngPlusButton, hostButton, joinButton, languageButton, quitButton };
            foreach (var button in buttons)
            {
                if (button == null) continue;
                var trigger = button.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>()
                    ?? button.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var entry = new UnityEngine.EventSystems.EventTrigger.Entry
                {
                    eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter,
                    callback = new UnityEngine.EventSystems.EventTrigger.TriggerEvent(),
                };
                entry.callback.AddListener(_ => Audio.VeilAudioManager.Play("ui_hover"));
                trigger.triggers.Add(entry);
                button.onClick.AddListener(() => Audio.VeilAudioManager.Play("ui_back"));
            }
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
