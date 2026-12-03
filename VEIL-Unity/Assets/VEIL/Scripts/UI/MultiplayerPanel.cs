using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Local co-op panel: Host / Join-by-IP with live connection status.
    /// Solo players never see or use this panel.
    /// </summary>
    public class MultiplayerPanel : MonoBehaviour
    {
        [SerializeField] private InputField addressField;
        [SerializeField] private Text statusLabel;

        private void OnEnable()
        {
            Multiplayer.NetPortal.StatusChanged += OnStatus;
            OnStatus(Multiplayer.NetPortal.IsNetworkSession ? "Connected" : "Offline");
        }

        private void OnDisable()
        {
            Multiplayer.NetPortal.StatusChanged -= OnStatus;
        }

        private void OnStatus(string status)
        {
            if (statusLabel != null) statusLabel.text = "STATUS: " + status.ToUpperInvariant();
        }

        public void StartHost()
        {
            Audio.VeilSfx.PlayGlobal("ui");
            Multiplayer.NetPortal.HostAndStart("Prologue_LastLight");
        }

        public void StartJoin()
        {
            Audio.VeilSfx.PlayGlobal("ui");
            string address = addressField != null ? addressField.text.Trim() : "";
            Multiplayer.NetPortal.Join(address);
        }
    }
}
