using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.Core
{
    /// <summary>
    /// Skippable opening cinematic for the Prologue: three title cards with fades.
    /// Freezes player control until finished or skipped.
    /// </summary>
    public class IntroCinematic : MonoBehaviour
    {
        [SerializeField] private Text cardLabel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private MonoBehaviour[] controlTargets;

        private static readonly string[] Cards =
        {
            "The world did not end.\nIt was only... set aside.",
            "A network older than memory — the Veil —\nkept everything, and kept no one.",
            "You wake where the light fell last.\nSomeone else woke beneath the observatory."
        };

        private bool _running;

        private void Start()
        {
            SetControl(false);
            StartCoroutine(Play());
        }

        private void SetControl(bool enabled)
        {
            foreach (var target in controlTargets)
                if (target != null) target.enabled = enabled;
        }

        private IEnumerator Play()
        {
            _running = true;
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            for (int i = 0; i < Cards.Length && _running; i++)
            {
                if (cardLabel != null) cardLabel.text = Cards[i];
                yield return Fade(0f, 1f, 0.8f);
                yield return Hold(2.6f);
                yield return Fade(1f, 0f, 0.7f);
            }

            Finish();
        }

        private IEnumerator Hold(float seconds)
        {
            float t = 0f;
            while (t < seconds && _running)
            {
                t += Time.unscaledDeltaTime;
                if (VEIL.Input.VeilInput.InteractPressed || VEIL.Input.VeilInput.JumpPressed ||
                    VEIL.Input.VeilInput.AttackPressed || VEIL.Input.VeilInput.PausePressed)
                    _running = false;
                yield return null;
            }
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            if (canvasGroup == null) yield break;
            float t = 0f;
            while (t < seconds && _running)
            {
                t += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            canvasGroup.alpha = to;
        }

        private void Finish()
        {
            StopAllCoroutines();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            SetControl(true);
            enabled = false;
        }
    }
}
