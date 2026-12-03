using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VEIL.Core
{
    /// <summary>
    /// Lightweight original tween utility for VEIL feedback moments: checkpoint
    /// pulses, gate unlocks, shard pickups, damage flashes and UI reveals.
    /// Coroutines run on a hidden runner; pure easing math is testable in EditMode.
    /// </summary>
    public static class VeilTweens
    {
        public enum Ease
        {
            Linear,
            OutQuad,
            InOutQuad,
            OutCubic,
            OutBack,
        }

        private static TweenRunner _runner;

        private static TweenRunner Runner
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("VeilTweenRunner");
                    if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(go);
                    go.hideFlags = HideFlags.HideInHierarchy;
                    _runner = go.AddComponent<TweenRunner>();
                }
                return _runner;
            }
        }

        public static float Evaluate(Ease ease, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.OutQuad: return EaseOutQuad(t);
                case Ease.InOutQuad: return EaseInOutQuad(t);
                case Ease.OutCubic: return EaseOutCubic(t);
                case Ease.OutBack: return EaseOutBack(t);
                default: return t;
            }
        }

        public static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

        public static float EaseInOutQuad(float t) =>
            t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);

        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>Springy scale pulse around the target's original scale.</summary>
        public static void PunchScale(Component target, float amplitude, float duration) =>
            Start(target, PunchScaleRoutine(target.transform, amplitude, duration));

        /// <summary>Scales target up to `scale` (relative to original) with an eased pop.</summary>
        public static void ScaleIn(Component target, float duration, float from = 0.85f) =>
            Start(target, ScaleRoutine(target.transform, from, 1f, duration, Ease.OutBack));

        /// <summary>Moves target along Y by `deltaY` with easing; returns via callback.</summary>
        public static void MoveY(Component target, float deltaY, float duration, Ease ease, Action done = null) =>
            Start(target, MoveYRoutine(target.transform, deltaY, duration, ease, done));

        /// <summary>Horizontal position punch, e.g. gate unlock shake.</summary>
        public static void PunchPositionX(Component target, float amplitude, float duration) =>
            Start(target, PunchXRoutine(target.transform, amplitude, duration));

        /// <summary>Fades a canvas group to an alpha value.</summary>
        public static void Fade(CanvasGroup target, float to, float duration, Action done = null) =>
            Start(target, FadeRoutine(target, to, duration, done));

        /// <summary>Flashes a sprite to `flash` color then restores the original.</summary>
        public static void Flash(SpriteRenderer target, Color flash, float duration) =>
            Start(target, FlashRoutine(target, flash, duration));

        private static void Start(object key, IEnumerator routine) => Runner.Begin(key, routine);

        private static IEnumerator PunchScaleRoutine(Transform t, float amplitude, float duration)
        {
            Vector3 original = t.localScale;
            float time = 0f;
            while (t != null && time < duration)
            {
                time += Time.deltaTime;
                float phase = Mathf.Clamp01(time / duration);
                float wobble = Mathf.Sin(phase * Mathf.PI * 3f) * (1f - phase);
                float factor = 1f + wobble * amplitude;
                t.localScale = original * factor;
                yield return null;
            }
            if (t != null) t.localScale = original;
        }

        private static IEnumerator ScaleRoutine(Transform t, float from, float to, float duration, Ease ease)
        {
            Vector3 original = t.localScale;
            Vector3 start = original * from;
            Vector3 end = original * to;
            float time = 0f;
            while (t != null && time < duration)
            {
                time += Time.deltaTime;
                t.localScale = Vector3.LerpUnclamped(start, end, Evaluate(ease, time / duration));
                yield return null;
            }
            if (t != null) t.localScale = end;
        }

        private static IEnumerator MoveYRoutine(Transform t, float deltaY, float duration, Ease ease, Action done)
        {
            Vector3 original = t.position;
            Vector3 end = original + new Vector3(0f, deltaY, 0f);
            float time = 0f;
            while (t != null && time < duration)
            {
                time += Time.deltaTime;
                t.position = Vector3.LerpUnclamped(original, end, Evaluate(ease, time / duration));
                yield return null;
            }
            if (t != null)
            {
                t.position = end;
                done?.Invoke();
            }
        }

        private static IEnumerator PunchXRoutine(Transform t, float amplitude, float duration)
        {
            Vector3 original = t.position;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float phase = Mathf.Clamp01(time / duration);
                float offset = Mathf.Sin(phase * Mathf.PI * 6f) * (1f - phase) * amplitude;
                t.position = original + new Vector3(offset, 0f, 0f);
                yield return null;
            }
            t.position = original;
        }

        private static IEnumerator FadeRoutine(CanvasGroup g, float to, float duration, Action done)
        {
            float from = g.alpha;
            float time = 0f;
            if (duration <= 0f)
            {
                g.alpha = to;
            }
            else
            {
                while (time < duration)
                {
                    time += Time.deltaTime;
                    g.alpha = Mathf.Lerp(from, to, EaseOutQuad(time / duration));
                    yield return null;
                }
            }
            g.alpha = to;
            done?.Invoke();
        }

        private static IEnumerator FlashRoutine(SpriteRenderer r, Color flash, float duration)
        {
            Color original = r.color;
            r.color = flash;
            float time = 0f;
            while (r != null && time < duration)
            {
                time += Time.deltaTime;
                r.color = Color.Lerp(flash, original, EaseOutQuad(time / duration));
                yield return null;
            }
            if (r != null) r.color = original;
        }
    }

    /// <summary>Hidden host for tween coroutines; one tween per target key.</summary>
    public class TweenRunner : MonoBehaviour
    {
        private readonly Dictionary<object, Coroutine> _active = new Dictionary<object, Coroutine>();

        public void Begin(object key, IEnumerator routine)
        {
            if (_active.TryGetValue(key, out var existing) && existing != null)
                StopCoroutine(existing);
            _active[key] = StartCoroutine(Wrap(key, routine));
        }

        private IEnumerator Wrap(object key, IEnumerator routine)
        {
            yield return routine;
            _active.Remove(key);
        }
    }
}
