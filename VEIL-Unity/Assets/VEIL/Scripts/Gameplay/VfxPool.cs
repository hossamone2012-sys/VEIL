using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Gameplay
{
    /// <summary>Plays a frame-animated effect once, then returns itself to the pool.</summary>
    public class VfxEffect : MonoBehaviour
    {
        [System.NonSerialized] public Sprite[] frames;
        [System.NonSerialized] public float fps = 14f;
        [System.NonSerialized] public string effectId;

        private SpriteRenderer _renderer;
        private float _timer;
        private int _index;
        private bool _playing;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        public void Play(Sprite[] spriteFrames, Color tint, float scale, int sortingOrder, float fpsOverride)
        {
            frames = spriteFrames;
            fps = fpsOverride > 0f ? fpsOverride : 14f;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (frames == null || frames.Length == 0 || _renderer == null)
            {
                Finish();
                return;
            }
            _renderer.color = tint;
            _renderer.sortingOrder = sortingOrder;
            transform.localScale = Vector3.one * scale;
            _index = 0;
            _timer = 0f;
            _playing = true;
            _renderer.sprite = frames[0];
            _renderer.enabled = true;
        }

        private void Update()
        {
            if (!_playing) return;
            _timer += Time.deltaTime;
            if (_timer < 1f / Mathf.Max(0.1f, fps)) return;
            _timer = 0f;
            _index++;
            if (_index >= frames.Length)
            {
                Finish();
                return;
            }
            _renderer.sprite = frames[_index];
        }

        private void Finish()
        {
            _playing = false;
            if (_renderer != null) _renderer.enabled = false;
            VfxPool.Return(this);
        }
    }

    /// <summary>
    /// Pooled, quality-aware gameplay VFX. Effects live in Resources/VFX as sliced sheets.
    /// Caps scale with VeilSettings.Quality so mobile devices never spawn unlimited particles.
    /// </summary>
    public static class VfxPool
    {
        private const string ResourceRoot = "VFX/";

        private static readonly Dictionary<string, Sprite[]> Sheets = new Dictionary<string, Sprite[]>();
        private static readonly Dictionary<string, Stack<VfxEffect>> Free = new Dictionary<string, Stack<VfxEffect>>();
        private static readonly List<VfxEffect> Alive = new List<VfxEffect>();
        private static Transform _root;
        private static int _cap = 24;

        private static int CapForQuality()
        {
            switch (Core.VeilSettings.Quality)
            {
                case Core.VeilQualityPreset.Low: return 10;
                case Core.VeilQualityPreset.Medium: return 24;
                default: return 48;
            }
        }

        public static void Play(string id, Vector3 position, Color? tint = null, float scale = 1f,
            int sortingOrder = 6, float fps = 14f)
        {
            if (Alive.Count >= _cap) return;
            var frames = LoadSheet(id);
            if (frames == null || frames.Length == 0) return;

            VfxEffect effect = null;
            if (Free.TryGetValue(id, out var stack) && stack.Count > 0)
            {
                effect = stack.Pop();
                effect.transform.SetPositionAndRotation(position, Quaternion.identity);
            }
            else
            {
                EnsureRoot();
                var go = new GameObject($"Vfx_{id}", typeof(SpriteRenderer), typeof(VfxEffect));
                go.transform.SetParent(_root);
                go.transform.position = position;
                effect = go.GetComponent<VfxEffect>();
                effect.effectId = id;
            }

            Alive.Add(effect);
            effect.Play(frames, tint ?? Color.white, scale, sortingOrder, fps);
        }

        public static void Return(VfxEffect effect)
        {
            Alive.Remove(effect);
            if (effect == null) return;
            if (!Free.TryGetValue(effect.effectId, out var stack))
            {
                stack = new Stack<VfxEffect>();
                Free[effect.effectId] = stack;
            }
            stack.Push(effect);
        }

        public static void RefreshQuality() => _cap = CapForQuality();

        private static void EnsureRoot()
        {
            if (_root != null) return;
            _cap = CapForQuality();
            _root = new GameObject("VfxPool").transform;
            if (Application.isPlaying) Object.DontDestroyOnLoad(_root.gameObject);
        }

        private static Sprite[] LoadSheet(string id)
        {
            if (Sheets.TryGetValue(id, out var cached)) return cached;
            var loaded = Resources.LoadAll<Sprite>($"{ResourceRoot}{id}");
            var list = new List<Sprite>(loaded.Length);
            foreach (var s in loaded)
            {
                if (s != null && s.name.StartsWith(id)) list.Add(s);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var array = list.ToArray();
            Sheets[id] = array;
            return array;
        }
    }
}
