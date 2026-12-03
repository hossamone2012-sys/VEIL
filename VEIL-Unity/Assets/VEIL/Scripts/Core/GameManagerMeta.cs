using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Core
{
    public partial class GameManager
    {
        public static VEIL.Player.CharacterKind SelectedCharacter { get; set; } =
            VEIL.Player.CharacterKind.HOSS;

        public static readonly HashSet<string> DiscoveredRegions = new HashSet<string>();

        private void RegisterRegionDiscovery(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || sceneName == "Bootstrap") return;
            if (DiscoveredRegions.Add(sceneName))
                Core.GameEvents.RaiseRegionEntered(sceneName);
        }
    }
}
