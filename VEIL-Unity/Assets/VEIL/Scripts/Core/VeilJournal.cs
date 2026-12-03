using System.Collections.Generic;

namespace VEIL.Core
{
    /// <summary>
    /// In-game journal: ordered story/memory records, deduplicated and persisted
    /// through SaveData.journalRecords. Auto-records region discovery, boss
    /// encounters and checkpoints; MemoryStone and dialogue triggers add records.
    /// </summary>
    public static class VeilJournal
    {
        private static readonly List<string> Records = new List<string>();
        private static bool _hooked;

        public static IReadOnlyList<string> All => Records;

        /// <summary>Adds a record if new. Returns true when added.</summary>
        public static bool Record(string id, string text)
        {
            HookOnce();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(text)) return false;
            string entry = id + "|" + text;
            if (Records.Contains(entry)) return false;
            Records.Add(entry);
            return true;
        }

        public static void LoadFrom(string[] saved)
        {
            Records.Clear();
            if (saved == null) return;
            foreach (var entry in saved)
                if (!string.IsNullOrEmpty(entry) && !Records.Contains(entry))
                    Records.Add(entry);
        }

        public static string[] ToSaveArray() => Records.ToArray();

        public static void Clear() => Records.Clear();

        private static void HookOnce()
        {
            if (_hooked) return;
            _hooked = true;
            GameEvents.RegionEntered += OnRegionEntered;
            GameEvents.BossEngaged += OnBossEngaged;
            GameEvents.CheckpointReached += OnCheckpoint;
        }

        private static void OnRegionEntered(string sceneName)
        {
            var node = World.VeilRoomGraph.Get(sceneName);
            if (node == null) return;
            string chapter = node.ChapterId.ToUpperInvariant();
            Record("region_" + node.Id, $"{chapter}: The light carries HOSS and ABDO into {node.Id.Replace('_', ' ')}.");
        }

        private static void OnBossEngaged(Bosses.BossBase boss)
        {
            Record("boss_" + boss.name, $"An ancient warden stirs \u2014 {boss.BossTitle} {boss.BossSubtitle} blocks the way.");
        }

        private static void OnCheckpoint(string id)
        {
            Record("checkpoint_" + id, "The light steadies. Progress remembered.");
        }
    }
}
