using System;
using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Audio
{
    /// <summary>Named one-shot SFX registry. Gameplay code calls VeilSfx.Play("jump").</summary>
    public class VeilSfx : MonoBehaviour
    {
        [Serializable]
        public class SfxEntry
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        public static VeilSfx Instance { get; private set; }

        [SerializeField] private List<SfxEntry> entries = new List<SfxEntry>();

        private readonly Dictionary<string, SfxEntry> _map = new Dictionary<string, SfxEntry>();
        private AudioSource _source;

        private void Awake()
        {
            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            foreach (var e in entries)
                if (!string.IsNullOrEmpty(e.id) && e.clip != null) _map[e.id] = e;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(string id)
        {
            // Central registry first (channels, voice limits, variants); legacy entries only as fallback.
            if (VeilAudioManager.Instance != null && VeilAudioManager.Instance.HasEvent(id))
            {
                VeilAudioManager.Play(id);
                return;
            }
            if (_map.TryGetValue(id, out var e) && _source != null)
                _source.PlayOneShot(e.clip, e.volume * Core.VeilSettings.SfxVolume);
        }

        public static void PlayGlobal(string id)
        {
            if (Instance != null) Instance.Play(id);
        }
    }
}
