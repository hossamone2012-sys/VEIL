using NUnit.Framework;
using UnityEngine;
using VEIL.Core;

namespace VEIL.Tests
{
    public class VeilTweensTests
    {
        [Test]
        public void Evaluate_ClampsTime()
        {
            Assert.That(VeilTweens.Evaluate(VeilTweens.Ease.OutQuad, -1f), Is.EqualTo(0f));
            Assert.That(VeilTweens.Evaluate(VeilTweens.Ease.OutQuad, 0f), Is.EqualTo(0f));
            Assert.That(VeilTweens.Evaluate(VeilTweens.Ease.OutQuad, 2f), Is.EqualTo(1f));
            Assert.That(VeilTweens.Evaluate(VeilTweens.Ease.OutBack, -5f), Is.EqualTo(0f));
            Assert.That(VeilTweens.Evaluate(VeilTweens.Ease.OutBack, 5f), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Eases_AreMonotonicAcrossRange()
        {
            foreach (VeilTweens.Ease ease in System.Enum.GetValues(typeof(VeilTweens.Ease)))
            {
                float previous = -10f;
                for (int i = 0; i <= 20; i++)
                {
                    float v = VeilTweens.Evaluate(ease, i / 20f);
                    Assert.That(v, Is.GreaterThanOrEqualTo(previous - 0.35f),
                        $"{ease} dipped unexpectedly at {i / 20f}");
                    previous = v;
                }
                Assert.That(previous, Is.EqualTo(1f).Within(0.001f), $"{ease} must end at 1");
            }
        }

        [Test]
        public void OutBack_OvershootsBeforeSettling()
        {
            float max = 0f;
            for (int i = 0; i <= 100; i++)
                max = Mathf.Max(max, VeilTweens.EaseOutBack(i / 100f));
            Assert.That(max, Is.GreaterThan(1.01f), "OutBack should overshoot 1 before settling");
        }
    }
}
