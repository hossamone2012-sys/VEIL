using System.Collections;
using UnityEngine;

namespace VEIL.Audio
{
    /// <summary>
    /// Persistent music director living in the Bootstrap scene. Owns every music track
    /// (menu, region themes, combat tense stems, boss themes, stingers) and crossfades
    /// between them — music never restarts abruptly when the game state changes.
    /// Region ambience beds stay in World.RegionAmbience; music is centralized here.
    /// </summary>
    public class VeilMusicDirector : MonoBehaviour
    {
        public const float FadeSeconds = 1.8f;
        private const string ClipPrefix = "Audio/music_";

        /// <summary>Boss prefab names do not match track file names; explicit mapping.</summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> BossTrackMap =
            new System.Collections.Generic.Dictionary<string, string>
            {
                { "DrownedChoir", "boss_drowned_choir" },
                { "NamelessRegent", "boss_regent" },
                { "ObservatoryWarden", "boss_warden" },
                { "MemoryTide", "boss_memory_tide" },
                { "HeartOfVeil", "boss_heart" },
            };

        private static VeilMusicDirector _instance;
        public static VeilMusicDirector Instance => _instance;

        private AudioSource _baseSource;
        private AudioSource _nextSource;
        private AudioSource _tenseSource;
        private bool _baseIsActive = true;
        private string _currentKey;
        private Coroutine _crossfade;
        private Coroutine _intensityFade;
        private float _intensity;
        private bool _bossActive;

        public static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("VeilMusicDirector");
            go.AddComponent<VeilMusicDirector>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate() => EnsureExists();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            _baseSource = gameObject.AddComponent<AudioSource>();
            _nextSource = gameObject.AddComponent<AudioSource>();
            _tenseSource = gameObject.AddComponent<AudioSource>();
            foreach (var src in new[] { _baseSource, _nextSource, _tenseSource })
            {
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.priority = 32;
            }
            ApplyVolumes();
            Core.VeilSettings.SettingsChanged += ApplyVolumes;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                Core.VeilSettings.SettingsChanged -= ApplyVolumes;
            }
        }

        private static float MusicVolume => Core.VeilSettings.MusicVolume;

        private void ApplyVolumes()
        {
            if (_baseSource != null) _baseSource.volume = _baseIsActive ? MusicVolume : 0f;
            if (_nextSource != null) _nextSource.volume = _baseIsActive ? 0f : MusicVolume;
            if (_tenseSource != null) _tenseSource.volume = 0f;
        }

        private AudioClip LoadClip(string name) => Resources.Load<AudioClip>(ClipPrefix + name);

        /// <summary>Crossfades to the given track. No-ops when that track is already playing.</summary>
        public void PlayTrack(string trackName, float fadeSeconds = FadeSeconds)
        {
            if (string.IsNullOrEmpty(trackName) || trackName == _currentKey) return;
            AudioClip clip = LoadClip(trackName);
            if (clip == null) return;

            _currentKey = trackName;
            if (_crossfade != null) StopCoroutine(_crossfade);
            _crossfade = StartCoroutine(CrossfadeRoutine(clip, Mathf.Max(0.05f, fadeSeconds)));
        }

        private IEnumerator CrossfadeRoutine(AudioClip clip, float fadeSeconds)
        {
            AudioSource outgoing = _baseIsActive ? _baseSource : _nextSource;
            AudioSource incoming = _baseIsActive ? _nextSource : _baseSource;
            _baseIsActive = !_baseIsActive;

            incoming.clip = clip;
            incoming.volume = 0f;
            incoming.Play();

            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeSeconds);
                incoming.volume = k * MusicVolume;
                outgoing.volume = (1f - k) * MusicVolume;
                yield return null;
            }

            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = MusicVolume;
            _crossfade = null;
        }

        public void PlayMenu() => PlayTrack("menu");

        public void PlayEpilogue() => PlayTrack("epilogue");

        public void PlayRegion(string regionKey) => PlayTrack(regionKey);

        /// <summary>Clears the boss-music latch when the player leaves a boss encounter.</summary>
        public void ExitBossState()
        {
            _bossActive = false;
            _combatCount = 0;
        }

        private static int _combatCount;

        /// <summary>Reference-counted combat intensity: any enemy aware of the player raises the tense stem.</summary>
        public static void NotifyCombatEngaged()
        {
            _combatCount++;
            if (_combatCount == 1 && Instance != null) Instance.SetIntensity(0.7f);
        }

        public static void NotifyCombatDisengaged()
        {
            _combatCount = Mathf.Max(0, _combatCount - 1);
            if (_combatCount == 0 && Instance != null) Instance.SetIntensity(0f);
        }

        public void PlayBoss(string bossName)
        {
            _bossActive = true;
            SetIntensity(0f);
            string track = bossName != null && BossTrackMap.TryGetValue(bossName, out string mapped)
                ? mapped
                : bossName != null ? bossName.ToLowerInvariant() : null;
            PlayTrack(track, 1.1f);
        }

        public void ReturnToRegionMusic(string regionKey)
        {
            _bossActive = false;
            VeilAudioManager.Play("music_victory");
            PlayTrack(regionKey, 2.4f);
        }

        /// <summary>
        /// Blends the region's "_tense" combat stem in (0..1) without restarting the base track.
        /// </summary>
        public void SetIntensity(float level)
        {
            float target = Mathf.Clamp01(level);
            if (_bossActive) target = 0f;
            if (_intensityFade != null) StopCoroutine(_intensityFade);
            _intensityFade = StartCoroutine(FadeIntensityRoutine(target));
        }

        private string StemKeyFor(string currentKey)
        {
            if (string.IsNullOrEmpty(currentKey)) return null;
            if (currentKey.StartsWith("boss_") || currentKey == "menu" || currentKey == "epilogue") return null;
            return currentKey + "_tense";
        }

        private IEnumerator FadeIntensityRoutine(float target)
        {
            string stem = StemKeyFor(_currentKey);
            if (stem == null)
            {
                _tenseSource.Stop();
                _tenseSource.volume = 0f;
                _intensityFade = null;
                yield break;
            }

            if (target > 0.01f)
            {
                AudioClip stemClip = LoadClip(stem);
                if (stemClip == null)
                {
                    _intensityFade = null;
                    yield break;
                }
                if (_tenseSource.clip != stemClip)
                {
                    _tenseSource.clip = stemClip;
                    _tenseSource.Play();
                }
                else if (!_tenseSource.isPlaying)
                {
                    _tenseSource.Play();
                }
            }

            while (true)
            {
                _intensity = Mathf.MoveTowards(_intensity, target, Time.unscaledDeltaTime / 1.2f);
                _tenseSource.volume = _intensity * MusicVolume * 0.85f;
                if (Mathf.Approximately(_intensity, target))
                {
                    if (target <= 0.01f && _tenseSource.volume <= 0.001f) _tenseSource.Stop();
                    break;
                }
                yield return null;
            }
            _intensityFade = null;
        }
    }
}
