using NUnit.Framework;
using Is = NUnit.Framework.Is;
using UnityEngine;
using VEIL.World;

namespace VEIL.Tests
{
    public class VeilWindTests
    {
        private VeilWind CreateWind()
        {
            var go = new GameObject("TestWind");
            return go.AddComponent<VeilWind>();
        }

        [TearDown]
        public void TearDown()
        {
            if (VeilWind.Instance != null)
                Object.DestroyImmediate(VeilWind.Instance.gameObject);
        }

        [Test]
        public void SampleIntensity_IsDeterministic()
        {
            var wind = CreateWind();
            float a = wind.SampleIntensity(12.5f);
            float b = wind.SampleIntensity(12.5f);
            Assert.AreEqual(a, b, 0.0001f);
        }

        [Test]
        public void SampleIntensity_StaysWithinGustBounds()
        {
            var wind = CreateWind();
            float max = wind.BaseIntensity + wind.CurrentGustStrength();
            for (int i = 0; i <= 2000; i++)
            {
                float t = i * 0.37f;
                float value = wind.SampleIntensity(t);
                Assert.GreaterOrEqual(value, 0f, $"t={t}");
                Assert.LessOrEqual(value, max + 0.0001f, $"t={t}");
            }
        }

        [Test]
        public void SampleIntensity_ProvidesVisibleGustVariation()
        {
            var wind = CreateWind();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i <= 5000; i++)
            {
                float value = wind.SampleIntensity(i * 0.19f);
                min = Mathf.Min(min, value);
                max = Mathf.Max(max, value);
            }
            Assert.Greater(max - min, 0.1f, "wind must produce perceptible gusts");
        }

        [Test]
        public void SamplePhase_IsDeterministicAndSpread()
        {
            var wind = CreateWind();
            float a = wind.SamplePhase(17f);
            Assert.AreEqual(a, wind.SamplePhase(17f), 0.0001f);
            float b = wind.SamplePhase(91f);
            Assert.That(a, Is.Not.EqualTo(b).Within(0.001f));
        }

        [Test]
        public void TimeScale_SlowsSampling()
        {
            var wind = CreateWind();
            float full = wind.SampleIntensity(100f);
            wind.timeScale = 0.25f;
            float slow = wind.SampleIntensity(100f);
            Assert.That(slow, Is.Not.EqualTo(full).Within(0.0001f));
        }

        [Test]
        public void Bootstrap_CreatesSingleInstance()
        {
            var go = new GameObject("TestWindA");
            var first = go.AddComponent<VeilWind>();
            var secondGo = new GameObject("TestWindB");
            var second = secondGo.AddComponent<VeilWind>();
            var awake = typeof(VeilWind).GetMethod("Awake",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            awake.Invoke(first, null);
            awake.Invoke(second, null);
            Assert.AreSame(first, VeilWind.Instance);
            Object.DestroyImmediate(secondGo);
            Object.DestroyImmediate(go);
            Assert.IsTrue(VeilWind.Instance == null, "instance must be cleared after destroy");
        }
    }

    internal static class VeilWindTestAccess
    {
        public static float CurrentGustStrength(this VeilWind wind)
        {
            var field = typeof(VeilWind).GetField("gustStrength",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (float)field.GetValue(wind);
        }
    }
}
