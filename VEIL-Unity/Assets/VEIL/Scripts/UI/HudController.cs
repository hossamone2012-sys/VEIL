using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>HUD: health pips, echo shard count, objective text, boss bar, ability cooldowns.</summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private Text healthLabel;
        [SerializeField] private Text shardsLabel;
        [SerializeField] private Text objectiveLabel;
        [SerializeField] private Text abilityLabel;
        [SerializeField] private Text energyLabel;
        [SerializeField] private Slider bossBar;
        [SerializeField] private Text bossNameLabel;

        private void OnEnable()
        {
            Core.GameEvents.BossEngaged += OnBossEngaged;
            Core.GameEvents.BossDefeated += OnBossDefeated;
            Core.GameEvents.BossPhaseChanged += OnBossPhase;
        }

        private void OnDisable()
        {
            Core.GameEvents.BossEngaged -= OnBossEngaged;
            Core.GameEvents.BossDefeated -= OnBossDefeated;
            Core.GameEvents.BossPhaseChanged -= OnBossPhase;
        }

        private void Update()
        {
            var gm = Core.GameManager.Instance;
            if (gm == null) return;

            if (healthLabel != null && gm.Player != null && gm.Player.Health != null)
            {
                var h = gm.Player.Health;
                var sb = new StringBuilder();
                for (int i = 0; i < h.MaxHealth; i++) sb.Append(i < h.Current ? "◆" : "◇");
                healthLabel.text = sb.ToString();
            }
            if (shardsLabel != null) shardsLabel.text = gm.EchoShards + " / 3";
            if (objectiveLabel != null) objectiveLabel.text = gm.Objective;
            if (energyLabel != null && gm.Player != null)
            {
                var energy = gm.Player.GetComponent<Player.PlayerEnergy>();
                if (energy != null)
                {
                    int pips = Mathf.RoundToInt(energy.Fraction * 8f);
                    var esb = new StringBuilder();
                    for (int i = 0; i < 8; i++) esb.Append(i < pips ? "\u25ac" : "\u2500");
                    energyLabel.text = esb.ToString();
                }
            }
            if (abilityLabel != null && bossBar != null && bossBar.gameObject.activeSelf)
            {
                var boss = FindFirstObjectByType<Bosses.BossBase>();
                if (boss != null && boss.HealthComponent != null)
                {
                    bossBar.maxValue = boss.HealthComponent.MaxHealth;
                    bossBar.value = boss.HealthComponent.Current;
                }
            }
        }

        private void OnBossEngaged(Bosses.BossBase boss)
        {
            if (bossBar != null) bossBar.gameObject.SetActive(true);
            if (bossNameLabel != null) bossNameLabel.text = boss.BossTitle;
        }

        private void OnBossDefeated(Bosses.BossBase boss)
        {
            if (bossBar != null) bossBar.gameObject.SetActive(false);
        }

        private void OnBossPhase(int phase)
        {
            if (bossNameLabel != null) bossNameLabel.text = "PHASE " + phase;
            Core.CameraRig2DShaker.Request(0.4f);
        }
    }
}
