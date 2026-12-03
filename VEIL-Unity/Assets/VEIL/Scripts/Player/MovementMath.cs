using UnityEngine;

namespace VEIL.Player
{
    /// <summary>Pure movement math (unit-testable, frame-rate independent).</summary>
    public static class MovementMath
    {
        /// <summary>Acceleration toward a target horizontal speed, exponential smoothing in seconds.</summary>
        public static float Accelerate(float current, float target, float accelTime, float deltaTime)
        {
            if (accelTime <= 0f) return target;
            float rate = 1f - Mathf.Exp(-deltaTime / accelTime);
            return Mathf.Lerp(current, target, rate);
        }

        /// <summary>Coyote time: true while still within the grace window after leaving ground.</summary>
        public static bool CoyoteActive(float timeSinceGrounded, float coyoteDuration)
        {
            return timeSinceGrounded <= coyoteDuration;
        }

        /// <summary>Jump buffering: true when a press happened within the buffer window.</summary>
        public static bool JumpBuffered(float timeSincePress, float bufferDuration)
        {
            return timeSincePress <= bufferDuration;
        }

        /// <summary>Variable-height jump: cut upward velocity when the button is released early.</summary>
        public static float JumpCut(float verticalVelocity, float cutMultiplier)
        {
            if (verticalVelocity <= 0f) return verticalVelocity;
            return verticalVelocity * cutMultiplier;
        }

        /// <summary>Dash velocity from distance and duration.</summary>
        public static float DashSpeed(float dashDistance, float dashDuration)
        {
            return dashDuration <= 0f ? 0f : dashDistance / dashDuration;
        }
    }

    [System.Serializable]
    public class MovementConfig
    {
        [Header("Run")]
        public float runSpeed = 7.5f;
        public float groundAccelTime = 0.06f;
        public float airAccelTime = 0.12f;

        [Header("Jump")]
        public float jumpVelocity = 14.5f;
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.14f;
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
        public float fallGravityMultiplier = 1.65f;
        public float maxFallSpeed = 26f;
        public int maxAirJumps = 1;

        [Header("Dash")]
        public float dashDistance = 4.2f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 0.55f;
        public bool dashGrantsInvulnerability = true;

        [Header("Wall")]
        public float wallSlideSpeed = 3.2f;
        public float wallJumpUpVelocity = 13.5f;
        public float wallJumpPushVelocity = 8.5f;
        public float wallStickTime = 0.14f;

        [Header("Knockback")]
        public float knockbackRecoveryTime = 0.22f;
    }
}
