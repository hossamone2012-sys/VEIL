using UnityEngine;

namespace VEIL.World
{
    /// <summary>Cycles water surface frames for animated water strips.</summary>
    public class WaterStrip : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 5f;

        private SpriteRenderer _renderer;
        private float _timer;
        private int _index;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames == null || frames.Length == 0 || _renderer == null) return;
            _timer += Time.deltaTime;
            if (_timer < 1f / Mathf.Max(0.1f, fps)) return;
            _timer = 0f;
            _index = (_index + 1) % frames.Length;
            _renderer.sprite = frames[_index];
        }
    }
}
