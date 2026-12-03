using System.Collections;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// The Drowned Choir — Chapter I boss of the Drowned Nave.
    /// Phase I: drowning bells + tide sweep. Phase II: hymn of the deep (double rings) and surge charges.
    /// </summary>
    public class DrownedChoir : BossBase
    {
        [SerializeField] private float bellRadius = 5.5f;
        [SerializeField] private float sweepSpeed = 11f;
        [SerializeField] private float arenaMinX = -12f;
        [SerializeField] private float arenaMaxX = 12f;

        private void Awake()
        {
            bossTitle = "THE DROWNED CHOIR";
            bossSubtitle = "A congregation that kept singing as the water rose.";
            phases.Clear();
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE I — DROWNING BELLS",
                healthThreshold = 0.5f,
                attackInterval = 2.5f,
                attackIds = new[] { "bells", "sweep" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE II — HYMN OF THE DEEP",
                healthThreshold = 0f,
                attackInterval = 1.8f,
                speedMultiplier = 1.3f,
                attackIds = new[] { "bells", "sweep", "hymn", "surge" }
            });
        }

        protected override IEnumerator ExecuteAttackRoutine(string attackId)
        {
            ExecutingAttack = true;
            switch (attackId)
            {
                case "bells":
                    Telegraph("DROWNING BELLS — step out of the ringing circles.");
                    yield return new WaitForSeconds(0.55f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < bellRadius)
                        DamagePlayer(1);
                    Core.CameraRig2DShaker.Request(0.25f);
                    break;
                case "sweep":
                    Telegraph("TIDE SWEEP — jump the rising water.");
                    yield return new WaitForSeconds(0.5f);
                    if (Player != null && Player.position.y - transform.position.y < 2.5f &&
                        Mathf.Abs(Player.position.x - transform.position.x) < arenaMaxX)
                        DamagePlayer(1);
                    break;
                case "hymn":
                    Telegraph("HYMN OF THE DEEP — two rings, back to back.");
                    for (int i = 0; i < 2; i++)
                    {
                        yield return new WaitForSeconds(0.5f);
                        if (Player != null && Vector2.Distance(transform.position, Player.position) < bellRadius + 1.5f)
                            DamagePlayer(1);
                    }
                    break;
                case "surge":
                    Telegraph("SURGE — the choir rushes the current.");
                    yield return new WaitForSeconds(0.45f);
                    yield return SurgeRoutine();
                    break;
            }
            yield return new WaitForSeconds(0.35f);
            ExecutingAttack = false;
        }

        private IEnumerator SurgeRoutine()
        {
            if (Player == null) yield break;
            int dir = transform.position.x < Player.position.x ? 1 : -1;
            Body.linearVelocity = new Vector2(dir * sweepSpeed, 0f);
            float elapsed = 0f;
            while (elapsed < 1.1f)
            {
                elapsed += Time.fixedDeltaTime;
                if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 1.6f &&
                    Mathf.Abs(Player.position.y - transform.position.y) < 1.8f)
                    DamagePlayer(1);
                yield return new WaitForFixedUpdate();
            }
            Body.linearVelocity = Vector2.zero;
        }

        private static void DamagePlayer(int amount)
        {
            var player = Core.GameManager.Instance != null ? Core.GameManager.Instance.Player : null;
            if (player == null || player.Health == null) return;
            player.Health.ApplyDamage(new DamageInfo(amount, new Vector2(6f, 4f),
                player.transform.position + Vector3.right, Team.Enemy));
        }
    }
}
