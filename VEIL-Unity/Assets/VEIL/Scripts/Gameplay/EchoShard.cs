using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Echo Shard collectible: key progression item of the Veil.</summary>
    public class EchoShard : MonoBehaviour
    {
        [SerializeField] private string shardId = "shard";

        private bool _collected;

        private void Update()
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * 18f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            _collected = true;
            Core.GameManager.Instance?.CollectEchoShard();
            gameObject.SetActive(false);
        }
    }
}
