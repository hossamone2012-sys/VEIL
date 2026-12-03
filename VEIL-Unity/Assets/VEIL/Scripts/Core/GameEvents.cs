using System;

namespace VEIL.Core
{
    /// <summary>Global game events. Systems subscribe; no direct coupling.</summary>
    public static class GameEvents
    {
        public static event Action<Player.PlayerCharacter> PlayerSpawned;
        public static event Action PlayerDied;
        public static event Action PlayerRespawned;
        public static event Action<Enemies.EnemyBrain> EnemyDefeated;
        public static event Action<string> RegionEntered;
        public static event Action<string> CheckpointReached;
        public static event Action<int> EchoShardCollected;
        public static event Action<Bosses.BossBase> BossEngaged;
        public static event Action<Bosses.BossBase> BossDefeated;
        public static event Action<int> BossPhaseChanged;
        public static event Action<int> AbilityUnlocked;
        public static event Action GameSaved;
        public static event Action GameLoaded;

        public static void RaisePlayerSpawned(Player.PlayerCharacter c) => PlayerSpawned?.Invoke(c);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerRespawned() => PlayerRespawned?.Invoke();
        public static void RaiseEnemyDefeated(Enemies.EnemyBrain enemy) => EnemyDefeated?.Invoke(enemy);
        public static void RaiseRegionEntered(string regionId) => RegionEntered?.Invoke(regionId);
        public static void RaiseCheckpointReached(string id) => CheckpointReached?.Invoke(id);
        public static void RaiseEchoShardCollected(int total) => EchoShardCollected?.Invoke(total);
        public static void RaiseBossEngaged(Bosses.BossBase boss) => BossEngaged?.Invoke(boss);
        public static void RaiseBossDefeated(Bosses.BossBase boss) => BossDefeated?.Invoke(boss);
        public static void RaiseBossPhaseChanged(int phase) => BossPhaseChanged?.Invoke(phase);
        public static void RaiseAbilityUnlocked(int abilityId) => AbilityUnlocked?.Invoke(abilityId);
        public static void RaiseGameSaved() => GameSaved?.Invoke();
        public static void RaiseGameLoaded() => GameLoaded?.Invoke();
    }
}
