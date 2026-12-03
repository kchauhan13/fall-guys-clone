using Tumble.Simulation;
using UnityEngine;

namespace Tumble.Presentation
{
    // Drives the runner's Animator and two procedural layers (turn lean, landing squash) from the motor.
    // Read-only toward simulation: never writes velocity, rotation, state, or constraints (ADR-0001).
    // Lives on the Visual child; the skinned model with its Animator is a child of this object.
    // See docs/specs/SPEC-012-runner-animation.md.
    public sealed class RunnerAnimator : MonoBehaviour, IMotorEvents
    {
        public static readonly int SpeedParam = Animator.StringToHash("Speed");
        public static readonly int LocomotionScaleParam = Animator.StringToHash("LocomotionScale");
        public static readonly int VerticalSpeedParam = Animator.StringToHash("VerticalSpeed");
        public static readonly int AirborneParam = Animator.StringToHash("Airborne");
        public static readonly int DivingParam = Animator.StringToHash("Diving");
        public static readonly int GettingUpParam = Animator.StringToHash("GettingUp");
        public static readonly int GetUpScaleParam = Animator.StringToHash("GetUpScale");
        public static readonly int FlipParam = Animator.StringToHash("Flip");

        // Blend coordinates used by AC_Runner. The profile maps real speeds onto them at runtime,
        // so recalibrating a clip never requires rebuilding the controller.
        public const float IdleCoord = 0f;
        public const float WalkCoord = 1f;
        public const float RunCoord = 2f;

        const float MinSpeed = 0.05f;

        [SerializeField] RunnerAnimationProfile profile;
        [Tooltip("Same asset GymBootstrap passes to the motor. Used only for getUpDuration.")]
        [SerializeField] MovementProfile movementProfile;
        [SerializeField] Animator animator;
        [Tooltip("Length in seconds of the GetUp clip at 1x. Filled in by the animator builder.")]
        [SerializeField] float getUpClipLength = 1f;

        PlayerMotor motor;
        Rigidbody body;

        bool jumpedThisAir;
        float ungroundedTime;
        float lastYaw;
        float lean;
        float squashAmount;
        float squashTime = float.PositiveInfinity;
        float stretchTime = float.PositiveInfinity;
        float stretchScale = 1f;
        float flipTime = float.PositiveInfinity;
        float sideFlipTime = float.PositiveInfinity;
        float rolloutFlipTime = float.PositiveInfinity;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            body = GetComponentInParent<Rigidbody>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        void OnEnable()
        {
            motor.AddListener(this);
            lastYaw = motor.transform.eulerAngles.y;
        }

        void OnDisable() => motor.RemoveListener(this);

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            MotorState state = motor.State;
            bool upright = state == MotorState.Upright;
            Vector3 velocity = body.velocity;
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;

            // Airborne: immediate on a jump, delayed for a walk-off so probe flicker never pops the pose.
            if (motor.Grounded)
            {
                ungroundedTime = 0f;
                jumpedThisAir = false;
            }
            else
            {
                ungroundedTime += dt;
            }
            bool airborne = upright && !motor.Grounded && (jumpedThisAir || ungroundedTime >= profile.airPoseDelay);

            animator.SetFloat(SpeedParam, LocomotionCoord(horizontalSpeed), profile.locomotionBlendDamp, dt);
            animator.SetFloat(LocomotionScaleParam,
                horizontalSpeed > profile.runCycleSpeed && profile.runCycleSpeed > 0f
                    ? horizontalSpeed / profile.runCycleSpeed
                    : 1f);
            animator.SetFloat(VerticalSpeedParam,
                profile.airBlendSpeedBand > 0f ? Mathf.Clamp(velocity.y / profile.airBlendSpeedBand, -1f, 1f) : 0f);
            animator.SetBool(AirborneParam, airborne);
            animator.SetBool(DivingParam, state == MotorState.Diving);
            animator.SetBool(GettingUpParam, state == MotorState.GettingUp);
            animator.SetFloat(GetUpScaleParam,
                movementProfile != null && movementProfile.getUpDuration > 0f
                    ? getUpClipLength / movementProfile.getUpDuration
                    : 1f);
            animator.SetBool(FlipParam, upright && (Flipping || SideFlipping || RolloutFlipping));

            UpdateLean(upright, horizontalSpeed, dt);
            UpdateSquash(dt);
            ApplyVisualTransform();
        }

        float LocomotionCoord(float speed)
        {
            if (speed < MinSpeed)
                return IdleCoord;
            float walk = Mathf.Max(profile.walkCycleSpeed, MinSpeed);
            if (speed <= walk)
                return Mathf.Lerp(IdleCoord, WalkCoord, speed / walk);
            float run = Mathf.Max(profile.runCycleSpeed, walk + MinSpeed);
            return Mathf.Lerp(WalkCoord, RunCoord, (speed - walk) / (run - walk));
        }

        void UpdateLean(bool upright, float horizontalSpeed, float dt)
        {
            float yaw = motor.transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) * Mathf.Deg2Rad / dt;
            lastYaw = yaw;

