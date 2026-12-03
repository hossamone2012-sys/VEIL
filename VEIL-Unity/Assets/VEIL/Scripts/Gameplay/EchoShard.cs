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
            var p = transform.position;
            p.y += Mathf.Sin(Time.time * 2.4f) * 0.002f;
            transform.position = p;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            _collected = true;
            Core.GameManager.Instance?.CollectEchoShard();
            VfxPool.Play("vfx_shard", transform.position, new Color(0.5f, 0.95f, 1f), 1f, 6, 14f);
            GetComponent<Collider2D>().enabled = false;
            Core.VeilTweens.ScaleIn(this, 0.35f, 1.6f);
            Core.VeilTweens.Fade(GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>(), 0f, 0.35f, () =>
            {
                if (this != null) gameObject.SetActive(false);
            });
        }
    }
}
