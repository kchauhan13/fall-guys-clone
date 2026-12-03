using UnityEngine;

namespace Tumble.Simulation
{
    // Values live on the asset. The Start column in docs/game-feel.md is the reference.
    [CreateAssetMenu(menuName = "Tumble/Movement Profile", fileName = "MovementProfile")]
    public sealed class MovementProfile : ScriptableObject
    {
        [Header("Move")]
        public float maxGroundSpeed;
        public float groundAcceleration;
        public float groundDeceleration;
        public float turnResponsiveness;
        public float airControlMultiplier;
        [Tooltip("Degrees")]
        public float slopeLimit;

        [Header("Jump")]
        public float jumpSpeed;
        public float riseGravityMultiplier;
        public float lowJumpGravityMultiplier;
        public float fallGravityMultiplier;
        public float coyoteTime;
        public float jumpBufferTime;

        [Header("Jump chain (SPEC-013)")]
        [Tooltip("Launch speed of the second jump in a chain.")]
        public float doubleJumpSpeed;
        [Tooltip("Launch speed of the third jump in a chain. It cannot be cut short.")]
        public float tripleJumpSpeed;
        [Tooltip("Seconds after landing in which the next jump continues the chain.")]
        public float jumpChainWindow;
        [Tooltip("Horizontal speed (m/s) the third jump needs; slower gives an ordinary jump.")]
        public float tripleJumpMinSpeed;

        [Header("Side flip (SPEC-014)")]
        [Tooltip("Launch speed of the side flip. It cannot be cut short.")]
        public float sideFlipSpeed;
        [Tooltip("Horizontal speed (m/s) along the new stick direction at takeoff.")]
        public float sideFlipForwardSpeed;
        [Tooltip("Ground speed (m/s) the runner must have for a turnaround to count.")]
        public float sideFlipMinSpeed;
        [Tooltip("Degrees between stick and velocity for a turnaround.")]
        public float sideFlipTurnAngle;
        [Tooltip("Seconds after the last turnaround tick in which a jump still side flips.")]
        public float sideFlipWindow;

        [Header("Dive")]
        public float diveSpeed;
        public float diveUpImpulse;
        public float diveDuration;
        public float diveCooldown;
        [Tooltip("Horizontal speed under which the dive slide ends and the runner gets back up.")]
        public float diveRecoverSpeed;
        [Tooltip("Degrees of forward pitch for the belly dive. The motor drives this, not physics.")]
        public float divePitch;
        [Tooltip("Seconds for the body to reach the full dive pitch.")]
        public float divePitchTime;

        [Header("Dive rollout (SPEC-015)")]
        [Tooltip("Launch speed of the rollout out of a dive. Horizontal speed is kept. It cannot be cut short.")]
        public float rolloutSpeed;
        [Tooltip("Shortest dive, in seconds, before a jump press rolls out.")]
        public float rolloutDelay;

        [Header("Get up")]
        [Tooltip("Seconds for the motor to slerp the body back upright after a dive.")]
        public float getUpDuration;

        [Header("Grab")]
        public float grabRange;
        public float grabBreakDistance;
    }
}
