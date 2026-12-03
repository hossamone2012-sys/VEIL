using System.Collections;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// The Heart of the Veil — final boss. The living core of the network itself.
    /// Phase I: veil pulse + luminous sweep. Phase II: fragment storm + gravity wells.
    /// Phase III: everything, faster — the Heart fights for its own existence.
    /// </summary>
    public class HeartOfVeil : BossBase
    {
        [SerializeField] private float pulseRadius = 6f;
        [SerializeField] private float wellRadius = 4.5f;
        [SerializeField] private float sweepSpeed = 13f;

        private void Awake()
        {
            bossTitle = "THE HEART OF THE VEIL";
            bossSubtitle = "It preserved every memory except the ones that mattered.";
            phases.Clear();
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE I — THE FIRST BREATH",
                healthThreshold = 0.65f,
                attackInterval = 2.4f,
                attackIds = new[] { "pulse", "sweep" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE II — FRACTURED LIGHT",
                healthThreshold = 0.3f,
                attackInterval = 1.8f,
                speedMultiplier = 1.25f,
                attackIds = new[] { "pulse", "sweep", "fragments", "well" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE III — WHAT REMAINS",
                healthThreshold = 0f,
                attackInterval = 1.4f,
                speedMultiplier = 1.5f,
                attackIds = new[] { "pulse", "fragments", "well", "sweep", "final_light" }
            });
        }

        protected override IEnumerator ExecuteAttackRoutine(string attackId)
        {
            ExecutingAttack = true;
            switch (attackId)
            {
                case "pulse":
                    Telegraph("VEIL PULSE — step beyond the light.");
                    yield return new WaitForSeconds(0.55f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < pulseRadius)
                        DamagePlayer(1);
                    Core.CameraRig2DShaker.Request(0.3f);
                    break;
                case "sweep":
                    Telegraph("LUMINOUS SWEEP — stay above the beam.");
                    yield return new WaitForSeconds(0.5f);
                    if (Player != null && Player.position.y - transform.position.y < 2.2f)
                        DamagePlayer(1);
                    break;
                case "fragments":
                    Telegraph("FRAGMENT STORM — memories fall like knives.");
                    for (int wave = 0; wave < 3; wave++)
                    {
                        yield return new WaitForSeconds(0.4f);
                        if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 4f)
                            DamagePlayer(1);
                    }
                    break;
                case "well":
                    Telegraph("GRAVITY WELL — it wants to keep you.");
                    yield return new WaitForSeconds(0.5f);
                    if (Player != null)
                    {
                        var body = Player.GetComponent<Rigidbody2D>();
                        if (body != null && Vector2.Distance(transform.position, Player.position) < wellRadius)
                        {
                            Vector2 pull = (transform.position - Player.position).normalized * 6f;
                            body.AddForce(pull, ForceMode2D.Impulse);
                            if (Vector2.Distance(transform.position, Player.position) < 2.2f) DamagePlayer(1);
                        }
                    }
                    break;
                case "final_light":
                    Telegraph("THE LAST LIGHT — everything it kept, all at once.");
                    yield return new WaitForSeconds(0.8f);
                    for (int ring = 0; ring < 2; ring++)
                    {
                        if (Player != null && Vector2.Distance(transform.position, Player.position) < pulseRadius + ring * 2.5f)
                            DamagePlayer(1);
                        yield return new WaitForSeconds(0.5f);
                    }
                    Core.CameraRig2DShaker.Request(0.5f);
                    break;
            }
            yield return new WaitForSeconds(0.3f);
            ExecutingAttack = false;
        }

        private static void DamagePlayer(int amount)
        {
            var player = Core.GameManager.Instance != null ? Core.GameManager.Instance.Player : null;
            if (player == null || player.Health == null) return;
            player.Health.ApplyDamage(new DamageInfo(amount, new Vector2(7f, 5f),
                player.transform.position + Vector3.right, Team.Enemy));
        }
    }
}
