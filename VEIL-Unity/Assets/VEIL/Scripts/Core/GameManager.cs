using System;
using System.Collections;
using VEIL.Save;
using VEIL.UI;
using UnityEngine;

namespace VEIL.Core
{
    /// <summary>
    /// Bootstrap singleton: owns the game state machine, input ticking, save system,
    /// scene flow and player lifecycle. Lives in the Bootstrap scene, DontDestroyOnLoad.
    /// </summary>
    public partial class GameManager : MonoBehaviour
    {
        private static GameManager _instance;
        public static GameManager Instance => _instance;

        public GameStateMachine State { get; private set; }
        public SceneFlow SceneFlow { get; private set; }
        public SaveSystem Save { get; private set; }

        [SerializeField] private string firstScene = "Prologue_LastLight";

        public Player.VeilPlayer Player { get; private set; }
        public Vector2 Checkpoint { get; set; } = new Vector2(0f, 0.5f);
        public int EchoShards { get; private set; }
        public bool BossDefeated { get; private set; }

        public event Action<string> ObjectiveChanged;
        private string _objective = "";

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            EnsureEventSystem();
            VeilSettings.Apply();

            State = new GameStateMachine();
            SceneFlow = GetComponent<SceneFlow>();
            if (SceneFlow == null) SceneFlow = gameObject.AddComponent<SceneFlow>();
            Save = new SaveSystem("veil_save.json", SaveSystem.CurrentSchema);

            VEIL.Input.VeilInput.Initialize();
            State.StateChanged += OnStateChanged;
            Progression.VeilQuestLog.EnsureHooked();
            Progression.VeilBestiary.Hook();
            Progression.VeilAchievements.Hook();
        }

        private void Start()
        {
            State.SetState(GameStateId.Title);
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null) return;
            var go = new GameObject("EventSystem (auto)");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            UnityEngine.Object.DontDestroyOnLoad(go);
            UnityEngine.Debug.Log("VEIL: created runtime EventSystem fallback — UI input guaranteed");
        }

        private void Update()
        {
            VEIL.Input.VeilInput.Tick();
            Combat.CombatFeedback.Tick();
            if (VEIL.Input.VeilInput.PausePressed)
            {
                if (State.Current == GameStateId.Playing || State.Current == GameStateId.BossFight) Pause();
                else if (State.Current == GameStateId.Paused) Resume();
            }
        }

        private void OnStateChanged(GameStateId from, GameStateId to)
        {
            Time.timeScale = to == GameStateId.Paused ? 0f : 1f;
        }

        public void RegisterPlayer(Player.VeilPlayer player)
        {
            Player = player;
            if (player != null) player.Defeated += HandlePlayerDefeated;
        }

        public void UnregisterPlayer(Player.VeilPlayer player)
        {
            if (Player == player) Player = null;
        }

        public void StartNewGame()
        {
            EchoShards = 0;
            BossDefeated = false;
            NgPlus = false;
            Checkpoint = new Vector2(0f, 0.5f);
            Core.VeilJournal.Clear();
            Progression.SequencePuzzle.RestoreSolved(null);
            Progression.VeilQuestLog.ResetForTests();
            RestoreDiscoveredRooms(null);
            Save.Delete();
            State.SetState(GameStateId.Playing);
            SceneFlow.LoadScene(firstScene);
            SetObjective("Reach the shore. Find the light.");
        }

        public bool NgPlus { get; private set; }

        /// <summary>Restores NG+ carryover after StartNewGame reset the session.</summary>
        public void CarryOverProgression(int echoShards, string[] journal, string[] discoveredRooms, bool ngPlus)
        {
            EchoShards = echoShards;
            NgPlus = ngPlus;
            Core.VeilJournal.LoadFrom(journal);
            RestoreDiscoveredRooms(discoveredRooms);
        }

        public void ContinueGame()
        {
            var data = Save.Load();
            if (data != null)
            {
                EchoShards = data.echoShards;
                BossDefeated = data.bossDefeated;
                NgPlus = data.ngPlus;
                if (NgPlus) Progression.NewGamePlus.Restore(Progression.NewGamePlus.DefaultEnemyStatMultiplier);
                Checkpoint = new Vector2(data.checkpointX, data.checkpointY);
                Core.VeilJournal.LoadFrom(data.journalRecords);
                Progression.SequencePuzzle.RestoreSolved(data.puzzlesSolved);
                Progression.VeilQuestLog.LoadFrom(data.questsActive, data.questsDone);
                RestoreDiscoveredRooms(data.discoveredRooms);
                State.SetState(GameStateId.Playing);
                SceneFlow.LoadScene(data.sceneName);
            }
            else
            {
                StartNewGame();
            }
        }

        public void SaveGame(string sceneName)
        {
            var data = new SaveData
            {
                schema = SaveSystem.CurrentSchema,
                sceneName = sceneName,
                checkpointX = Checkpoint.x,
                checkpointY = Checkpoint.y,
                echoShards = EchoShards,
                bossDefeated = BossDefeated,
                journalRecords = Core.VeilJournal.ToSaveArray(),
                discoveredRooms = new System.Collections.Generic.List<string>(DiscoveredRegions).ToArray(),
                ngPlus = NgPlus,
                puzzlesSolved = Progression.SequencePuzzle.ToSaveArray(),
                questsActive = Progression.VeilQuestLog.ActiveIds(),
                questsDone = Progression.VeilQuestLog.DoneIds(),
                savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            Save.Save(data);
        }

        public void CollectEchoShard()
        {
            EchoShards++;
            Core.GameEvents.RaiseEchoShardCollected(EchoShards);
        }

        public void MarkBossDefeated()
        {
            BossDefeated = true;
            State.SetState(GameStateId.Victory);
        }

        public void HandlePlayerDefeated()
        {
            State.SetState(GameStateId.GameOver);
        }

        public void RespawnPlayer()
        {
            if (Player == null) return;
            Player.RespawnAt(Checkpoint);
            State.SetState(GameStateId.Playing);
        }

        public void Pause() => State.SetState(GameStateId.Paused);
        public void Resume() => State.SetState(State.Previous == GameStateId.BossFight ? GameStateId.BossFight : GameStateId.Playing);

        public void ReturnToTitle()
        {
            State.SetState(GameStateId.Title);
            SceneFlow.LoadScene("Bootstrap");
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SetObjective(string text)
        {
            _objective = text;
            ObjectiveChanged?.Invoke(text);
        }

        public string Objective => _objective;
    }
}
