using System;
using System.Collections.Generic;
using System.IO;

namespace VEIL.Progression
{
    /// <summary>One bestiary entry (enemy or boss), sourced from the live gameplay classes.</summary>
    [Serializable]
    public class BestiaryEntry
    {
        public string Id;
        public string Title;
        public string Description;
        public string Region;
        public bool IsBoss;
    }

    /// <summary>
    /// Offline bestiary: records every enemy species and boss the player has
    /// defeated (or engaged), with lore descriptions. Persists to its own JSON
    /// file; survives New Game+.
    /// </summary>
    public static class VeilBestiary
    {
        public static readonly BestiaryEntry[] Entries =
        {
            new BestiaryEntry { Id = "VeilWisp", Title = "Veil Wisp", Region = "Drowned Nave / Last Light", IsBoss = false,
                Description = "A drifting knot of forgotten memory. Hums when it notices light, and answers with pulses of old grief." },
            new BestiaryEntry { Id = "ShardStalker", Title = "Shard Stalker", Region = "Last Light", IsBoss = false,
                Description = "A ground-hunting splinter of the Veil that mirrors its prey's pace before lunging." },
            new BestiaryEntry { Id = "HollowSentinel", Title = "Hollow Sentinel", Region = "Drowned Nave", IsBoss = false,
                Description = "Once a warden of the nave, now hollow armor that guards halls it no longer remembers." },
            new BestiaryEntry { Id = "ForgottenCitizen", Title = "Forgotten Citizen", Region = "City That Forgot", IsBoss = false,
                Description = "The city forgot its people before they forgot themselves. They still queue at doors that no longer open." },
            new BestiaryEntry { Id = "DrownedRemnant", Title = "Drowned Remnant", Region = "Drowned Nave", IsBoss = false,
                Description = "Waterlogged memory given weight. It drags the deep along behind it." },
            new BestiaryEntry { Id = "ObservatoryKeeper", Title = "Observatory Keeper", Region = "Hollow Observatory", IsBoss = false,
                Description = "A caretaker of instruments that chart memories instead of stars." },
            new BestiaryEntry { Id = "MemoryLeech", Title = "Memory Leech", Region = "Memory Sea", IsBoss = false,
                Description = "It feeds on recollection. What it leaves behind is quieter, and less true." },
            new BestiaryEntry { Id = "VeilboundKnight", Title = "Veilbound Knight", Region = "Shattered Kingdom", IsBoss = false,
                Description = "An elite armored hunter, oathbound to a kingdom of broken stone. Cleave wide, strike twice." },
            new BestiaryEntry { Id = "DrownedChoir", Title = "The Drowned Choir", Region = "Drowned Nave", IsBoss = true,
                Description = "Every voice the nave swallowed sings here, in one wet, patient chord." },
            new BestiaryEntry { Id = "ObservatoryWarden", Title = "The Observatory Warden", Region = "Hollow Observatory", IsBoss = true,
                Description = "It kept the sky in order until the sky forgot to move. Now it keeps the instruments instead." },
            new BestiaryEntry { Id = "MemoryTide", Title = "The Memory Tide", Region = "Memory Sea", IsBoss = true,
                Description = "Not a creature — a direction. All the sea's memories flow through it at once." },
            new BestiaryEntry { Id = "NamelessRegent", Title = "The Nameless Regent", Region = "Shattered Kingdom", IsBoss = true,
                Description = "A ruler whose name was the last thing the kingdom lost. The crown still remembers." },
            new BestiaryEntry { Id = "HeartOfVeil", Title = "The Heart of the Veil", Region = "Heart of the Veil", IsBoss = true,
                Description = "The living network's beating core — memory, light, time and consciousness braided together." },
        };

        /// <summary>Raised when a new species/boss is first recorded.</summary>
        public static event Action<string> EntryRecorded;

        private static readonly HashSet<string> Known = new HashSet<string>();
        private static bool _hooked;

        private static string MetaPath => Path.Combine(UnityEngine.Application.persistentDataPath, "veil_bestiary.json");

        public static bool IsKnown(string id) => Known.Contains(id);
        public static int KnownCount => Known.Count;
        public static float CompletionFraction => Entries.Length == 0 ? 0f : (float)Known.Count / Entries.Length;

        public static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            Load();
            Core.GameEvents.EnemyDefeated += OnEnemyDefeated;
            Core.GameEvents.BossEngaged += OnBossEngaged;
        }

        private static void OnEnemyDefeated(Enemies.EnemyBrain enemy)
        {
            string species = enemy.GetType().Name;
            if (species == "EnemyBrain") return;
            Record(species);
        }

        private static void OnBossEngaged(Bosses.BossBase boss)
        {
            Record(boss.gameObject.name.Replace("(Clone)", string.Empty).Trim());
        }

        /// <summary>Records a species/boss as cataloged. Returns true on first discovery.</summary>
        public static bool Record(string id)
        {
            if (string.IsNullOrEmpty(id) || !Known.Add(id)) return false;
            EntryRecorded?.Invoke(id);
            Save();
            return true;
        }

        [Serializable]
        private class MetaFile
        {
            public string[] known = Array.Empty<string>();
        }

        public static void Save()
        {
            try { File.WriteAllText(MetaPath, JsonCodec.ToJson(new MetaFile { known = new List<string>(Known).ToArray() })); }
            catch (Exception e) { UnityEngine.Debug.LogWarning($"VeilBestiary: save failed — {e.Message}"); }
        }

        public static void Load()
        {
            Known.Clear();
            try
            {
                if (!File.Exists(MetaPath)) return;
                var file = JsonCodec.FromJson<MetaFile>(File.ReadAllText(MetaPath));
                if (file == null) return;
                foreach (var id in file.known) Known.Add(id);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning($"VeilBestiary: load failed — {e.Message}"); }
        }

        public static void ResetForTests() => Known.Clear();
    }
}
