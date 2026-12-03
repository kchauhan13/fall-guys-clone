using UnityEngine;

namespace Tumble.Presentation
{
    // Values live on the asset. The Start column in docs/game-feel.md ("Animation") is the reference.
    // See docs/specs/SPEC-012-runner-animation.md.
    [CreateAssetMenu(menuName = "Tumble/Runner Animation Profile", fileName = "RunnerAnimationProfile")]
    public sealed class RunnerAnimationProfile : ScriptableObject
    {
        [Header("Locomotion")]
        [Tooltip("Ground speed (m/s) at which the Walk clip's feet stop sliding. Calibrated per clip.")]
        public float walkCycleSpeed;
        [Tooltip("Ground speed (m/s) at which the Run clip's feet stop sliding. Calibrated per clip.")]
        public float runCycleSpeed;
        [Tooltip("Seconds of damping on the locomotion blend.")]
        public float locomotionBlendDamp;

        [Header("Airborne")]
        [Tooltip("Vertical speed (m/s) at which the Rise or Fall pose is fully weighted.")]
        public float airBlendSpeedBand;
        [Tooltip("Seconds without ground before a non-jump fall shows the air pose.")]
        public float airPoseDelay;

        [Header("Transitions")]
        [Tooltip("Fixed crossfade, in seconds, for every Animator transition.")]
        public float stateCrossfade;

        [Header("Turn lean")]
        [Tooltip("Degrees")]
        public float maxTurnLean;
        [Tooltip("Lateral acceleration (m/s^2) at which the lean reaches its maximum.")]
        public float leanFullLateralAccel;
        public float turnLeanResponsiveness;

        [Header("Jump stretch")]
        [Tooltip("Fraction of height gained at the instant of takeoff. Volume is preserved.")]
        public float jumpStretch;
        [Tooltip("Seconds for the takeoff stretch to settle.")]
        public float jumpStretchDuration;

        [Header("Jump chain (SPEC-013)")]
        [Tooltip("Extra takeoff stretch per chain stage after the first, as a multiple of jumpStretch.")]
        public float chainStretchBonus;
        [Tooltip("Seconds for the triple jump's front flip.")]
        public float tripleFlipDuration;
        [Tooltip("Height of the flip pivot above the feet (body centre), in metres.")]
        public float flipPivotHeight;
        [Tooltip("Seconds for the side flip's sideways somersault (SPEC-014).")]
        public float sideFlipDuration;
        [Tooltip("Seconds for the forward roll out of a dive (SPEC-015).")]
        public float rolloutFlipDuration;

        [Header("Landing squash")]
        [Tooltip("Fraction of height lost at the strongest squash.")]
        public float landSquash;
        [Tooltip("Impact speed (m/s) that produces the full squash.")]
        public float landSquashFullImpact;
        [Tooltip("Seconds for the whole squash, small rebound stretch, and settle.")]
        public float landSquashDuration;
    }
}
