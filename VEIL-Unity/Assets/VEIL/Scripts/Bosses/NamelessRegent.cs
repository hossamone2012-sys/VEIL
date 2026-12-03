using System.Collections;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// The Nameless Regent — Chapter II boss of the City That Forgot.
    /// A ruler whose name was unmade. Phase I: decree circles + gilded dash.
    /// Phase II: adds unmaking storm (lane erasure) and royal guard cleave.
    /// </summary>
    public class NamelessRegent : BossBase
    {
        [SerializeField] private float decreeRadius = 4.2f;
        [SerializeField] private float dashSpeed = 15f;
        [SerializeField] private float arenaMinX = -12f;
        [SerializeField] private float arenaMaxX = 12f;

        private void Awake()
        {
            bossTitle = "THE NAMELESS REGENT";
            bossSubtitle = "The city forgot him, so he forgot himself — and kept ruling.";
            phases.Clear();
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE I — THE GOLDEN DECREE",
                healthThreshold = 0.5f,
                attackInterval = 2.3f,
                attackIds = new[] { "decree", "dash" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE II — THE UNMAKING",
                healthThreshold = 0f,
                attackInterval = 1.6f,
                speedMultiplier = 1.35f,
                attackIds = new[] { "decree", "dash", "storm", "cleave" }
            });
        }

        protected override IEnumerator ExecuteAttackRoutine(string attackId)
        {
            ExecutingAttack = true;
            switch (attackId)
            {
                case "decree":
                    Telegraph("ROYAL DECREE — leave the marked ground.");
                    yield return new WaitForSeconds(0.6f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < decreeRadius)
                        DamagePlayer(1);
                    break;
                case "dash":
                    Telegraph("GILDED DASH — read the step, then move.");
                    yield return new WaitForSeconds(0.45f);
                    yield return DashRoutine();
                    break;
                case "storm":
                    Telegraph("UNMAKING STORM — the lanes erase everything.");
                    for (int lane = 0; lane < 3; lane++)
                    {
                        yield return new WaitForSeconds(0.45f);
                        if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 5f + lane * 2f)
                            DamagePlayer(1);
                    }
                    break;
                case "cleave":
                    Telegraph("REGAL CLEAVE — wide and close.");
                    yield return new WaitForSeconds(0.5f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < 3.4f)
                        DamagePlayer(2);
                    Core.CameraRig2DShaker.Request(0.3f);
                    break;
            }
            yield return new WaitForSeconds(0.3f);
            ExecutingAttack = false;
        }

        private IEnumerator DashRoutine()
        {
            if (Player == null) yield break;
            int dir = transform.position.x < Player.position.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * dashSpeed, 0f);
            float elapsed = 0f;
            while (elapsed < 0.8f)
            {
                elapsed += Time.fixedDeltaTime;
                if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 1.5f &&
                    Mathf.Abs(Player.position.y - transform.position.y) < 1.7f)
                    DamagePlayer(1);
                yield return new WaitForFixedUpdate();
            }
            Body.linearVelocity = Vector2.zero;
        }

        private static void DamagePlayer(int amount)
        {
            var player = Core.GameManager.Instance != null ? Core.GameManager.Instance.Player : null;
            if (player == null || player.Health == null) return;
            player.Health.ApplyDamage(new DamageInfo(amount, new Vector2(7f, 4f),
                player.transform.position + Vector3.right, Team.Enemy));
        }
    }
}
