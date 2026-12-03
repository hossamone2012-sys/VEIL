using System.Collections;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// The Memory Tide — Chapter IV boss of the Memory Sea.
    /// A wave made of every memory the Veil kept wrong.
    /// Phase I: alternating tidal walls + undertow pull. Phase II: memory flood and ripple rings.
    /// </summary>
    public class MemoryTide : BossBase
    {
        [SerializeField] private float tideHeight = 3.2f;
        [SerializeField] private float pullStrength = 4.5f;
        [SerializeField] private float rippleRadius = 6.5f;
        [SerializeField] private float arenaMinX = -12f;
        [SerializeField] private float arenaMaxX = 12f;

        private int _tideSide;

        private void Awake()
        {
            bossTitle = "THE MEMORY TIDE";
            bossSubtitle = "It remembers you. It remembers you wrong.";
            phases.Clear();
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE I — RISING TIDE",
                healthThreshold = 0.5f,
                attackInterval = 2.4f,
                attackIds = new[] { "tide", "undertow" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE II — THE FLOOD OF WHAT WAS",
                healthThreshold = 0f,
                attackInterval = 1.7f,
                speedMultiplier = 1.3f,
                attackIds = new[] { "tide", "undertow", "flood", "ripple" }
            });
        }

        protected override IEnumerator ExecuteAttackRoutine(string attackId)
        {
            ExecutingAttack = true;
            switch (attackId)
            {
                case "tide":
                    _tideSide = 1 - _tideSide;
                    Telegraph($"TIDAL WALL — a wave rises from the {(_tideSide == 0 ? "left" : "right")}.");
                    yield return new WaitForSeconds(0.55f);
                    if (Player != null)
                    {
                        bool fromAttackSide = _tideSide == 0
                            ? Player.position.x < transform.position.x
                            : Player.position.x > transform.position.x;
                        if (fromAttackSide && Player.position.y - transform.position.y < tideHeight)
                            DamagePlayer(1);
                    }
                    break;
                case "undertow":
                    Telegraph("UNDERTOW — it drags everything toward the deep.");
                    yield return new WaitForSeconds(0.4f);
                    if (Player != null)
                    {
                        var body = Player.GetComponent<Rigidbody2D>();
                        if (body != null)
                        {
                            Vector2 pull = new Vector2(Mathf.Sign(transform.position.x - Player.position.x) * pullStrength, -2f);
                            body.AddForce(pull, ForceMode2D.Impulse);
                            if (Vector2.Distance(transform.position, Player.position) < 2.4f) DamagePlayer(1);
                        }
                    }
                    break;
                case "flood":
                    Telegraph("MEMORY FLOOD — the whole sea rises at once.");
                    yield return new WaitForSeconds(0.7f);
                    if (Player != null && Player.position.y - transform.position.y < tideHeight + 1.5f)
                        DamagePlayer(1);
                    Core.CameraRig2DShaker.Request(0.4f);
                    break;
                case "ripple":
                    Telegraph("RIPPLE RING — swim beyond the circle.");
                    yield return new WaitForSeconds(0.55f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < rippleRadius)
                        DamagePlayer(1);
                    break;
            }
            yield return new WaitForSeconds(0.35f);
            ExecutingAttack = false;
        }

        private static void DamagePlayer(int amount)
        {
            var player = Core.GameManager.Instance != null ? Core.GameManager.Instance.Player : null;
            if (player == null || player.Health == null) return;
            player.Health.ApplyDamage(new DamageInfo(amount, new Vector2(6f, 5f),
                player.transform.position + Vector3.right, Team.Enemy));
        }
    }
}
