using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Core
{
    public partial class GameManager
    {
        public static VEIL.Player.CharacterKind SelectedCharacter { get; set; } =
            VEIL.Player.CharacterKind.HOSS;

        public static readonly HashSet<string> DiscoveredRegions = new HashSet<string>();

        /// <summary>Restores discovery state from a save file.</summary>
        public static void RestoreDiscoveredRooms(string[] rooms)
        {
            DiscoveredRegions.Clear();
            if (rooms == null) return;
            foreach (var room in rooms)
                if (!string.IsNullOrEmpty(room)) DiscoveredRegions.Add(room);
        }

        public void RegisterRegionDiscovery(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || sceneName == "Bootstrap") return;
            if (DiscoveredRegions.Add(sceneName))
                Core.GameEvents.RaiseRegionEntered(sceneName);
        }
    }
}
