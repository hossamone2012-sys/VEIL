using System;
using UnityEngine;
using VEIL.Core;
using VEIL.Save;

namespace VEIL.Progression
{
    /// <summary>
    /// New Game+ — restarts the campaign with a defined carryover set
    /// (shards, journal, bestiary, achievements, discovery) while resetting
    /// transient progression (checkpoint, boss defeat). Enemies become
    /// faster and hit harder via <see cref="EnemyStatMultiplier"/>.
    /// Normal New Game is untouched.
    /// </summary>
    public static class NewGamePlus
    {
        public const float DefaultEnemyStatMultiplier = 1.35f;

        /// <summary>Raised when a NG+ campaign starts.</summary>
        public static event Action Started;

        /// <summary>Applies to enemy patrol/chase speeds and damage while active.</summary>
        public static float EnemyStatMultiplier { get; private set; } = 1f;

        public static bool IsActive => EnemyStatMultiplier > 1f;

        public static void Configure(float multiplier)
        {
            EnemyStatMultiplier = Mathf.Max(1f, multiplier);
        }

        /// <summary>Starts a NG+ run from the current session's progression.</summary>
        public static void StartNewGamePlus()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            int shards = gm.EchoShards;
            string[] journal = Core.VeilJournal.ToSaveArray();
            string[] rooms = new System.Collections.Generic.List<string>(
                GameManager.DiscoveredRegions).ToArray();

            Configure(DefaultEnemyStatMultiplier);
            gm.StartNewGame();
            gm.CarryOverProgression(shards, journal, rooms, ngPlus: true);

            Started?.Invoke();
        }

        /// <summary>Clears NG+ scaling (used by normal New Game and tests).</summary>
        public static void End()
        {
            EnemyStatMultiplier = 1f;
        }

        public static void Restore(float multiplier)
        {
            EnemyStatMultiplier = Mathf.Max(1f, multiplier);
        }
    }
}
