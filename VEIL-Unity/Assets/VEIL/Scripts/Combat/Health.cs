using System;
using UnityEngine;

namespace VEIL.Combat
{
    /// <summary>Health with invulnerability window, knockback and death event.</summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private float invulnerabilitySeconds = 0.8f;
        [SerializeField] private Team team = Team.Neutral;

        public int MaxHealth => maxHealth;
        public int Current { get; private set; }
        public Team Team => team;
        public bool IsInvulnerable { get; private set; }
        public bool IsDead => Current <= 0;

        public event Action<DamageInfo, int> Damaged;
        public event Action<int> Healed;
        public event Action Died;
        public event Action InvulnerabilityEnded;

        private readonly System.Collections.Generic.Dictionary<DamageType, float> _typeMultipliers
            = new System.Collections.Generic.Dictionary<DamageType, float>();
        private System.Func<DamageInfo, DamageInfo> _damageModifier;
        private float _invulnTimer;

        /// <summary>Sets a per-type damage multiplier (e.g. 1.5 = weak to Echo).</summary>
        public void SetTypeMultiplier(DamageType type, float multiplier)
        {
            _typeMultipliers[type] = Mathf.Clamp(multiplier, 0f, 10f);
        }

        /// <summary>Optional state-driven modifier (e.g. boss vulnerability windows).</summary>
        public void SetDamageModifier(System.Func<DamageInfo, DamageInfo> modifier)
        {
            _damageModifier = modifier;
        }

        private void Awake()
        {
            if (Current == 0) Current = maxHealth;
        }

        public void SetMaxHealth(int value)
        {
            maxHealth = Mathf.Max(1, value);
            Current = Mathf.Clamp(Current == 0 ? maxHealth : Current, 1, maxHealth);
        }

        public void SetTeam(Team value) => team = value;

        public void RestoreFull() => Current = maxHealth;

        public bool ApplyDamage(DamageInfo info)
        {
            if (IsDead || IsInvulnerable) return false;
            if (info.SourceTeam == team) return false;
            var modified = _damageModifier != null ? _damageModifier(info) : info;
            if (_typeMultipliers.TryGetValue(modified.Type, out float multiplier) &&
                !Mathf.Approximately(multiplier, 1f))
            {
                modified = modified.Scaled(multiplier);
            }
            Current = Mathf.Max(0, Current - Mathf.Max(1, modified.Amount));
            Damaged?.Invoke(modified, Current);
            if (Current <= 0)
            {
                Died?.Invoke();
            }
            else if (invulnerabilitySeconds > 0f)
            {
                IsInvulnerable = true;
                _invulnTimer = invulnerabilitySeconds;
            }
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            int before = Current;
            Current = Mathf.Min(maxHealth, Current + amount);
            if (Current != before) Healed?.Invoke(Current - before);
        }

        private void Update()
        {
            if (!IsInvulnerable) return;
            _invulnTimer -= Time.deltaTime;
            if (_invulnTimer <= 0f)
            {
                IsInvulnerable = false;
                InvulnerabilityEnded?.Invoke();
            }
        }
    }
}
