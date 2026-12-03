using UnityEngine;

namespace VEIL.Combat
{
    public enum Team
    {
        Player,
        Enemy,
        Neutral
    }

    /// <summary>Immutable description of a damage event.</summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 Knockback;
        public readonly Vector2 SourcePosition;
        public readonly Team SourceTeam;
        public readonly int SourceId;

        public DamageInfo(int amount, Vector2 knockback, Vector2 sourcePosition, Team sourceTeam, int sourceId = 0)
        {
            Amount = amount;
            Knockback = knockback;
            SourcePosition = sourcePosition;
            SourceTeam = sourceTeam;
            SourceId = sourceId;
        }

        public DamageInfo Scaled(float multiplier)
        {
            return new DamageInfo(Mathf.Max(1, Mathf.RoundToInt(Amount * multiplier)),
                Knockback, SourcePosition, SourceTeam, SourceId);
        }
    }
}
