using System;
using System.Collections.Generic;
using VEIL.Core;

namespace VEIL.Progression
{
    /// <summary>
    /// Quest log for VEIL's campaign. The main chain mirrors the eight authored
    /// segments and auto-advances on region discovery; optional quests track
    /// side goals (shards, bestiary, secrets). All state persists in SaveData.
    /// </summary>
    public static class VeilQuestLog
    {
        public sealed class QuestDef
        {
            public string Id;
            public string Title;
            public string Description;
            public bool IsMain;
            public string RegionTrigger;
        }

        public static event Action<QuestDef> QuestActivated;
        public static event Action<QuestDef> QuestCompleted;

        private static readonly QuestDef[] Definitions =
        {
            new QuestDef { Id = "main_prologue", IsMain = true, RegionTrigger = "Prologue_LastLight",
                Title = "Last Light", Description = "Carry the last light through the drowned shore and find the way into the Veil." },
            new QuestDef { Id = "main_ch1", IsMain = true, RegionTrigger = "Ch1_DrownedNave",
                Title = "The Drowned Nave", Description = "Descend into the flooded nave. Learn what the water remembers." },
            new QuestDef { Id = "main_ch2", IsMain = true, RegionTrigger = "Ch2_CityThatForgot",
                Title = "The City That Forgot", Description = "Walk the streets that erased their own names. Restore a forgotten memory." },
            new QuestDef { Id = "main_ch3", IsMain = true, RegionTrigger = "Ch3_HollowObservatory",
                Title = "The Hollow Observatory", Description = "Climb the observatory and face the Warden that catalogs the living." },
            new QuestDef { Id = "main_ch4", IsMain = true, RegionTrigger = "Ch4_MemorySea",
                Title = "The Memory Sea", Description = "Cross the sea of kept memories. Find HOSS and ABDO's shared past." },
            new QuestDef { Id = "main_ch5", IsMain = true, RegionTrigger = "Ch5_ShatteredKingdom",
                Title = "The Shattered Kingdom", Description = "Enter the broken kingdom and confront the Nameless Regent." },
            new QuestDef { Id = "main_ch6", IsMain = true, RegionTrigger = "Ch6_HeartOfVeil",
                Title = "Heart of the Veil", Description = "Reach the living core of the network and decide what remains." },
            new QuestDef { Id = "main_epilogue", IsMain = true, RegionTrigger = "Epilogue_WhatRemains",
                Title = "What Remains", Description = "Live with what the Veil kept, and what it let go." },
            new QuestDef { Id = "opt_shardbearer", IsMain = false,
                Title = "Shardbearer", Description = "Gather 10 Echo Shards from the hidden places of the Veil." },
            new QuestDef { Id = "opt_lorekeeper", IsMain = false,
                Title = "Lorekeeper", Description = "Record every region of the Veil in the journal." },
        };

        private static readonly HashSet<string> Active = new HashSet<string>();
        private static readonly HashSet<string> Done = new HashSet<string>();
        private static bool _hooked;

        public static IReadOnlyCollection<string> ActiveQuests => Active;
        public static IReadOnlyCollection<string> CompletedQuests => Done;

        public static QuestDef Get(string id)
        {
            foreach (var def in Definitions) if (def.Id == id) return def;
            return null;
        }

        public static bool IsActive(string id) => Active.Contains(id);
        public static bool IsDone(string id) => Done.Contains(id);

        /// <summary>Activates a quest. Returns false if unknown or already tracked/done.</summary>
        public static bool Activate(string id)
        {
            var def = Get(id);
            if (def == null || Done.Contains(id) || !Active.Add(id)) return false;
            QuestActivated?.Invoke(def);
            return true;
        }

        /// <summary>Completes a tracked quest. Returns false if unknown or not tracked.</summary>
        public static bool Complete(string id)
        {
            var def = Get(id);
            if (def == null || !Active.Remove(id) || !Done.Add(id)) return false;
            Core.VeilJournal.Record("quest_" + id, def.Title + " \u2014 " + def.Description);
            QuestCompleted?.Invoke(def);
            return true;
        }

        /// <summary>Main-quest auto-advance driven by region discovery: arriving in a
        /// region activates its main quest and closes any earlier active main quests.</summary>
        private static void OnRegionEntered(string roomId)
        {
            foreach (var def in Definitions)
            {
                if (!def.IsMain) continue;
                if (def.RegionTrigger == roomId) Activate(def.Id);
                else if (Active.Contains(def.Id)) Complete(def.Id);
            }
        }

        /// <summary>Subscribes quest automation to world events (idempotent).</summary>
        public static void EnsureHooked() => Hook();

        private static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            GameEvents.RegionEntered += OnRegionEntered;
            GameEvents.EchoShardCollected += count =>
            {
                if (count >= 10) Complete("opt_shardbearer");
                else Activate("opt_shardbearer");
            };
            GameEvents.RegionEntered += _ =>
            {
                if (GameManager.DiscoveredRegions.Count >= 8) Complete("opt_lorekeeper");
            };
        }

        public static string[] ActiveIds() => ToArray(Active);
        public static string[] DoneIds() => ToArray(Done);

        public static void LoadFrom(string[] active, string[] done)
        {
            Active.Clear();
            Done.Clear();
            if (active != null) foreach (var id in active) if (Get(id) != null) Active.Add(id);
            if (done != null) foreach (var id in done) if (Get(id) != null) Done.Add(id);
        }

        public static void ResetForTests()
        {
            Active.Clear();
            Done.Clear();
            _hooked = false;
            QuestActivated = null;
            QuestCompleted = null;
        }

        private static string[] ToArray(HashSet<string> set)
        {
            var arr = new string[set.Count];
            set.CopyTo(arr);
            return arr;
        }
    }
}
