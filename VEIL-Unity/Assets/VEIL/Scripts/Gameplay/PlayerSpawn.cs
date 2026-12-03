using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>
    /// Attached to the placed player instance. If the player chose ABDO on the title
    /// screen, swaps this HOSS instance for the ABDO prefab and re-wires camera,
    /// registration and driver so the campaign is fully playable as either bearer.
    /// </summary>
    public class PlayerSpawn : MonoBehaviour
    {
        public GameObject abdoPrefab;

        private void Awake()
        {
            if (Core.GameManager.SelectedCharacter != VEIL.Player.CharacterKind.ABDO) return;
            if (abdoPrefab == null) return;

            var spawn = transform.position;
            var abdo = Instantiate(abdoPrefab, spawn, Quaternion.identity);
            abdo.tag = "Player";

            var rig = FindFirstObjectByType<VEIL.Camera.CameraRig2D>();
            if (rig != null) rig.Target = abdo.transform;

            if (Core.GameManager.Instance != null)
                Core.GameManager.Instance.RegisterPlayer(abdo.GetComponent<Player.VeilPlayer>());

            Destroy(gameObject);
        }
    }
}
