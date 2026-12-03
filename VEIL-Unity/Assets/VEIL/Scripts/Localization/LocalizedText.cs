using UnityEngine;
using UnityEngine.UI;

namespace VEIL.Localization
{
    /// <summary>Binds a UI Text label to a localization key; flips alignment for RTL.</summary>
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        private Text _label;

        private void Awake()
        {
            _label = GetComponent<Text>();
            LocalizationManager.Instance.LanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            LocalizationManager.Instance.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(Language _) => Refresh();

        public void SetKey(string value)
        {
            key = value;
            Refresh();
        }

        private void Refresh()
        {
            var loc = LocalizationManager.Instance;
            _label.text = loc.Get(key);
            if (loc.IsRtl) _label.alignment = TextAnchor.UpperRight;
        }
    }
}
