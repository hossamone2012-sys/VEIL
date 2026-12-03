using NUnit.Framework;
using UnityEngine;
using VEIL.Player;

namespace VEIL.Tests
{
    public class MovementMathTests
    {
        [Test]
        public void Accelerate_ReachesTargetOverTime()
        {
            float v = 0f;
            for (int i = 0; i < 240; i++) v = MovementMath.Accelerate(v, 7.5f, 0.06f, 1f / 60f);
            Assert.AreEqual(7.5f, v, 0.05f);
        }

        [Test]
        public void Accelerate_ZeroAccelTime_SnapsToTarget()
        {
            Assert.AreEqual(5f, MovementMath.Accelerate(1f, 5f, 0f, 1f / 60f), 0.0001f);
        }

        [Test]
        public void CoyoteActive_RespectsWindow()
        {
            Assert.IsTrue(MovementMath.CoyoteActive(0.05f, 0.12f));
            Assert.IsTrue(MovementMath.CoyoteActive(0.12f, 0.12f));
            Assert.IsFalse(MovementMath.CoyoteActive(0.13f, 0.12f));
        }

        [Test]
        public void JumpBuffered_RespectsWindow()
        {
            Assert.IsTrue(MovementMath.JumpBuffered(0.1f, 0.14f));
            Assert.IsFalse(MovementMath.JumpBuffered(0.2f, 0.14f));
        }

        [Test]
        public void JumpCut_OnlyAffectsUpwardVelocity()
        {
            Assert.AreEqual(10f * 0.45f, MovementMath.JumpCut(10f, 0.45f), 0.0001f);
            Assert.AreEqual(-10f, MovementMath.JumpCut(-10f, 0.45f), 0.0001f);
        }

        [Test]
        public void DashSpeed_DistanceOverDuration()
        {
            Assert.AreEqual(26.25f, MovementMath.DashSpeed(4.2f, 0.16f), 0.01f);
            Assert.AreEqual(0f, MovementMath.DashSpeed(4.2f, 0f), 0.0001f);
        }
    }
}
