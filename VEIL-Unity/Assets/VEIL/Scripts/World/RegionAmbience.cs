using UnityEngine;

namespace VEIL.World
{
    /// <summary>
    /// Plays the region environmental ambience bed with crossfade in.
    /// Region music is owned by the persistent VeilMusicDirector (seamless crossfades
    /// across scene loads); this component intentionally handles ambience only.
    /// </summary>
    public class RegionAmbience : MonoBehaviour
    {
        [SerializeField] private AudioClip ambience;
        [Range(0f, 1f)] public float ambienceVolume = 0.45f;
        [SerializeField] private float fadeSeconds = 2.5f;

        private AudioSource _ambienceSource;
        private float _fade;

        private void Awake()
        {
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.playOnAwake = false;
            _ambienceSource.loop = true;
            _ambienceSource.spatialBlend = 0f;
        }

        private void OnEnable() => Core.VeilSettings.SettingsChanged += ApplyVolumes;
        private void OnDisable() => Core.VeilSettings.SettingsChanged -= ApplyVolumes;

        private void Start()
        {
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
            if (_ambienceSource != null) _ambienceSource.volume = ambienceVolume * _fade * gain;
        }
    }
}
