using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VEIL.World
{
    /// <summary>
    /// Runtime owner of the chapter post-processing stack. Binds to the scene's
    /// GlobalPostFx volume, applies the quality gate (Low: bloom off, Medium:
    /// standard, High: full cinematic layer) and exposes safe temporary pulses
    /// for cinematic events. Every pulse captures the chapter baseline and
    /// restores it exactly, so temporary events can never permanently corrupt
    /// the authored grading.
    /// </summary>
    public class VeilPostFxDirector : MonoBehaviour
    {
        private static VeilPostFxDirector _instance;

        private Volume _volume;
        private Bloom _bloom;
        private Vignette _vignette;
        private ColorAdjustments _color;
        private ChromaticAberration _chromatic;

        private float _baseBloomIntensity;
        private float _baseColorContrast;
        private float _baseColorSaturation;
        private float _baseColorHueShift;
        private float _baseVignetteIntensity;
        private bool _captured;
        private Coroutine _activePulse;

        public static VeilPostFxDirector Instance => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate() => EnsureExists();

        public static void EnsureExists()
        {
            if (_instance != null) return;
            var go = new GameObject("VeilPostFxDirector");
            go.AddComponent<VeilPostFxDirector>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            Core.VeilSettings.EnsureLoaded();
            Core.VeilSettings.SettingsChanged += ApplyQualityGate;
            Core.GameEvents.EchoShardCollected += OnEchoShardCollected;
            Core.GameEvents.BossEngaged += OnBossEngaged;
            Core.GameEvents.BossDefeated += OnBossDefeated;
            Core.GameEvents.RegionEntered += OnRegionEntered;
            StartCoroutine(BindWhenVolumeReady());
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            Core.VeilSettings.SettingsChanged -= ApplyQualityGate;
            Core.GameEvents.EchoShardCollected -= OnEchoShardCollected;
            Core.GameEvents.BossEngaged -= OnBossEngaged;
            Core.GameEvents.BossDefeated -= OnBossDefeated;
            Core.GameEvents.RegionEntered -= OnRegionEntered;
        }

        private IEnumerator BindWhenVolumeReady()
        {
            for (int attempt = 0; attempt < 60 && _volume == null; attempt++)
            {
                BindSceneVolume();
                if (_volume != null) break;
                yield return new WaitForSeconds(0.5f);
            }
            ApplyQualityGate();
        }

        /// <summary>Finds and binds the active scene's GlobalPostFx volume.</summary>
        public void BindSceneVolume()
        {
            var found = FindFirstObjectByType<Volume>();
            if (found == null || found.sharedProfile == null) return;
            Bind(found);
        }

        private void Bind(Volume volume)
        {
            _volume = volume;
            _volume.profile.TryGet(out _bloom);
            _volume.profile.TryGet(out _vignette);
            _volume.profile.TryGet(out _color);
            _volume.profile.TryGet(out _chromatic);

            if (_bloom != null) _baseBloomIntensity = _bloom.intensity.value;
            if (_vignette != null) _baseVignetteIntensity = _vignette.intensity.value;
            if (_color != null)
            {
                _baseColorContrast = _color.contrast.value;
                _baseColorSaturation = _color.saturation.value;
                _baseColorHueShift = _color.hueShift.value;
            }
            _captured = true;
            ApplyQualityGate();
        }

        /// <summary>
        /// Quality gate: Low disables bloom and chromatic aberration entirely,
        /// Medium keeps the authored chapter grading, High enables the full
        /// cinematic layer (chromatic aberration where the chapter defines it).
        /// </summary>
        public void ApplyQualityGate()
        {
            if (!_captured) return;
            var preset = Core.VeilSettings.Quality;
            if (_bloom != null)
            {
                _bloom.active = preset != Core.VeilQualityPreset.Low;
                _bloom.highQualityFiltering.overrideState = true;
                _bloom.highQualityFiltering.value = preset == Core.VeilQualityPreset.High;
            }
            if (_chromatic != null)
                _chromatic.active = preset == Core.VeilQualityPreset.High;
        }

        /// <summary>
        /// Generic temporary pulse. Applies the delta, holds it for the
        /// duration, then restores the captured chapter baseline. A new pulse
        /// cancels the previous one and restores first, so effects never stack
        /// into a corrupted baseline.
        /// </summary>
        public void Pulse(float bloomDelta, float contrastDelta, float saturationDelta,
            float vignetteDelta, float duration)
        {
            if (!_captured) return;
            if (_activePulse != null) StopCoroutine(_activePulse);
            RestoreBaseline();
            _activePulse = StartCoroutine(PulseRoutine(
                bloomDelta, contrastDelta, saturationDelta, vignetteDelta, duration));
        }

        /// <summary>Memory discovery glow: warm bloom surge, softened contrast.</summary>
        public void PlayMemoryGlow() => Pulse(0.55f, -4f, 6f, -0.06f, 1.6f);

        /// <summary>Boss introduction: darker, higher contrast, heavier vignette.</summary>
        public void PlayBossIntro() => Pulse(-0.25f, 10f, -10f, 0.14f, 2.4f);

        /// <summary>Boss defeat: bright exhale, blooming glow, gentle saturation.</summary>
        public void PlayBossDefeat() => Pulse(0.9f, -8f, 10f, -0.12f, 3.2f);

        /// <summary>Chapter transition: brief bloom bloom-out then baseline.</summary>
        public void PlayChapterTransition() => Pulse(0.4f, 0f, 4f, -0.05f, 1.2f);

        /// <summary>Final Heart of the Veil cinematic: luminous teal surge.</summary>
        public void PlayFinalCinematic() => Pulse(1.1f, -6f, 14f, -0.15f, 4.5f);

        private IEnumerator PulseRoutine(float bloomDelta, float contrastDelta,
            float saturationDelta, float vignetteDelta, float duration)
        {
            const float attack = 0.25f;
            float t = 0f;
            while (t < attack)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / attack);
                Apply(bloomDelta, contrastDelta, saturationDelta, vignetteDelta, k);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(Mathf.Max(0f, duration - attack));

            const float release = 0.6f;
            t = 0f;
            while (t < release)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / release);
                Apply(bloomDelta, contrastDelta, saturationDelta, vignetteDelta, k);
                yield return null;
            }

            RestoreBaseline();
            _activePulse = null;
        }

        private void Apply(float bloomDelta, float contrastDelta, float saturationDelta,
            float vignetteDelta, float k)
        {
            if (_bloom != null) _bloom.intensity.value = _baseBloomIntensity + bloomDelta * k;
            if (_color != null)
            {
                _color.contrast.value = _baseColorContrast + contrastDelta * k;
                _color.saturation.value = _baseColorSaturation + saturationDelta * k;
            }
            if (_vignette != null) _vignette.intensity.value = _baseVignetteIntensity + vignetteDelta * k;
        }

        private void RestoreBaseline()
        {
            if (!_captured) return;
            if (_bloom != null) _bloom.intensity.value = _baseBloomIntensity;
            if (_color != null)
            {
                _color.contrast.value = _baseColorContrast;
                _color.saturation.value = _baseColorSaturation;
                _color.hueShift.value = _baseColorHueShift;
            }
            if (_vignette != null) _vignette.intensity.value = _baseVignetteIntensity;
        }

        private void OnEchoShardCollected(int total) => PlayMemoryGlow();
        private void OnBossEngaged(Bosses.BossBase boss) => PlayBossIntro();
        private void OnBossDefeated(Bosses.BossBase boss) => PlayBossDefeat();
        private void OnRegionEntered(string regionId) => PlayChapterTransition();
    }
}
