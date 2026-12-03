using Unity.Netcode;
using UnityEngine;

namespace VEIL.Multiplayer
{
    /// <summary>
    /// Network-synced player representation. Server-authoritative movement relay;
    /// anim state and facing replicated. Solo gameplay never spawns this component.
    /// </summary>
    public class VeilNetPlayer : NetworkBehaviour
    {
        public NetworkVariable<Vector2> NetPosition = new(writePerm: NetworkVariableWritePermission.Server);
        public NetworkVariable<int> NetFacing = new(writePerm: NetworkVariableWritePermission.Server);
        public NetworkVariable<bool> NetAttacking = new(writePerm: NetworkVariableWritePermission.Server);

        private Player.VeilPlayer _local;
        private float _syncTimer;

        private void Awake() => _local = GetComponent<Player.VeilPlayer>();

        public override void OnNetworkSpawn()
        {
            if (IsServer) NetFacing.Value = 1;
        }

        private void Update()
        {
            if (!IsNetworkActive()) return;
            if (IsServer)
            {
                _syncTimer -= Time.deltaTime;
                if (_syncTimer <= 0f)
                {
                    _syncTimer = 0.05f;
                    NetPosition.Value = transform.position;
                    NetFacing.Value = _local != null ? _local.Facing : 1;
                }
            }
            else if (!IsOwner && _local != null)
            {
                // Remote representation: interpolate toward replicated state.
                transform.position = Vector3.Lerp(transform.position, NetPosition.Value, Time.deltaTime * 12f);
            }
        }

        private static bool IsNetworkActive()
        {
            return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
        }
    }
}
