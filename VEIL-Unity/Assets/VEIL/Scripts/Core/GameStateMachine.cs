using System;

namespace VEIL.Core
{
    /// <summary>High-level game flow states.</summary>
    public enum GameStateId
    {
        Boot,
        Title,
        Playing,
        Paused,
        Dialogue,
        BossFight,
        GameOver,
        Victory
    }

    /// <summary>Small explicit state machine for game flow with transition guards.</summary>
    public class GameStateMachine
    {
        private readonly Func<GameStateId, bool> _canEnter;

        public GameStateId Current { get; private set; } = GameStateId.Boot;
        public GameStateId Previous { get; private set; } = GameStateId.Boot;

        public event Action<GameStateId, GameStateId> StateChanged;

        public GameStateMachine(Func<GameStateId, bool> canEnter = null)
        {
            _canEnter = canEnter;
        }

        public bool CanEnter(GameStateId next) => _canEnter == null || _canEnter(next);

        public bool SetState(GameStateId next)
        {
            if (next == Current) return false;
            if (!CanEnter(next)) return false;
            Previous = Current;
            Current = next;
            StateChanged?.Invoke(Previous, Current);
            return true;
        }

        /// <summary>True when the player character should receive gameplay input.</summary>
        public bool IsPlayable =>
            Current == GameStateId.Playing || Current == GameStateId.BossFight;
    }
}
