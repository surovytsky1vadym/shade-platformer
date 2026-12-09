using UnityEngine;

namespace Shade.Player
{
    /// <summary>
    /// All player movement tuning in one asset. Designers edit heights/times in units and seconds;
    /// physics values (gravity, launch velocities) are derived so the jump arc stays consistent.
    /// </summary>
    [CreateAssetMenu(menuName = "Shade/Player Movement Config", fileName = "PlayerMovementConfig")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Header("Run")]
        [Tooltip("Top horizontal speed, units/s.")]
        public float maxRunSpeed = 8.5f;
        [Tooltip("Ground acceleration when pressing in the direction of movement.")]
        public float groundAcceleration = 85f;
        [Tooltip("Ground braking when there is no input.")]
        public float groundDeceleration = 110f;
        [Tooltip("Acceleration used when pressing against current velocity (snappy turnarounds).")]
        public float turnAcceleration = 160f;

        [Header("Air control")]
        public float airAcceleration = 60f;
        public float airDeceleration = 30f;
        public float airTurnAcceleration = 95f;

        [Header("Jump arc")]
        [Tooltip("Apex height of a full (held) ground jump, units.")]
        public float jumpHeight = 3.3f;
        [Tooltip("Seconds from take-off to apex for a full jump.")]
        public float timeToApex = 0.38f;
        [Tooltip("Gravity multiplier while falling — makes the arc land faster than it rises.")]
        public float fallGravityMultiplier = 1.65f;
        [Tooltip("Gravity multiplier after jump is released early (variable jump height).")]
        public float jumpCutGravityMultiplier = 2.4f;
        [Tooltip("Near the apex (|vy| below threshold) gravity is reduced while jump is held — floaty hang time.")]
        public float apexThreshold = 1.6f;
        public float apexGravityMultiplier = 0.55f;
        public float maxFallSpeed = 19f;

        [Header("Jump forgiveness")]
        [Tooltip("Can still jump this long after walking off a ledge.")]
        public float coyoteTime = 0.1f;
        [Tooltip("Jump pressed this long before landing still triggers on touchdown.")]
        public float jumpBufferTime = 0.12f;

        [Header("Double jump")]
        public bool doubleJumpEnabled = true;
        public float doubleJumpHeight = 2.4f;

        [Header("Dash")]
        public bool dashEnabled = true;
        public float dashSpeed = 23f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 0.28f;
        [Tooltip("Horizontal speed kept after the dash, as a multiplier of maxRunSpeed.")]
        public float dashEndSpeedMultiplier = 1.15f;
        [Tooltip("Short hang after dash ends (no gravity) so the move reads clearly.")]
        public float dashHangTime = 0.04f;

        [Header("Wall slide / wall jump")]
        public bool wallJumpEnabled = true;
        public float wallSlideMaxSpeed = 3.2f;
        public float wallSlideAcceleration = 40f;
        [Tooltip("Pressing away from the wall for this long detaches from it.")]
        public float wallStickTime = 0.12f;
        public Vector2 wallJumpVelocity = new Vector2(10.5f, 15.5f);
        [Tooltip("Air control is removed right after a wall jump and restored over this time.")]
        public float wallJumpControlLock = 0.16f;
        [Tooltip("Can still wall-jump this long after leaving the wall.")]
        public float wallCoyoteTime = 0.08f;

        [Header("Knockback")]
        public Vector2 knockbackVelocity = new Vector2(8f, 9f);
        public float knockbackControlLock = 0.25f;

        [Header("Health")]
        [Tooltip("Hearts at the start and after a respawn.")]
        [Min(1)] public int maxHearts = 3;

        [Header("Hurt / death / attack")]
        [Tooltip("Time without control after taking a hit.")]
        public float hurtDuration = 0.35f;
        [Tooltip("Invulnerability after the hurt stun ends.")]
        public float invulnerabilityTime = 1f;
        [Tooltip("Time in the death state before the player is respawned.")]
        public float deathDuration = 1.1f;
        [Tooltip("Length of the katana swing (matches the attack clip).")]
        public float attackDuration = 0.38f;
        [Tooltip("Hit box of the slash, relative to the feet; x is mirrored by facing.")]
        public Vector2 attackBoxCenter = new Vector2(0.95f, 0.7f);
        public Vector2 attackBoxSize = new Vector2(1.5f, 1.1f);
        [Tooltip("Sweep box of the dash (it is an attack), relative to the feet; x is mirrored by facing.")]
        public Vector2 dashBoxCenter = new Vector2(0.45f, 0.7f);
        public Vector2 dashBoxSize = new Vector2(2.1f, 1.5f);
        [Tooltip("Horizontal push away from an armored enemy when the slash is blocked while invulnerable.")]
        public float blockPushback = 9f;
        [Tooltip("Short loss of air control after a blocked slash.")]
        public float blockControlLock = 0.12f;
        [Tooltip("Freeze-frame length (real seconds) when a slash kills an enemy.")]
        public float hitStopDuration = 0.05f;

        // ---- Derived values -------------------------------------------------------------

        /// <summary>Gravity acceleration (positive number) that produces jumpHeight at timeToApex.</summary>
        public float Gravity => 2f * jumpHeight / (timeToApex * timeToApex);

        public float JumpVelocity => 2f * jumpHeight / timeToApex;

        public float DoubleJumpVelocity => Mathf.Sqrt(2f * Gravity * doubleJumpHeight);

        /// <summary>Rigidbody2D.gravityScale that yields <see cref="Gravity"/> with the project gravity.</summary>
        public float GravityScale => Gravity / Mathf.Abs(Physics2D.gravity.y);
    }
}
