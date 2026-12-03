using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>Fades a label out after a delay (region title cards).</summary>
    [RequireComponent(typeof(Text))]
    public class FadeLabel : MonoBehaviour
    {
        [SerializeField] private float holdSeconds = 3.5f;
        [SerializeField] private float fadeSeconds = 1.5f;

        private Text _label;
        private Color _base;

        private void Start()
        {
            _label = GetComponent<Text>();
            _base = _label.color;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(holdSeconds);
            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                _label.color = new Color(_base.r, _base.g, _base.b, _base.a * (1f - t / fadeSeconds));
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
