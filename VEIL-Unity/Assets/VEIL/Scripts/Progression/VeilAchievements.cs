using System;
using System.Collections.Generic;
using System.IO;

namespace VEIL.Progression
{
    /// <summary>One offline achievement definition.</summary>
    public class AchievementDef
    {
        public string Id;
        public string Title;
        public string Description;
        public bool Secret;
    }

    /// <summary>
    /// Fully offline achievement system. Progress is tracked from GameEvents,
    /// unlocks are deduplicated and persisted to their own JSON file so they
    /// survive New Game+ and save-slot changes. No online account required.
    /// </summary>
    public static class VeilAchievements
    {
        private static readonly AchievementDef[] Defs =
        {
            new AchievementDef { Id = "first_steps", Title = "First Steps", Description = "Enter the Drowned Nave." },
            new AchievementDef { Id = "city_walker", Title = "City Walker", Description = "Discover the City That Forgot." },
            new AchievementDef { Id = "star_gazer", Title = "Star Gazer", Description = "Reach the Hollow Observatory." },
            new AchievementDef { Id = "sea_of_memories", Title = "Sea of Memories", Description = "Cross the Memory Sea." },
            new AchievementDef { Id = "kingdom_shards", Title = "Kingdom of Shards", Description = "Enter the Shattered Kingdom." },
            new AchievementDef { Id = "heart_of_veil", Title = "The Heart", Description = "Stand before the Heart of the Veil." },
            new AchievementDef { Id = "first_blood", Title = "Light Against Dark", Description = "Defeat your first enemy." },
            new AchievementDef { Id = "hunter", Title = "Hunter of Remnants", Description = "Defeat 25 enemies." },
            new AchievementDef { Id = "choir_silenced", Title = "Choir Silenced", Description = "Defeat the Drowned Choir." },
            new AchievementDef { Id = "regent_fallen", Title = "The Nameless Fall", Description = "Defeat the Nameless Regent." },
            new AchievementDef { Id = "warden_dimmed", Title = "Lights Out", Description = "Defeat the Observatory Warden." },
            new AchievementDef { Id = "tide_turned", Title = "Turn the Tide", Description = "Defeat the Memory Tide." },
            new AchievementDef { Id = "heart_released", Title = "What Remains", Description = "Defeat the Heart of the Veil." },
            new AchievementDef { Id = "shard_bearer", Title = "Shard Bearer", Description = "Collect your first Echo Shard." },
            new AchievementDef { Id = "all_shards", Title = "Echo Complete", Description = "Collect all three Echo Shards." },
            new AchievementDef { Id = "remembered", Title = "Remembered", Description = "Record 5 journal memories." },
            new AchievementDef { Id = "bestiary_half", Title = "Scholar of the Veil", Description = "Catalog half of the bestiary." },
            new AchievementDef { Id = "puzzle_mind", Title = "Memory Weaver", Description = "Solve a memory sequence puzzle." },
            new AchievementDef { Id = "wayfarer", Title = "Wayfarer", Description = "Use fast travel for the first time." },
            new AchievementDef { Id = "veil_again", Title = "The Veil Remembers", Description = "Begin New Game+.", Secret = true },
        };

        public static IReadOnlyList<AchievementDef> Definitions => Defs;

        /// <summary>Raised on every new unlock (title). UI toasts subscribe here.</summary>
        public static event Action<AchievementDef> Unlocked;

        private static readonly HashSet<string> UnlockedIds = new HashSet<string>();
        private static int _enemiesDefeated;
        private static bool _hooked;

        private static string MetaPath => Path.Combine(UnityEngine.Application.persistentDataPath, "veil_achievements.json");

        public static bool IsUnlocked(string id) => UnlockedIds.Contains(id);
        public static int UnlockedCount => UnlockedIds.Count;

        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            Load();