            float target = 0f;
            if (upright && motor.Grounded && profile.leanFullLateralAccel > 0f)
            {
                // Centripetal acceleration of the turn; positive yaw rate is a right turn.
                float lateral = yawRate * horizontalSpeed;
                target = -profile.maxTurnLean * Mathf.Clamp(lateral / profile.leanFullLateralAccel, -1f, 1f);
            }
            lean = Mathf.Lerp(lean, target, MotorMath.ExponentialBlend(profile.turnLeanResponsiveness, dt));
        }

        bool Flipping => profile.tripleFlipDuration > 0f && flipTime < profile.tripleFlipDuration;
        bool SideFlipping => profile.sideFlipDuration > 0f && sideFlipTime < profile.sideFlipDuration;
        bool RolloutFlipping => profile.rolloutFlipDuration > 0f && rolloutFlipTime < profile.rolloutFlipDuration;

        void UpdateSquash(float dt)
        {
            squashTime += dt;
            stretchTime += dt;
            flipTime += dt;
            sideFlipTime += dt;
            rolloutFlipTime += dt;
        }

        // Full turn in degrees, eased so it winds up, whips round, and settles.
        static float EasedTurn(float time, float duration, float startDegrees = 0f)
        {
            float t = time / duration;
            return Mathf.Lerp(startDegrees, 360f, t * t * (3f - 2f * t));
        }

        float FlipAngle() => Flipping ? EasedTurn(flipTime, profile.tripleFlipDuration) : 0f;

        // Side somersault rolls around the facing axis (SPEC-014 rule 7).
        float SideFlipAngle() => SideFlipping ? -EasedTurn(sideFlipTime, profile.sideFlipDuration) : 0f;

        // The rollout carries the dive's forward pitch on around a full turn (SPEC-015 rule 7).
        float RolloutAngle()
        {
            if (!RolloutFlipping)
                return 0f;
            float startPitch = movementProfile != null ? movementProfile.divePitch : 0f;
            return EasedTurn(rolloutFlipTime, profile.rolloutFlipDuration, startPitch);
        }

        void ApplyVisualTransform()
        {
            // Positive = squashed (shorter), negative = stretched (taller).
            float squash = 0f;
            if (profile.landSquashDuration > 0f && squashTime < profile.landSquashDuration)
            {
                // Squash, a small rebound stretch near two thirds of the way, then settle at rest.
                float t = squashTime / profile.landSquashDuration;
                squash = squashAmount * (1f - t) * Mathf.Cos(t * 1.5f * Mathf.PI);
            }

            if (profile.jumpStretchDuration > 0f && stretchTime < profile.jumpStretchDuration)
            {
                float t = stretchTime / profile.jumpStretchDuration;
                squash -= profile.jumpStretch * stretchScale * (1f - t) * (1f - t);
            }

            // Volume-preserving squash from the feet pivot.
            float y = 1f - squash;
            float xz = 1f / Mathf.Sqrt(Mathf.Max(y, 0.01f));
            Vector3 scale = new Vector3(xz, y, xz);
            Quaternion rotation = Quaternion.Euler(FlipAngle() + RolloutAngle(), 0f, 0f)
                * Quaternion.Euler(0f, 0f, lean + SideFlipAngle());

            // Rotate about the body centre, not the feet, so the flip spins in place over the capsule.
            Vector3 pivot = new Vector3(0f, profile.flipPivotHeight, 0f);
            Vector3 scaledPivot = Vector3.Scale(scale, pivot);
            transform.localScale = scale;
            transform.localRotation = rotation;
            transform.localPosition = scaledPivot - rotation * scaledPivot;
        }

        // IMotorEvents. Called from the motor's fixed tick; only latches presentation state here.
        public void Jumped(PlayerId id)
        {
            jumpedThisAir = true;
            stretchTime = 0f;
            bool side = motor.SideFlip;
            int stage = side ? 3 : Mathf.Max(1, motor.JumpStage);
            stretchScale = 1f + profile.chainStretchBonus * (stage - 1);
            flipTime = !side && stage == 3 ? 0f : float.PositiveInfinity;
            sideFlipTime = side ? 0f : float.PositiveInfinity;
            rolloutFlipTime = motor.Rollout ? 0f : float.PositiveInfinity;
        }

        public void Landed(PlayerId id, float impactSpeed)
        {
            flipTime = float.PositiveInfinity;
            sideFlipTime = float.PositiveInfinity;
            rolloutFlipTime = float.PositiveInfinity;
            if (profile.landSquashFullImpact <= 0f)
                return;
            squashAmount = profile.landSquash * Mathf.Clamp01(impactSpeed / profile.landSquashFullImpact);
            squashTime = 0f;
        }

        public void Dived(PlayerId id) { }
        public void GotUp(PlayerId id) { }
        public void Grabbed(PlayerId id) { }
        public void GrabBroke(PlayerId id) { }
    }
}
