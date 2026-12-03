using System.Collections;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// The Observatory Warden — Chapter III boss. Guards the star-maps of the Hollow Observatory.
    /// Phase I: rift ring + horizontal charge. Phase II: adds nightfall pulse and starfall waves.
    /// </summary>
    public class ObservatoryWarden : BossBase
    {
        [Header("Attacks")]
        [SerializeField] private float ringRadiusPhase1 = 5.2f;
        [SerializeField] private float ringRadiusPhase2 = 6.8f;
        [SerializeField] private float chargeSpeed = 14f;
        [SerializeField] private float pulseRadius = 9f;
        [SerializeField] private int starfallWavesPhase2 = 2;
        [SerializeField] private float arenaMinX = -12f;
        [SerializeField] private float arenaMaxX = 12f;

        private void Awake()
        {
            bossTitle = "THE OBSERVATORY WARDEN";
            bossSubtitle = "Keeper of the star-maps, blind to every truth but the last one.";
            phases.Clear();
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE I — CLEAR NIGHT",
                healthThreshold = 0.5f,
                attackInterval = 2.4f,
                attackIds = new[] { "rift_ring", "charge" }
            });
            phases.Add(new PhaseConfig
            {
                phaseName = "PHASE II — THE LENS SHATTERS",
                healthThreshold = 0f,
                attackInterval = 1.7f,
                speedMultiplier = 1.25f,
                attackIds = new[] { "rift_ring", "charge", "nightfall", "starfall" }
            });
        }

        protected override IEnumerator ExecuteAttackRoutine(string attackId)
        {
            ExecutingAttack = true;
            float ringRadius = PhaseIndex == 0 ? ringRadiusPhase1 : ringRadiusPhase2;
            switch (attackId)
            {
                case "rift_ring":
                    Telegraph("RIFT RING — move beyond the expanding ring.");
                    yield return new WaitForSeconds(0.55f);
                    DamageRing(transform.position, ringRadius, 1);
                    break;
                case "charge":
                    Telegraph("VOID CHARGE — avoid the horizontal rush.");
                    yield return new WaitForSeconds(0.45f);
                    yield return ChargeRoutine();
                    break;
                case "nightfall":
                    Telegraph("NIGHTFALL — keep moving away from the pulse.");
                    yield return new WaitForSeconds(0.6f);
                    if (Player != null && Vector2.Distance(transform.position, Player.position) < pulseRadius)
                        DamagePlayer(1);
                    break;
                case "starfall":
                    Telegraph("STARFALL — watch for the second wave.");
                    yield return new WaitForSeconds(0.5f);
                    for (int wave = 0; wave < Mathf.Max(1, starfallWavesPhase2); wave++)
                    {
                        if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 4.5f)
                            DamagePlayer(1);
                        yield return new WaitForSeconds(0.5f);
                    }
                    break;
            }
            yield return new WaitForSeconds(0.35f);
            ExecutingAttack = false;
        }

        private IEnumerator ChargeRoutine()
        {
            if (Player == null) yield break;
            int dir = transform.position.x < Player.position.x ? 1 : -1;
            float traveled = 0f;
            float limit = Mathf.Abs(arenaMaxX - arenaMinX);
            Body.linearVelocity = new Vector2(dir * chargeSpeed, 0f);
            while (traveled < limit && Body.linearVelocity.x != 0f)
            {
                traveled += Mathf.Abs(Body.linearVelocity.x) * Time.fixedDeltaTime;
                if (Player != null && Mathf.Abs(Player.position.x - transform.position.x) < 1.4f
                    && Mathf.Abs(Player.position.y - transform.position.y) < 1.6f)
                {
                    DamagePlayer(1);
                }
                yield return new WaitForFixedUpdate();
            }
            Body.linearVelocity = Vector2.zero;
        }

        private void DamageRing(Vector2 origin, float radius, int damage)
        {
            if (Player != null && Vector2.Distance(origin, Player.position) < radius)
            {
                DamagePlayer(damage);
            }
            Core.CameraRig2DShaker.Request(0.25f);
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
