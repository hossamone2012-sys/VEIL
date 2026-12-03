using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    public readonly struct DialogueLine
    {
        public readonly string Speaker;
        public readonly string Text;
        public DialogueLine(string speaker, string text) { Speaker = speaker; Text = text; }
    }

    /// <summary>
    /// Dialogue box with typewriter reveal, input advance and RTL-aware alignment.
    /// Pauses gameplay while visible (Dialogue state).
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField] private Text speakerLabel;
        [SerializeField] private Text bodyLabel;
        [SerializeField] private float charactersPerSecond = 45f;

        private readonly Queue<DialogueLine> _queue = new();
        private Coroutine _reveal;
        private bool _advanceRequested;

        public bool IsVisible { get; private set; }

        private void Update()
        {
            if (VEIL.Input.VeilInput.InteractPressed) _advanceRequested = true;
        }

        public void Show(DialogueLine line)
        {
            _queue.Enqueue(line);
            if (!IsVisible) StartCoroutine(RunQueue());
        }

        public void ShowAll(IEnumerable<DialogueLine> lines)
        {
            foreach (var line in lines) _queue.Enqueue(line);
            if (!IsVisible) StartCoroutine(RunQueue());
        }

        private IEnumerator RunQueue()
        {
            IsVisible = true;
            var state = Core.GameManager.Instance != null ? Core.GameManager.Instance.State : null;
            state?.SetState(Core.GameStateId.Dialogue);
            gameObject.SetActive(true);

            while (_queue.Count > 0)
            {
                var line = _queue.Dequeue();
                if (speakerLabel != null) speakerLabel.text = line.Speaker;
                if (bodyLabel != null)
                {
                    bodyLabel.alignment = Localization.LocalizationManager.Instance.IsRtl
                        ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                }
                _advanceRequested = false;
                _reveal = StartCoroutine(Reveal(line.Text));
                yield return _reveal;
                yield return new WaitUntil(() => _advanceRequested);
            }

            gameObject.SetActive(false);
            IsVisible = false;
            state?.SetState(Core.GameStateId.Playing);
        }

        private IEnumerator Reveal(string text)
        {
            if (bodyLabel == null) yield break;
            bodyLabel.text = "";
            float delay = 1f / Mathf.Max(1f, charactersPerSecond);
            for (int i = 0; i <= text.Length; i++)
            {
                if (_advanceRequested)
                {
                    bodyLabel.text = text;
                    yield break;
                }
                bodyLabel.text = text.Substring(0, i);
                yield return new WaitForSeconds(delay);
            }
        }
    }
}
