using UnityEngine;

namespace VEIL.Progression
{
    /// <summary>
    /// An interactive glyph stone belonging to a memory-reconstruction puzzle.
    /// Each stone carries one glyph; the player must touch them in the order the
    /// Veil showed when the puzzle began. Implements the shared IInteractable
    /// contract so the existing InteractSensor works unchanged.
    /// </summary>
    public class MemoryGlyphStone : MonoBehaviour, Gameplay.IInteractable
    {
        [SerializeField] private int glyphIndex;
        [SerializeField] private float findPuzzleRadius = 12f;

        public int GlyphIndex => glyphIndex;

        private void Awake()
        {
            var collider = GetComponent<Collider2D>();
            if (collider == null)
            {
                var box = gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(1.2f, 1.8f);
            }
        }

        public void Interact(Player.VeilPlayer player)
        {
            var puzzle = FindActivePuzzle();
            if (puzzle == null)
            {
                Audio.VeilAudioManager.Play("ui_hover", transform.position);
                return;
            }

            bool solved = puzzle.SubmitGlyph(glyphIndex);
            Audio.VeilAudioManager.Play(solved ? "collect" : "dialogue", transform.position);
            Gameplay.VfxPool.Play("vfx_echo", transform.position, new Color(0.55f, 0.9f, 1f), 0.7f, 6, 12f);
        }

        private SequencePuzzle FindActivePuzzle()
        {
            var puzzles = FindObjectsByType<SequencePuzzle>(FindObjectsSortMode.None);
            SequencePuzzle best = null;
            float bestDist = findPuzzleRadius;
            foreach (var puzzle in puzzles)
            {
                if (puzzle.IsSolved || puzzle.Session == null) continue;
                float dist = Vector2.Distance(transform.position, puzzle.transform.position);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = puzzle;
                }
            }
            return best;
        }
    }
}
