using UnityEngine;

namespace VEIL.World
{
    /// <summary>Plays the region soundtrack and environmental ambience bed with crossfade in.</summary>
    public class RegionAmbience : MonoBehaviour
    {
        [SerializeField] private AudioClip music;
        [SerializeField] private AudioClip ambience;
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
        [SerializeField] private float fadeSeconds = 2.5f;

        private AudioSource _musicSource;
        private AudioSource _ambienceSource;
        private float _fade;

        private void Awake()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            foreach (var src in new[] { _musicSource, _ambienceSource })
            {
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
            }
        }

        private void OnEnable() => Core.VeilSettings.SettingsChanged += ApplyVolumes;
        private void OnDisable() => Core.VeilSettings.SettingsChanged -= ApplyVolumes;

        private void Start()
        {
            if (music != null) { _musicSource.clip = music; _musicSource.volume = 0f; _musicSource.Play(); }
            if (ambience != null) { _ambienceSource.clip = ambience; _ambienceSource.volume = 0f; _ambienceSource.Play(); }
        }

        private void Update()
        {
            if (_fade >= 1f) return;
            _fade = Mathf.MoveTowards(_fade, 1f, Time.deltaTime / Mathf.Max(0.1f, fadeSeconds));
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float gain = Core.VeilSettings.MusicVolume;
            if (_musicSource != null) _musicSource.volume = musicVolume * _fade * gain;
            if (_ambienceSource != null) _ambienceSource.volume = ambienceVolume * _fade * gain;
        }
    }
}
