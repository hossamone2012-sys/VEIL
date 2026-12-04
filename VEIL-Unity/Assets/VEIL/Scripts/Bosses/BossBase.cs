using System;
using System.Collections.Generic;
using VEIL.Combat;
using UnityEngine;

namespace VEIL.Bosses
{
    /// <summary>
    /// Multi-phase boss framework: phase thresholds, telegraphed attack pattern selection,
    /// phase transition events and defeat handling. Concrete bosses implement attacks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public abstract class BossBase : MonoBehaviour
    {
        [Serializable]
        public class PhaseConfig
        {
            public string phaseName = "PHASE I";
            [Range(0f, 1f)] public float healthThreshold = 0.5f;
            public float attackInterval = 2.2f;
            public float speedMultiplier = 1f;
            public string[] attackIds = Array.Empty<string>();
        }

        [SerializeField] protected List<PhaseConfig> phases = new();
        [SerializeField] protected string bossTitle = "UNKNOWN WARDEN";
        [SerializeField] protected string bossSubtitle = "";
        [Header("Vulnerability Window")]
        [SerializeField] private int vulnerabilityHitThreshold = 6;
        [SerializeField] private float vulnerabilitySeconds = 2.2f;
        [SerializeField] private float vulnerabilityDamageMultiplier = 1.5f;

        public int PhaseIndex { get; protected set; }
        public bool Engaged { get; protected set; }
        public bool IsVulnerable { get; private set; }
        public Health HealthComponent { get; protected set; }
        public string BossTitle => bossTitle;
        public string BossSubtitle => bossSubtitle;
        public PhaseConfig CurrentPhase => phases.Count > 0 ? phases[Mathf.Min(PhaseIndex, phases.Count - 1)] : null;

        protected Rigidbody2D Body;
        protected Transform Player;
        protected float AttackTimer;
        protected bool ExecutingAttack;

        public event Action<int> PhaseEntered;
        public event Action<string> Telegraphed;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            HealthComponent = GetComponent<Health>();
            HealthComponent.SetTeam(Team.Enemy);
            HealthComponent.Died += OnDefeated;
            HealthComponent.Damaged += OnBossDamaged;
            HealthComponent.SetDamageModifier(ApplyVulnerabilityModifier);
            PhaseEntered += OnPhaseAudio;
            if (phases.Count == 0)
            {
                phases.Add(new PhaseConfig { phaseName = "PHASE I", healthThreshold = 0.5f, attackInterval = 2.2f });
                phases.Add(new PhaseConfig { phaseName = "PHASE II", healthThreshold = 0f, attackInterval = 1.6f, speedMultiplier = 1.3f });
            }
        }

        protected virtual void Start()
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) Player = playerObj.transform;
        }

        public virtual void Engage()
        {
            if (Engaged) return;
            Engaged = true;
            PhaseIndex = 0;
            Core.GameEvents.RaiseBossEngaged(this);
            Audio.VeilAudioManager.Play("boss_roar", transform.position);
            Audio.VeilMusicDirector.Instance?.PlayBoss(BossMusicName);
            PhaseEntered?.Invoke(PhaseIndex);
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) Core.VeilTweens.PunchScale(sprite, 0.22f, 0.9f);
            Core.CameraRig2DShaker.Request(0.4f);
        }

        /// <summary>Prefab-derived music key (e.g. "DrownedChoir(Clone)" → "DrownedChoir").</summary>
        private string BossMusicName => gameObject.name.Replace("(Clone)", string.Empty).Trim();

        private void OnPhaseAudio(int phase)
        {
            Audio.VeilAudioManager.Play("boss_phase", transform.position);
        }

        private DamageInfo ApplyVulnerabilityModifier(DamageInfo info)
        {
            return IsVulnerable ? info.Scaled(vulnerabilityDamageMultiplier) : info;
        }

        private void OnBossDamaged(DamageInfo info, int remaining)
        {
            if (!Engaged || IsVulnerable || HealthComponent.IsDead) return;
            _hitsSinceVulnerable++;
            if (_hitsSinceVulnerable >= vulnerabilityHitThreshold) EnterVulnerability();
        }

        private int _hitsSinceVulnerable;
        private float _vulnerabilityTimer;

        private void EnterVulnerability()
        {
            IsVulnerable = true;
            _hitsSinceVulnerable = 0;
            _vulnerabilityTimer = vulnerabilitySeconds;
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) Core.VeilTweens.Flash(sprite, new Color(0.4f, 0.95f, 1f, 1f), vulnerabilitySeconds * 0.4f);
            Core.GameEvents.RaiseBossPhaseChanged(PhaseIndex + 1);
            Telegraphed?.Invoke("VULNERABLE");
        }

        private void TickVulnerability()
        {
            if (!IsVulnerable) return;
            _vulnerabilityTimer -= Time.deltaTime;
            if (_vulnerabilityTimer <= 0f) IsVulnerable = false;
        }

        protected virtual void Update()
        {
            TickVulnerability();
            if (!Engaged || HealthComponent.IsDead) return;
            CheckPhaseTransition();
            if (ExecutingAttack) return;
            AttackTimer -= Time.deltaTime * Mathf.Max(0.01f, CurrentPhase.speedMultiplier);
            if (AttackTimer <= 0f)
            {
                string attack = SelectAttack();
                if (!string.IsNullOrEmpty(attack))
                {
                    StartCoroutine(ExecuteAttackRoutine(attack));
                }
            }
        }

        private void CheckPhaseTransition()
        {
            for (int i = phases.Count - 1; i > PhaseIndex; i--)
            {
                float fraction = HealthComponent.Current / (float)HealthComponent.MaxHealth;
                if (fraction <= phases[i].healthThreshold)
                {
                    PhaseIndex = i;
                    Core.GameEvents.RaiseBossPhaseChanged(i + 1);
                    PhaseEntered?.Invoke(i);
                    Telegraphed?.Invoke(phases[i].phaseName);
                    OnPhaseEntered(i);
                    break;
                }
            }
        }

        protected string SelectAttack()
        {
            var ids = CurrentPhase.attackIds;
            if (ids == null || ids.Length == 0) return null;
            AttackTimer = CurrentPhase.attackInterval;
            return ids[UnityEngine.Random.Range(0, ids.Length)];
        }

        protected abstract System.Collections.IEnumerator ExecuteAttackRoutine(string attackId);

        protected virtual void OnPhaseEntered(int phase) { }

        protected void Telegraph(string text)
        {
            Telegraphed?.Invoke(text);
        }

        protected virtual void OnDefeated()
        {
            Engaged = false;
            Body.linearVelocity = Vector2.zero;
            Audio.VeilAudioManager.Play("boss_defeat", transform.position);
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                Core.VeilTweens.Flash(sprite, new Color(0.9f, 0.97f, 1f, 1f), 1.1f);
                Core.VeilTweens.PunchScale(sprite, 0.3f, 1.2f);
            }
            Core.CameraRig2DShaker.Request(0.55f);
            string sceneName = Core.GameManager.Instance != null && Core.GameManager.Instance.SceneFlow != null
                ? Core.GameManager.Instance.SceneFlow.CurrentSceneName : null;
            var node = World.VeilRoomGraph.Get(sceneName);
            if (node != null && Audio.VeilMusicDirector.Instance != null)
                Audio.VeilMusicDirector.Instance.ReturnToRegionMusic(node.MusicTrack);
            Core.GameEvents.RaiseBossDefeated(this);
        }
    }
}
