using UnityEngine;

namespace VEIL.Player
{
    public enum CharacterKind
    {
        HOSS,
        ABDO
    }

    /// <summary>Identity and base stats for a playable character.</summary>
    [CreateAssetMenu(fileName = "CharacterProfile", menuName = "VEIL/Character Profile")]
    public class CharacterProfile : ScriptableObject
    {
        [Header("Identity")]
        public CharacterKind kind = CharacterKind.HOSS;
        public string displayName = "HOSS";
        [ColorUsage(false)] public Color silhouetteColor = new Color(0.35f, 0.85f, 1f);
        [ColorUsage(false)] public Color accentColor = new Color(1f, 0.9f, 0.5f);

        [Header("Base Stats")]
        public int maxHealth = 5;
        public float runSpeed = 7.5f;
        public float attackDamage = 1;
        public float abilityCooldown = 6f;

        public static CharacterProfile Default(CharacterKind kind)
        {
            var profile = CreateInstance<CharacterProfile>();
            profile.kind = kind;
            if (kind == CharacterKind.HOSS)
            {
                profile.displayName = "HOSS";
                profile.silhouetteColor = new Color(0.35f, 0.85f, 1f);
                profile.accentColor = new Color(1f, 0.92f, 0.55f);
            }
            else
            {
                profile.displayName = "ABDO";
                profile.silhouetteColor = new Color(0.75f, 0.55f, 1f);
                profile.accentColor = new Color(0.55f, 1f, 0.85f);
            }
            return profile;
        }
    }
}
