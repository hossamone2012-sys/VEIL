using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace VEIL.Multiplayer
{
    /// <summary>
    /// Local-network co-op portal (Netcode for GameObjects + Unity Transport).
    /// HOSS = host (Player 1), ABDO = joining client (Player 2).
    /// Solo mode never touches this class.
    /// </summary>
    public static class NetPortal
    {
        public const int DefaultPort = 7777;

        public static event Action<string> StatusChanged;
        public static event Action Connected;
        public static event Action Disconnected;

        public static bool IsNetworkSession =>
            NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsClient);

        public static void Host(ushort port = DefaultPort)
        {
            var nm = EnsureNetworkManager();
            if (nm == null) return;
            ConfigurePort(nm, port);
            nm.OnClientConnectedCallback += OnAnyConnected;
            nm.OnClientDisconnectCallback += OnAnyDisconnected;
            if (nm.StartHost()) StatusChanged?.Invoke("HOSTING");
            else StatusChanged?.Invoke("HOST_FAILED");
        }

        public static void HostAndStart(string sceneName, ushort port = DefaultPort)
        {
            Host(port);
            if (IsNetworkSession)
            {
                Core.GameManager.Instance?.StartNewGame();
            }
        }

        public static void Join(string address = "", ushort port = DefaultPort)
        {
            var nm = EnsureNetworkManager();
            if (nm == null) return;
            ConfigurePort(nm, port);
            if (!string.IsNullOrEmpty(address)) SetAddress(nm, address);
            nm.OnClientConnectedCallback += OnAnyConnected;
            nm.OnClientDisconnectCallback += OnAnyDisconnected;
            if (nm.StartClient()) StatusChanged?.Invoke("CONNECTING");
            else StatusChanged?.Invoke("CONNECT_FAILED");
        }

        public static void Shutdown()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
                StatusChanged?.Invoke("OFFLINE");
                Disconnected?.Invoke();
            }
        }

        private static void OnAnyConnected(ulong clientId)
        {
            StatusChanged?.Invoke($"CLIENT_CONNECTED {clientId}");
            Connected?.Invoke();
        }

        private static void OnAnyDisconnected(ulong clientId)
        {
            StatusChanged?.Invoke($"CLIENT_DISCONNECTED {clientId}");
            Disconnected?.Invoke();
        }

        private static NetworkManager EnsureNetworkManager()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null) return nm;
            var go = new GameObject("VeilNetworkManager");
            nm = go.AddComponent<NetworkManager>();
            var transport = go.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = true
            };
            return nm;
        }

        private static void ConfigurePort(NetworkManager nm, ushort port)
        {
            if (nm.NetworkConfig.NetworkTransport is UnityTransport utp)
            {
                utp.SetConnectionData("0.0.0.0", port, "0.0.0.0");
            }
        }

        private static void SetAddress(NetworkManager nm, string address)
        {
            if (nm.NetworkConfig.NetworkTransport is UnityTransport utp)
            {
                var data = utp.ConnectionData;
                utp.SetConnectionData(address, data.Port, "0.0.0.0");
            }
        }
    }
}
