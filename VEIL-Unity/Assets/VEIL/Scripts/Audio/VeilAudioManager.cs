using System.Collections.Generic;
using Produktivkeller.SimpleAudioSolution.Emitter;
using Produktivkeller.SimpleAudioSolution.Event;
using UnityEngine;

namespace VEIL.Audio
{
    /// <summary>
    /// Central audio event registry. Discovers every clip under Resources/Audio,
    /// derives named event ids, and routes one-shot playback through the
    /// SimpleAudioSolution instance manager (voice limits + stealing + variants).
    /// Channel volumes are baked into SoundEvent.volume and refreshed from
    /// VeilSettings — no AudioMixer is used, so batchmode builds keep correct volumes.
    /// </summary>
    public class VeilAudioManager : MonoBehaviour
    {
        public enum VeilChannel { Music, Ambience, Sfx, Character, Enemy, Boss, Dialogue, Cinematic, Ui }

        private static VeilAudioManager _instance;
        public static VeilAudioManager Instance => _instance;

        private readonly Dictionary<string, SoundEvent> _events = new Dictionary<string, SoundEvent>();
        private readonly Dictionary<string, int> _lastVariant = new Dictionary<string, int>();
        private readonly Dictionary<string, List<AudioClip>> _clipsById = new Dictionary<string, List<AudioClip>>();
        private Transform _eventHolder;
        private int _voiceCap = 8;

        public static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("VeilAudioManager");
            go.AddComponent<VeilAudioManager>();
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

            var preset = Core.VeilSettings.Quality;
            _voiceCap = preset == Core.VeilQualityPreset.Low ? 4 : preset == Core.VeilQualityPreset.High ? 12 : 8;
            BuildEvents();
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

        private void BuildEvents()
        {
            _eventHolder = new GameObject("AudioEvents").transform;
            _eventHolder.SetParent(transform, false);

            var allClips = Resources.LoadAll<AudioClip>("Audio");
            var byId = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in allClips)
            {
                string id = DeriveId(clip.name);
                if (id == null) continue;
                if (!byId.TryGetValue(id, out var list))
                {
                    list = new List<AudioClip>();
                    byId[id] = list;
                }
                list.Add(clip);
            }

            foreach (var pair in byId)
            {
                string id = pair.Key;
                _clipsById[id] = pair.Value;

                var ev = _eventHolder.gameObject.AddComponent<SoundEvent>();
                ev.key = id;
                ev.audioClips = pair.Value;
                ev.stealingMode = StealingMode.Oldest;
                ev.maxInstances = ChannelFor(id) == VeilChannel.Boss ? 3 : _voiceCap;
                ev.priority = (ChannelFor(id) == VeilChannel.Boss || ChannelFor(id) == VeilChannel.Ui) ? 64 : 128;
                ev.multiSoundEventPlaymode = MultiSoundEventPlaymode.Random;
                float channel = ChannelVolume(ChannelFor(id));
                float jitter = ChannelFor(id) == VeilChannel.Ui ? 0f : Random.Range(0.92f, 1.08f);
                ev.volume = new Vector2(channel * 0.95f * jitter, channel * 1.05f * jitter);
                if (ChannelFor(id) == VeilChannel.Ui) ev.volume = new Vector2(channel * 0.6f, channel * 0.6f);
                if (ChannelFor(id) == VeilChannel.Enemy || ChannelFor(id) == VeilChannel.Character)
                    ev.pitch = new Vector2(0.94f, 1.06f);
                else
                    ev.pitch = new Vector2(0.99f, 1.01f);
                ev.isLooping = false;
                _events[id] = ev;
            }
        }

        public bool HasEvent(string id) => id != null && _events.ContainsKey(id);

        private void ApplyVolumes()
        {
            foreach (var pair in _events)
            {
                var channel = ChannelFor(pair.Key);
                if (channel == VeilChannel.Music || channel == VeilChannel.Ambience) continue;
                float v = ChannelVolume(channel);
                if (channel == VeilChannel.Ui) v *= 0.6f;
                pair.Value.volume = new Vector2(v, v);
            }
        }

        public static void Play(string id, Vector3? position = null, float volumeScale = 1f)
        {
            EnsureExists();
            if (Instance == null || !Instance._events.TryGetValue(id, out var ev)) return;
            Vector3 pos = position ?? Vector3.zero;
            if (Mathf.Approximately(volumeScale, 1f))
            {
                SoundEventInstanceManager.GetInstance().CreateOneShotSoundEventInstance(ev, pos, false);
            }
            else
            {
                Vector2 saved = ev.volume;
                ev.volume = new Vector2(saved.x * volumeScale, saved.y * volumeScale);
                SoundEventInstanceManager.GetInstance().CreateOneShotSoundEventInstance(ev, pos, false);
                ev.volume = saved;
            }
        }

