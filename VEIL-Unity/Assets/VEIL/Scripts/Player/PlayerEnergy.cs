using System;
using UnityEngine;

namespace VEIL.Player
{
    /// <summary>
    /// Regenerating energy pool spent by dash and abilities. Attached to every
    /// VeilPlayer; full by default so existing movement flows are unchanged
    /// except when abilities are spammed.
    /// </summary>
    public class PlayerEnergy : MonoBehaviour
    {
        [SerializeField] private float maxEnergy = 100f;
        [SerializeField] private float regenPerSecond = 26f;
        [SerializeField] private float dashCost = 18f;

        public float Current { get; private set; }
        public float Max => maxEnergy;
        public float Fraction => maxEnergy > 0f ? Current / maxEnergy : 0f;

        public event Action<float> EnergyChanged;

        private void Awake() => Current = maxEnergy;

        private void Update() => Regen(Time.deltaTime);

        public void Regen(float dt)
        {
            if (Current >= maxEnergy) return;
            Current = Mathf.Min(maxEnergy, Current + regenPerSecond * Mathf.Max(0f, dt));
            EnergyChanged?.Invoke(Current);
        }

        public bool CanAfford(float cost) => Current >= cost;

        /// <summary>Attempts to spend; returns false (and spends nothing) if short.</summary>
        public bool TrySpend(float cost)
        {
            if (cost < 0f || Current < cost) return false;
            Current -= cost;
            EnergyChanged?.Invoke(Current);
            return true;
        }

        public bool TrySpendDash() => TrySpend(dashCost);

        public void Refill(float amount)
        {
            if (amount <= 0f) return;
            Current = Mathf.Min(maxEnergy, Current + amount);
            EnergyChanged?.Invoke(Current);
        }

        public void SetMaxEnergy(float value)
        {
            maxEnergy = Mathf.Max(1f, value);
            Current = Mathf.Min(Current, maxEnergy);
            EnergyChanged?.Invoke(Current);
        }
    }
}