            Core.GameEvents.RegionEntered += OnRegion;
            Core.GameEvents.EnemyDefeated += OnEnemyDefeated;
            Core.GameEvents.BossDefeated += OnBossDefeated;
            Core.GameEvents.EchoShardCollected += OnShards;
            Core.GameEvents.CheckpointReached += OnCheckpoint;
            NewGamePlus.Started += OnNgPlus;
            VeilBestiary.EntryRecorded += OnBestiary;
            SequencePuzzle.Solved += OnPuzzle;
            VeilFastTravel.Travelled += OnFastTravel;
        }

        private static void OnRegion(string sceneName)
        {
            var map = new Dictionary<string, string>
            {
                { "Ch1_DrownedNave", "first_steps" },
                { "Ch2_CityThatForgot", "city_walker" },
                { "Ch3_HollowObservatory", "star_gazer" },
                { "Ch4_MemorySea", "sea_of_memories" },
                { "Ch5_ShatteredKingdom", "kingdom_shards" },
                { "Ch6_HeartOfVeil", "heart_of_veil" },
            };
            if (map.TryGetValue(sceneName, out string id)) Unlock(id);
        }

        private static void OnEnemyDefeated(Enemies.EnemyBrain enemy)
        {
            _enemiesDefeated++;
            Unlock("first_blood");
            if (_enemiesDefeated >= 25) Unlock("hunter");
        }

        private static void OnBossDefeated(Bosses.BossBase boss)
        {
            string name = boss.gameObject.name.Replace("(Clone)", string.Empty).Trim();
            var map = new Dictionary<string, string>
            {
                { "DrownedChoir", "choir_silenced" },
                { "NamelessRegent", "regent_fallen" },
                { "ObservatoryWarden", "warden_dimmed" },
                { "MemoryTide", "tide_turned" },
                { "HeartOfVeil", "heart_released" },
            };
            if (map.TryGetValue(name, out string id)) Unlock(id);
        }

        private static void OnShards(int total)
        {
            Unlock("shard_bearer");
            if (total >= 3) Unlock("all_shards");
        }

        private static void OnCheckpoint(string id)
        {
            if (Core.VeilJournal.All.Count >= 5) Unlock("remembered");
        }

        private static void OnBestiary(string entryId)
        {
            if (VeilBestiary.CompletionFraction >= 0.5f) Unlock("bestiary_half");
        }

        private static void OnPuzzle(string puzzleId) => Unlock("puzzle_mind");

        private static void OnFastTravel(string roomId) => Unlock("wayfarer");

        private static void OnNgPlus() => Unlock("veil_again");

        /// <summary>Unlocks (idempotent). Returns true only on the first unlock.</summary>
        public static bool Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || !UnlockedIds.Add(id)) return false;
            foreach (var def in Defs)
            {
                if (def.Id != id) continue;
                Unlocked?.Invoke(def);
                Save();
                return true;
            }
            return false;
        }

        // ---------- persistence ----------

        [Serializable]
        private class MetaFile
        {
            public string[] unlocked = Array.Empty<string>();
            public int enemiesDefeated;
        }

        public static void Save()
        {
            try
            {
                var file = new MetaFile { unlocked = new List<string>(UnlockedIds).ToArray(), enemiesDefeated = _enemiesDefeated };
                File.WriteAllText(MetaPath, JsonCodec.ToJson(file));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"VeilAchievements: save failed — {e.Message}");
            }
        }

        public static void Load()
        {
            UnlockedIds.Clear();
            try
            {
                if (!File.Exists(MetaPath)) return;
                var file = JsonCodec.FromJson<MetaFile>(File.ReadAllText(MetaPath));
                if (file == null) return;
                foreach (var id in file.unlocked) UnlockedIds.Add(id);
                _enemiesDefeated = file.enemiesDefeated;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning($"VeilAchievements: load failed — {e.Message}");
            }
        }

        public static void ResetForTests()
        {
            UnlockedIds.Clear();
            _enemiesDefeated = 0;
        }
    }
}