        /// <summary>Plays sequential (round-robin, no immediate repeat) variant of a multi-clip event.</summary>
        public static void PlaySequential(string id, Vector3? position = null)
        {
            EnsureExists();
            if (Instance == null || !Instance._clipsById.TryGetValue(id, out var clips) || clips == null || clips.Count == 0) return;
            int next = NextSequentialIndex(id, clips.Count, Instance._lastVariant.TryGetValue(id, out int last) ? last : -1);
            Instance._lastVariant[id] = next;
            PlaySoloClip(id, clips[next], position);
        }

        /// <summary>Plays a random variant of a multi-clip event with no immediate repeat.</summary>
        public static void PlayVariant(string id, Vector3? position = null)
        {
            EnsureExists();
            if (Instance == null || !Instance._clipsById.TryGetValue(id, out var clips) || clips == null || clips.Count == 0) return;
            int last = Instance._lastVariant.TryGetValue(id, out int l) ? l : -1;
            int next = NextNoRepeatIndex(last, clips.Count);
            Instance._lastVariant[id] = next;
            PlaySoloClip(id, clips[next], position);
        }

        private static void PlaySoloClip(string id, AudioClip clip, Vector3? position)
        {
            if (!Instance._events.TryGetValue(id, out var template)) return;
            string soloKey = id + "#" + clip.name;
            if (!Instance._events.TryGetValue(soloKey, out var solo))
            {
                solo = Instance.BuildSoloEvent(soloKey, clip, template);
                Instance._events[soloKey] = solo;
            }
            SoundEventInstanceManager.GetInstance().CreateOneShotSoundEventInstance(solo, position ?? Vector3.zero, false);
        }

        private SoundEvent BuildSoloEvent(string key, AudioClip clip, SoundEvent template)
        {
            var ev = _eventHolder.gameObject.AddComponent<SoundEvent>();
            ev.key = key;
            ev.audioClips = new List<AudioClip> { clip };
            ev.stealingMode = template.stealingMode;
            ev.maxInstances = template.maxInstances;
            ev.priority = template.priority;
            ev.volume = template.volume;
            ev.pitch = template.pitch;
            ev.isLooping = false;
            return ev;
        }

        /// <summary>Pure: maps a clip file name to a registry id, or null for non-event clips.</summary>
        public static string DeriveId(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (fileName.StartsWith("music_") || fileName.StartsWith("amb_")) return fileName;
            if (fileName.StartsWith("sfx_")) return fileName.Substring(4);
            if (fileName.StartsWith("step_"))
            {
                int idx = fileName.LastIndexOf('_');
                return idx > 5 ? fileName.Substring(0, idx) : fileName;
            }
            return null;
        }

        /// <summary>Pure: maps a registry id (or file name) to its mixing channel.</summary>
        public static VeilChannel ChannelFor(string id)
        {
            if (string.IsNullOrEmpty(id)) return VeilChannel.Sfx;
            if (id.StartsWith("music_")) return VeilChannel.Music;
            if (id.StartsWith("amb_")) return VeilChannel.Ambience;
            if (id.StartsWith("ui")) return VeilChannel.Ui;
            if (id.StartsWith("boss_")) return VeilChannel.Boss;
            if (id.StartsWith("dialogue")) return VeilChannel.Dialogue;
            if (id.StartsWith("cinematic") || id.StartsWith("chapter")) return VeilChannel.Cinematic;
            if (id.StartsWith("step_") || id == "jump" || id == "doublejump" || id == "land" ||
                id == "dash" || id == "hurt" || id == "death" || id == "respawn" || id == "collect")
                return VeilChannel.Character;
            if (id == "detect" || id == "enemy_die" || id.StartsWith("attack")) return VeilChannel.Enemy;
            return VeilChannel.Sfx;
        }

        public static float ChannelVolume(VeilChannel channel)
        {
            switch (channel)
            {
                case VeilChannel.Music:
                case VeilChannel.Ambience:
                case VeilChannel.Cinematic:
                    return Core.VeilSettings.MusicVolume;
                default:
                    return Core.VeilSettings.SfxVolume;
            }
        }

        /// <summary>Pure: next sequential index that never repeats the previous one.</summary>
        public static int NextSequentialIndex(string id, int count, int last)
        {
            if (count <= 0) return 0;
            if (count == 1) return 0;
            int next = (last + 1) % count;
            return next;
        }

        /// <summary>Pure: random index != last (when count &gt; 1).</summary>
        public static int NextNoRepeatIndex(int last, int count)
        {
            if (count <= 0) return 0;
            if (count == 1) return 0;
            int next = Random.Range(0, count);
            if (next == last) next = (next + 1) % count;
            return next;
        }
    }
}
