using UnityEngine;

namespace VEIL.World
{
    /// <summary>
    /// Global wind director: produces a smooth, deterministic gust profile
    /// (layered sines, no physics simulation) consumed by WindSway and other
    /// environmental motion. One instance is created on scene load.
    /// </summary>
    public class VeilWind : MonoBehaviour
    {
        public static VeilWind Instance { get; private set; }

        [SerializeField] private float baseIntensity = 0.35f;
        [SerializeField] private float gustStrength = 0.45f;
        [SerializeField] private float gustFrequency = 0.11f;
        [SerializeField] private float turbulenceFrequency = 0.63f;
        [Range(0.05f, 1f)] public float timeScale = 1f;

        private float _seed;

        public float Direction { get; private set; } = 1f;
        public float BaseIntensity => baseIntensity;
        public float TimeScale => timeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("VeilWind");
            DontDestroyOnLoad(go);
            go.AddComponent<VeilWind>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            Direction = Random.value < 0.5f ? -1f : 1f;
            _seed = Random.value * 1000f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Current wind intensity in [0, baseIntensity + gustStrength].</summary>
        public float SampleIntensity(float time)
        {
            float t = (time + _seed) * timeScale;
            float gust = Mathf.Sin(t * gustFrequency * Mathf.PI * 2f);
            float turbulence = Mathf.Sin(t * turbulenceFrequency * Mathf.PI * 2f + 1.7f);
            float value = baseIntensity + gustStrength * (0.6f * gust + 0.4f * turbulence);
            return Mathf.Clamp(value, 0f, baseIntensity + gustStrength);
        }

        public float CurrentIntensity() => SampleIntensity(Time.time);

        /// <summary>Deterministic offset for a prop identified by an arbitrary id.</summary>
        public float SamplePhase(float id)
        {
            return Mathf.Repeat(id * 0.6180339887f, 1f) * Mathf.PI * 2f;
        }
    }
}
