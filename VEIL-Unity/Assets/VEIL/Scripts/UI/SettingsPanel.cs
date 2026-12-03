using System;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Settings panel: graphics quality preset, master/music/sfx volume,
    /// fullscreen and camera shake. All labels localized (Arabic RTL aware),
    /// every change persisted immediately through VeilSettings.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text[] rowLabels;
        [SerializeField] private Text qualityValue;
        [SerializeField] private Text fullscreenValue;
        [SerializeField] private Text shakeValue;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button qualityButton;
        [SerializeField] private Button fullscreenButton;
        [SerializeField] private Button shakeButton;
        [SerializeField] private Button backButton;

        private bool _refreshing;

        private void Start()
        {
            if (masterSlider != null)
                masterSlider.onValueChanged.AddListener(_ => { if (!_refreshing) Core.VeilSettings.SetMasterVolume(masterSlider.value); });
            if (musicSlider != null)
                musicSlider.onValueChanged.AddListener(_ => { if (!_refreshing) Core.VeilSettings.SetMusicVolume(musicSlider.value); });
            if (sfxSlider != null)
                sfxSlider.onValueChanged.AddListener(_ => { if (!_refreshing) Core.VeilSettings.SetSfxVolume(sfxSlider.value); });
            if (qualityButton != null) qualityButton.onClick.AddListener(CycleQuality);
            if (fullscreenButton != null) fullscreenButton.onClick.AddListener(ToggleFullscreen);
            if (shakeButton != null) shakeButton.onClick.AddListener(ToggleShake);
            if (backButton != null) backButton.onClick.AddListener(Hide);

            Core.VeilSettings.SettingsChanged += Refresh;
            Localization.LocalizationManager.Instance.LanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            Core.VeilSettings.SettingsChanged -= Refresh;
            if (Localization.LocalizationManager.Instance != null)
                Localization.LocalizationManager.Instance.LanguageChanged -= OnLanguageChanged;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
            Core.VeilTweens.ScaleIn(this, 0.22f);
        }

        public void Hide() => gameObject.SetActive(false);

        private void CycleQuality()
        {
            var next = (int)(Core.VeilSettings.Quality + 1) % 3;
            Core.VeilSettings.SetQuality((Core.VeilQualityPreset)next);
        }

        private void ToggleFullscreen() => Core.VeilSettings.SetFullscreen(!Core.VeilSettings.Fullscreen);

        private void ToggleShake() => Core.VeilSettings.SetCameraShakeEnabled(!Core.VeilSettings.CameraShakeEnabled);

        private void OnLanguageChanged(Localization.Language language) => Refresh();

        private void Refresh()
        {
            var loc = Localization.LocalizationManager.Instance;
            bool rtl = loc.IsRtl;
            TextAnchor anchor = rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

            if (titleLabel != null) SetLocalized(titleLabel, "settings.title", anchor);

            if (rowLabels != null && rowLabels.Length >= 3)
            {
                SetLocalized(rowLabels[0], "settings.master", anchor);
                SetLocalized(rowLabels[1], "settings.music", anchor);
                SetLocalized(rowLabels[2], "settings.sfx", anchor);
            }

            if (qualityValue != null)
                qualityValue.text = loc.Get("quality." + Core.VeilSettings.Quality.ToString().ToLowerInvariant());
            if (fullscreenValue != null)
                fullscreenValue.text = loc.Get(Core.VeilSettings.Fullscreen ? "settings.on" : "settings.off");
            if (shakeValue != null)
                shakeValue.text = loc.Get(Core.VeilSettings.CameraShakeEnabled ? "settings.on" : "settings.off");
            if (backButton != null)
            {
                var backText = backButton.GetComponentInChildren<Text>();
                if (backText != null) SetLocalized(backText, "settings.back", TextAnchor.MiddleCenter);
            }

            _refreshing = true;
            if (masterSlider != null) masterSlider.value = Core.VeilSettings.MasterVolume;
            if (musicSlider != null) musicSlider.value = Core.VeilSettings.MusicVolume;
            if (sfxSlider != null) sfxSlider.value = Core.VeilSettings.SfxVolume;
            _refreshing = false;
        }

        private static void SetLocalized(Text label, string key, TextAnchor anchor)
        {
            label.text = Localization.LocalizationManager.Instance.Get(key);
            label.alignment = anchor;
        }
    }
}
