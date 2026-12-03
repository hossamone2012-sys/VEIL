using UnityEngine;

namespace VEIL.Abilities
{
    /// <summary>Base class for character abilities with cooldowns.</summary>
    public abstract class AbilityBase : MonoBehaviour
    {
        [SerializeField] protected float cooldown = 6f;
        [SerializeField] protected string abilityId = "ability";

        public float CooldownRemaining { get; protected set; }
        public string AbilityId => abilityId;
        public bool IsReady => CooldownRemaining <= 0f;

        public bool TryActivate(Player.VeilPlayer player)
        {
            if (!IsReady) return false;
            if (!OnActivate(player)) return false;
            CooldownRemaining = cooldown;
            return true;
        }

        protected abstract bool OnActivate(Player.VeilPlayer player);

        protected virtual void Update()
        {
            if (CooldownRemaining > 0f) CooldownRemaining -= Time.deltaTime;
        }
    }
}
