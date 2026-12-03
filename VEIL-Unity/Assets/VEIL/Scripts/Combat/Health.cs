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

        private float _invulnTimer;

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
            Current = Mathf.Max(0, Current - Mathf.Max(1, info.Amount));
            Damaged?.Invoke(info, Current);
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
