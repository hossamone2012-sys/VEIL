using System;
using VEIL.Core;

namespace VEIL.Progression
{
    /// <summary>
    /// Fast travel over the authored room graph. Extends VeilRoomGraph without
    /// duplicating it: only discovered, non-current rooms with a valid graph node
    /// may be reached, and never while a boss fight or loading transition is active.
    /// </summary>
    public static class VeilFastTravel
    {
        /// <summary>Raised after a travel command is accepted; carries the destination room id.</summary>
        public static event Action<string> Travelled;

        public static FastTravelCheck LastCheck { get; private set; } = FastTravelCheck.Ok;

        /// <summary>Pure validation used by both TryTravel and the map UI.</summary>
        public static FastTravelCheck Check(string roomId)
        {
            if (string.IsNullOrEmpty(roomId)) return FastTravelCheck.InvalidRoom;
            var node = World.VeilRoomGraph.Get(roomId);
            if (node == null) return FastTravelCheck.InvalidRoom;
            if (!GameManager.DiscoveredRegions.Contains(roomId)) return FastTravelCheck.NotDiscovered;

            var gm = GameManager.Instance;
            if (gm == null || gm.SceneFlow == null) return FastTravelCheck.NoGameSession;
            if (gm.SceneFlow.CurrentSceneName == roomId) return FastTravelCheck.AlreadyHere;
            if (gm.SceneFlow.IsLoading) return FastTravelCheck.LoadingInProgress;
            if (gm.State.Current == GameStateId.BossFight) return FastTravelCheck.BlockedByBossFight;
            if (gm.State.Current != GameStateId.Playing && gm.State.Current != GameStateId.Paused)
                return FastTravelCheck.BlockedByGameState;
            return FastTravelCheck.Ok;
        }

        /// <summary>Attempts to fast travel to a discovered room. Returns true if the travel began.</summary>
        public static bool TryTravel(string roomId)
        {
            LastCheck = Check(roomId);
            if (LastCheck != FastTravelCheck.Ok) return false;

            var gm = GameManager.Instance;
            if (gm.State.Current == GameStateId.Paused) gm.Resume();
            gm.SceneFlow.LoadScene(roomId);
            Travelled?.Invoke(roomId);
            return true;
        }
    }

    public enum FastTravelCheck
    {
        Ok,
        InvalidRoom,
        NotDiscovered,
        AlreadyHere,
        NoGameSession,
        BlockedByBossFight,
        BlockedByGameState,
        LoadingInProgress,
    }
}
