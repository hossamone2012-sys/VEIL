using System.Collections.Generic;
using UnityEngine;

namespace VEIL.World
{
    public enum VeilRoomType
    {
        Normal,
        Entrance,
        Exit,
        Boss,
        Secret,
        Puzzle,
        Checkpoint,
        Story,
        Cinematic,
        Ability,
    }

    /// <summary>One authored room in the VEIL world graph. Each maps 1:1 to a scene.</summary>
    public class VeilRoomNode
    {
        public string Id;          // scene name
        public string ChapterId;   // prologue, ch1..ch6, epilogue
        public string RegionKey;   // music/ambience key (prologue, nave, city, ...)
        public VeilRoomType Type;
        public string[] Neighbors = System.Array.Empty<string>();
        public string MusicTrack;  // director track key (empty = region key)
        public string AmbienceClip;
        public string Boss;
    }

    /// <summary>
    /// The authored, intentionally-designed Metroidvania world topology. Progression
    /// gates are enforced by ability checks in gameplay; the graph describes the
    /// physical connectivity and drives discovery, map and music.
    /// </summary>
    public static class VeilRoomGraph
    {
        public static readonly VeilRoomNode[] Rooms =
        {
            new VeilRoomNode
            {
                Id = "Prologue_LastLight", ChapterId = "prologue", RegionKey = "prologue",
                Type = VeilRoomType.Entrance, Neighbors = new[] { "Ch1_DrownedNave" },
                MusicTrack = "prologue", AmbienceClip = "amb_prologue", Boss = null,
            },
            new VeilRoomNode
            {
                Id = "Ch1_DrownedNave", ChapterId = "ch1", RegionKey = "nave",
                Type = VeilRoomType.Normal, Neighbors = new[] { "Prologue_LastLight", "Ch2_CityThatForgot" },
                MusicTrack = "nave", AmbienceClip = "amb_nave", Boss = null,
            },
            new VeilRoomNode
            {
                Id = "Ch2_CityThatForgot", ChapterId = "ch2", RegionKey = "city",
                Type = VeilRoomType.Normal, Neighbors = new[] { "Ch1_DrownedNave", "Ch3_HollowObservatory" },
                MusicTrack = "city", AmbienceClip = "amb_city", Boss = null,
            },
            new VeilRoomNode
            {
                Id = "Ch3_HollowObservatory", ChapterId = "ch3", RegionKey = "observatory",
                Type = VeilRoomType.Normal, Neighbors = new[] { "Ch2_CityThatForgot", "Ch4_MemorySea" },
                MusicTrack = "observatory", AmbienceClip = "amb_observatory", Boss = "ObservatoryWarden",
            },
            new VeilRoomNode
            {
                Id = "Ch4_MemorySea", ChapterId = "ch4", RegionKey = "memorysea",
                Type = VeilRoomType.Normal, Neighbors = new[] { "Ch3_HollowObservatory", "Ch5_ShatteredKingdom" },
                MusicTrack = "memorysea", AmbienceClip = "amb_memorysea", Boss = "MemoryTide",
            },
            new VeilRoomNode
            {
                Id = "Ch5_ShatteredKingdom", ChapterId = "ch5", RegionKey = "kingdom",
                Type = VeilRoomType.Normal, Neighbors = new[] { "Ch4_MemorySea", "Ch6_HeartOfVeil" },
                MusicTrack = "kingdom", AmbienceClip = "amb_kingdom", Boss = "NamelessRegent",
            },
            new VeilRoomNode
            {
                Id = "Ch6_HeartOfVeil", ChapterId = "ch6", RegionKey = "heart",
                Type = VeilRoomType.Boss, Neighbors = new[] { "Ch5_ShatteredKingdom", "Epilogue_WhatRemains" },
                MusicTrack = "heart", AmbienceClip = "amb_heart", Boss = "HeartOfVeil",
            },
            new VeilRoomNode
            {
                Id = "Epilogue_WhatRemains", ChapterId = "epilogue", RegionKey = "prologue",
                Type = VeilRoomType.Story, Neighbors = new[] { "Ch6_HeartOfVeil" },
                MusicTrack = "epilogue", AmbienceClip = "amb_prologue", Boss = null,
            },
        };

        private static Dictionary<string, VeilRoomNode> _byId;

        public static IReadOnlyDictionary<string, VeilRoomNode> Index
        {
            get
            {
                if (_byId == null)
                {
                    var map = new Dictionary<string, VeilRoomNode>();
                    foreach (var room in Rooms)
                        if (!string.IsNullOrEmpty(room.Id) && !map.ContainsKey(room.Id))
                            map[room.Id] = room;
                    _byId = map;
                }
                return _byId;
            }
        }

        public static VeilRoomNode Get(string roomId) =>
            roomId != null && Index.TryGetValue(roomId, out var node) ? node : null;

        public static bool AreConnected(string a, string b)
        {
            var na = Get(a);
            if (na == null) return false;
            foreach (var n in na.Neighbors)
                if (n == b) return true;
            return false;
        }

        /// <summary>Pure validation: duplicate ids, dangling neighbor links, self-links, missing metadata.</summary>
        public static List<string> Validate()
        {
            var errors = new List<string>();
            var seen = new HashSet<string>();
            foreach (var room in Rooms)
            {
                if (string.IsNullOrEmpty(room.Id) || !seen.Add(room.Id))
                {
                    errors.Add($"Duplicate or empty room id: '{room.Id}'");
                    continue;
                }
                if (string.IsNullOrEmpty(room.RegionKey)) errors.Add($"Room '{room.Id}' has no region key");
                if (string.IsNullOrEmpty(room.MusicTrack)) errors.Add($"Room '{room.Id}' has no music track");
                foreach (var neighbor in room.Neighbors)
                {
                    if (neighbor == room.Id) errors.Add($"Room '{room.Id}' links to itself");
                    else if (Get(neighbor) == null) errors.Add($"Room '{room.Id}' links to unknown room '{neighbor}'");
                    else if (!AreConnected(neighbor, room.Id))
                        errors.Add($"Connection '{room.Id}' -> '{neighbor}' is one-way (neighbor does not link back)");
                }
            }
            return errors;
        }

        /// <summary>Room entered at runtime: registers discovery, returns the node (null outside the graph).</summary>
        public static VeilRoomNode OnRoomEntered(string sceneName)
        {
            var node = Get(sceneName);
            if (node == null) return null;
            if (Core.GameManager.Instance != null) Core.GameManager.Instance.RegisterRegionDiscovery(sceneName);
            return node;
        }
    }
}
