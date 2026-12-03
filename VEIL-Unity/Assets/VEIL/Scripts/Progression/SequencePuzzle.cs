using System;
using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Progression
{
    /// <summary>
    /// Pure, deterministic logic for the memory-reconstruction puzzles:
    /// the Veil shows a glyph sequence; the player must reproduce it.
    /// Keeps generation + verification testable without a scene.
    /// </summary>
    public static class SequencePuzzleCore
    {
        public const int MaxSequenceLength = 6;

        public enum Phase { Showing, Input, Solved, Failed }

        public sealed class Session
        {
            public string PuzzleId;
            public int[] Sequence = Array.Empty<int>();
            public int GlyphCount;
            public int InputIndex;
            public Phase Current = Phase.Showing;
            public int Mistakes;

            public bool IsComplete => Current == Phase.Solved;
        }

        /// <summary>Builds a puzzle session with a deterministic sequence (seeded — replayable).</summary>
        public static Session Create(string puzzleId, int glyphCount, int length, int seed)
        {
            if (glyphCount < 2) throw new ArgumentException("glyphCount");
            length = Mathf.Clamp(length, 3, MaxSequenceLength);
            var rng = new System.Random(seed);
            var seq = new int[length];
            for (int i = 0; i < length; i++) seq[i] = rng.Next(glyphCount);
            return new Session
            {
                PuzzleId = puzzleId,
                Sequence = seq,
                GlyphCount = glyphCount,
                Current = Phase.Input,
            };
        }

        /// <summary>Feeds one glyph input. Returns the phase after the input.</summary>
        public static Phase Submit(Session session, int glyph)
        {
            if (session == null || session.Current != Phase.Input) return session?.Current ?? Phase.Failed;

            if (glyph != session.Sequence[session.InputIndex])
            {
                session.Mistakes++;
                session.InputIndex = 0;
                session.Current = Phase.Failed;
                return Phase.Failed;
            }

            session.InputIndex++;
            if (session.InputIndex >= session.Sequence.Length)
            {
                session.Current = Phase.Solved;
                return Phase.Solved;
            }
            return Phase.Input;
        }

        /// <summary>Restart input after a failed attempt (the Veil replays the memory).</summary>
        public static void Retry(Session session)
        {
            if (session == null || session.Current != Phase.Failed) return;
            session.InputIndex = 0;
            session.Current = Phase.Input;
        }
    }

    /// <summary>
    /// Scene-side memory puzzle station. Shows the glyph sequence, listens for
    /// player inputs, and on success raises <see cref="Solved"/>, opens any
    /// linked SealedGate and records a journal entry. Solved state persists
    /// through SaveData.puzzlesSolved.
    /// </summary>
    public class SequencePuzzle : MonoBehaviour
    {
        [SerializeField] private float triggerRadius = 6f;
        [SerializeField] private string puzzleId = "memory_puzzle";
        [SerializeField] private int glyphCount = 4;
        [SerializeField] private int sequenceLength = 4;
        [SerializeField] private int seed;
        [SerializeField] private Gameplay.SealedGate linkedGate;

        /// <summary>Gate opened on solve (read by editor validation and tests).</summary>
        public Gameplay.SealedGate LinkedGate => linkedGate;
        [SerializeField] private float inputWindow = 6f;
        [SerializeField] private float glyphPulseDuration = 0.45f;

        /// <summary>Raised when a puzzle is solved; carries the puzzle id.</summary>
        public static event Action<string> Solved;

        public bool IsSolved { get; private set; }
        public SequencePuzzleCore.Session Session { get; private set; }

        private float _inputTimer;
        private int _lastGlyph = -1;
        private float _glyphTimer;
        private static readonly HashSet<string> SolvedIds = new HashSet<string>();

        public static IReadOnlyCollection<string> SolvedPuzzleIds => SolvedIds;

        public static void MarkSolvedForTests(string id) => SolvedIds.Add(id);

        private void Awake()
        {
            if (string.IsNullOrEmpty(puzzleId)) puzzleId = name;
            if (SolvedIds.Contains(puzzleId)) IsSolved = true;
            var collider = GetComponent<Collider2D>();
            if (collider == null)
            {
                var circle = gameObject.AddComponent<CircleCollider2D>();
                circle.isTrigger = true;
                circle.radius = triggerRadius;
            }
            else
            {
                collider.isTrigger = true;
            }
        }

        /// <summary>Begins a memory reconstruction attempt (called by player interaction).</summary>
        public void Begin()
        {
            if (IsSolved) return;
            Session = SequencePuzzleCore.Create(puzzleId, glyphCount, sequenceLength, seed);
            _inputTimer = inputWindow;
        }

        public SequencePuzzleCore.Phase CurrentPhase => Session?.Current ?? SequencePuzzleCore.Phase.Showing;

        /// <summary>Player glyph input — 0..glyphCount-1. Wired from the interact system.</summary>
        public bool SubmitGlyph(int glyph)
        {
            if (Session == null || IsSolved) return false;
            _lastGlyph = glyph;
            _glyphTimer = glyphPulseDuration;
            var phase = SequencePuzzleCore.Submit(Session, glyph);
            if (phase == SequencePuzzleCore.Phase.Solved) Complete();
            else if (phase == SequencePuzzleCore.Phase.Failed) OnFailedAttempt();
            else _inputTimer = inputWindow;
            return phase == SequencePuzzleCore.Phase.Solved;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsSolved || Session != null) return;
            var player = other.GetComponentInParent<Player.VeilPlayer>();
            if (player == null) return;
            Begin();
        }

        private void Update()
        {
            if (Session == null || IsSolved) return;
            if (Session.Current == SequencePuzzleCore.Phase.Failed)
            {
                SequencePuzzleCore.Retry(Session);
                return;
            }
            _inputTimer -= Time.deltaTime;
            if (_inputTimer <= 0f)
            {
                Session.InputIndex = 0;
                Session.Current = SequencePuzzleCore.Phase.Failed;
            }
            if (_glyphTimer > 0f) _glyphTimer -= Time.deltaTime;
        }

        private void Complete()
        {
            IsSolved = true;
            SolvedIds.Add(puzzleId);
            Audio.VeilAudioManager.Play("secret", transform.position);
            Gameplay.VfxPool.Play("vfx_shard", transform.position, new Color(0.6f, 0.85f, 1f), 1.4f, 7, 12f);
            if (linkedGate != null) linkedGate.OpenNow();
            Core.VeilJournal.Record("puzzle_" + puzzleId, "A memory of the Veil reconstructed itself. " +
                "The seal answered the remembered pattern.");
            Solved?.Invoke(puzzleId);
        }

        private void OnFailedAttempt()
        {
            Gameplay.VfxPool.Play("vfx_echo", transform.position, new Color(0.6f, 0.3f, 0.9f), 0.8f, 5, 6f);
        }

        /// <summary>Restores solved state from a save file.</summary>
        public static void RestoreSolved(string[] ids)
        {
            SolvedIds.Clear();
            if (ids == null) return;
            foreach (var id in ids) if (!string.IsNullOrEmpty(id)) SolvedIds.Add(id);
        }

        public static string[] ToSaveArray()
        {
            var arr = new string[SolvedIds.Count];
            SolvedIds.CopyTo(arr);
            return arr;
        }

        public static void ResetForTests()
        {
            SolvedIds.Clear();
            Solved = null;
        }
    }
}
