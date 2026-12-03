using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Sealed gate: opens when the required number of Echo Shards is held.</summary>
    public class SealedGate : MonoBehaviour
    {
        [SerializeField] private int shardsRequired = 3;
        [SerializeField] private float openHeight = 4f;
        [SerializeField] private float openSpeed = 1.5f;
        [SerializeField] private Collider2D blocker;

        private bool _opening;
        private float _closedY;

        private void Awake()
        {
            if (blocker == null) blocker = GetComponent<Collider2D>();
            _closedY = transform.position.y;
        }

        /// <summary>Opens the gate programmatically (puzzle links, story events).</summary>
        public void OpenNow()
        {
            if (_opening) return;
            _opening = true;
            VfxPool.Play("vfx_gate", transform.position, new Color(0.8f, 0.62f, 1f), 1.2f, 6, 10f);
            if (blocker != null) blocker.enabled = false;
            Core.VeilTweens.PunchPositionX(this, 0.18f, 0.7f);
            Core.VeilTweens.MoveY(this, 0.6f, 0.45f, Core.VeilTweens.Ease.OutBack, () =>
            {
                var p = transform.position;
                p.y = _closedY;
                transform.position = p;
            });
        }

        private void Update()
        {
            if (_opening)
            {
                var p = transform.position;
                p.y = Mathf.MoveTowards(p.y, _closedY + openHeight, openSpeed * Time.deltaTime);
                transform.position = p;
                if (Mathf.Approximately(p.y, _closedY + openHeight)) enabled = false;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_opening) return;
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            var gm = Core.GameManager.Instance;
            if (gm != null && gm.EchoShards >= shardsRequired)
            {
                _opening = true;
                VfxPool.Play("vfx_gate", transform.position, new Color(0.8f, 0.62f, 1f), 1.2f, 6, 10f);
                if (blocker != null) blocker.enabled = false;
                Core.VeilTweens.PunchPositionX(this, 0.18f, 0.7f);
                Core.VeilTweens.MoveY(this, 0.6f, 0.45f, Core.VeilTweens.Ease.OutBack, () =>
                {
                    var p = transform.position;
                    p.y = _closedY;
                    transform.position = p;
                });
            }
        }
    }
}
