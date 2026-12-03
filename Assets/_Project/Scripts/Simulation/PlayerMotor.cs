using System.Collections.Generic;
using UnityEngine;

namespace Tumble.Simulation
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        const float GroundProbeLift = 0.05f;
        const float GroundProbeReach = 0.12f;
        const float GroundProbeRadiusScale = 0.95f;
        // Keeps the probe from re-grounding the runner on the tick after takeoff.
        const float JumpGroundLockout = 0.1f;
        const float MinWishSqr = 0.0001f;
        // The dive only lets the stick nudge facing, so steering is a fraction of ground turning.
        const float DiveSteerScale = 0.25f;
        const RigidbodyConstraints UprightConstraints =
            RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        const RigidbodyConstraints LooseConstraints = RigidbodyConstraints.None;

        [SerializeField] CapsuleCollider capsule;
        [SerializeField] LayerMask groundMask;

        readonly JumpGate jumpGate = new JumpGate();
        readonly JumpChain jumpChain = new JumpChain();
        readonly List<IMotorEvents> listeners = new List<IMotorEvents>();

        Rigidbody body;
        MovementProfile profile;
        float facingYaw;
        float groundLockoutUntil = float.NegativeInfinity;
        Vector3 groundNormal = Vector3.up;
        Vector3 lastWrittenVelocity;

        bool jumpCutLatched;
        int preDiveJumpStage;
        float turnaroundUntil = float.NegativeInfinity;
        float rolloutBufferedUntil = float.NegativeInfinity;
        float diveStartTime;
        float diveEndTime;
        float diveCooldownUntil = float.NegativeInfinity;
        float getUpStartTime;
        Quaternion getUpFromRotation = Quaternion.identity;

        public PlayerId Id { get; private set; }
        public MotorState State { get; private set; } = MotorState.Upright;
        public bool Grounded { get; private set; }
        // Stage of the current or most recent jump (SPEC-013): 1, 2 or 3, or 0 when no chain is live.
        public int JumpStage => jumpChain.Stage;
        // True from a side flip takeoff until the next landing (SPEC-014).
        public bool SideFlip { get; private set; }
        // True from a dive rollout takeoff until the next landing (SPEC-015).
        public bool Rollout { get; private set; }
        public CapsuleCollider Capsule => capsule;
        public Vector3 Position => body.position;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (capsule == null)
                capsule = GetComponentInChildren<CapsuleCollider>();
            if (groundMask.value == 0)
                groundMask = ContractGroundMask();
            body.constraints = UprightConstraints;
            facingYaw = transform.eulerAngles.y;
        }

        // The contract fixes the ground mask: Ground and Obstacle tops count as floor.
        static LayerMask ContractGroundMask()
        {
            int mask = 0;
            int ground = LayerMask.NameToLayer("Ground");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            if (ground >= 0) mask |= 1 << ground;
            if (obstacle >= 0) mask |= 1 << obstacle;
            return mask;
        }

        public void Initialize(PlayerId id, MovementProfile movementProfile)
        {
            Id = id;
            profile = movementProfile;
        }

        public void AddListener(IMotorEvents listener) => listeners.Add(listener);
        public void RemoveListener(IMotorEvents listener) => listeners.Remove(listener);

        public void Simulate(PlayerCommand command, RoundClock clock, float dt)
        {
            if (body == null)
                return; // Play mode can tear the body down while a tick is still in flight.

            bool wasGrounded = Grounded;
            Grounded = clock.Time >= groundLockoutUntil && ProbeGround(out groundNormal);
            bool justLanded = Grounded && !wasGrounded;

            // Chain bookkeeping (SPEC-013 rule 5). JumpedSinceGrounded still describes the air time
            // that just ended, because the gate only clears it later in this tick.
            if (justLanded)
            {
                SideFlip = false;
                Rollout = false;
            }
            if (justLanded)
                jumpChain.Landed(clock.Time, State == MotorState.Upright && jumpGate.JumpedSinceGrounded);
            else if (wasGrounded && !Grounded && !jumpGate.JumpedSinceGrounded)
                jumpChain.Break(); // walked off a ledge

            if (justLanded)
            {
                float impactSpeed = Mathf.Max(0f, -lastWrittenVelocity.y);
                for (int i = 0; i < listeners.Count; i++)
                    listeners[i].Landed(Id, impactSpeed);
            }

            switch (State)
            {
                case MotorState.Upright:
                    SimulateUpright(command, clock, dt);
                    break;
                case MotorState.Diving:
                    SimulateDiving(command, clock, dt);
                    break;
                case MotorState.GettingUp:
                    SimulateGettingUp(command, clock, dt);
                    break;
                case MotorState.Grabbing:
                    break;
            }
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            facingYaw = rotation.eulerAngles.y;
            Quaternion upright = Quaternion.Euler(0f, facingYaw, 0f);

            body.position = position;
            body.rotation = upright;
            transform.SetPositionAndRotation(position, upright);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.constraints = UprightConstraints;

            State = MotorState.Upright;
            Grounded = false;
            jumpCutLatched = false;
            groundLockoutUntil = float.NegativeInfinity;
            diveCooldownUntil = float.NegativeInfinity;
            lastWrittenVelocity = Vector3.zero;
            jumpGate.Reset();
            jumpChain.Break();
            preDiveJumpStage = 0;
            SideFlip = false;
            Rollout = false;
            turnaroundUntil = float.NegativeInfinity;
            rolloutBufferedUntil = float.NegativeInfinity;
        }

        public PlayerSnapshot CaptureSnapshot(int tick)
        {
            return new PlayerSnapshot
            {
                Id = Id,
                Tick = tick,
                State = State,
                Position = body.position,
                Rotation = body.rotation,
                Velocity = body.velocity,
                Grounded = Grounded,
                JumpStage = jumpChain.Stage,
                SideFlip = SideFlip,
                Rollout = Rollout,
            };
        }

        void SimulateUpright(PlayerCommand command, RoundClock clock, float dt)
        {
            if (command.DivePressed && clock.Time >= diveCooldownUntil)
            {
                EnterDive(command, clock);
                return;
            }

            Vector3 wishDirection = MotorMath.WishDirection(command.Move, command.LookYaw);
            Vector3 wish = wishDirection * profile.maxGroundSpeed;
            Vector3 velocity = body.velocity;
            float preStepHorizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;

            // SPEC-014 rule 1: remember a turnaround for a short window.
            if (Grounded && MotorMath.IsTurnaround(velocity, wishDirection, profile.sideFlipMinSpeed,
                    profile.sideFlipTurnAngle))
                turnaroundUntil = clock.Time + profile.sideFlipWindow;

            if (Grounded)
            {
                Vector3 alongGround = Vector3.ProjectOnPlane(velocity, groundNormal);
                Vector3 wishOnGround = Vector3.ProjectOnPlane(wish, groundNormal).normalized * wish.magnitude;
                velocity = MotorMath.StepTowardWish(alongGround, wishOnGround,
                    profile.groundAcceleration, profile.groundDeceleration, dt);
            }
            else
            {
                Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
                if (wish.sqrMagnitude > MinWishSqr)
                {
                    float airAcceleration = profile.groundAcceleration * profile.airControlMultiplier;
                    // Air steering aims at the stick direction at the current speed when that is above a run,
                    // so momentum from a dive rollout is steered, not braked (SPEC-015 rule 8).
                    Vector3 airWish = wishDirection * Mathf.Max(profile.maxGroundSpeed, horizontal.magnitude);
                    horizontal = Vector3.MoveTowards(horizontal, airWish, airAcceleration * dt);
                    velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
                }
                else if (!Rollout && horizontal.magnitude <= profile.maxGroundSpeed)
                {
                    // Light air braking on neutral stick helps tight platform landings without killing rollouts.
                    horizontal = Vector3.MoveTowards(horizontal, Vector3.zero,
                        profile.groundDeceleration * 0.25f * dt);
                    velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
                }
            }

            if (jumpGate.Step(clock.Time, Grounded, command.JumpPressed, profile.coyoteTime, profile.jumpBufferTime))
            {
                bool sideFlip = Grounded && clock.Time <= turnaroundUntil
                    && wishDirection.magnitude >= MotorMath.TurnaroundMinStick;
                if (sideFlip)
                {
                    // SPEC-014 rules 3 and 5.
                    jumpChain.Break();
                    Vector3 flipDirection = new Vector3(wishDirection.x, 0f, wishDirection.z).normalized;
                    velocity = flipDirection * profile.sideFlipForwardSpeed;
                    velocity.y = profile.sideFlipSpeed;
                    facingYaw = Mathf.Atan2(flipDirection.x, flipDirection.z) * Mathf.Rad2Deg;
                    turnaroundUntil = float.NegativeInfinity;
                }
                else
                {
                    // Preserve high horizontal momentum (e.g. from a dive rollout) across chained jump takeoffs.
                    if (Grounded && wish.sqrMagnitude > MinWishSqr && preStepHorizontalSpeed > profile.maxGroundSpeed)
                    {
                        Vector3 horiz = new Vector3(velocity.x, 0f, velocity.z);
                        if (horiz.sqrMagnitude > MinWishSqr)
                        {
                            horiz = horiz.normalized * Mathf.Max(horiz.magnitude, preStepHorizontalSpeed);
                            velocity = new Vector3(horiz.x, velocity.y, horiz.z);
                        }
                    }

                    float takeoffSpeed = new Vector2(velocity.x, velocity.z).magnitude;
                    int stage = jumpChain.NextStage(clock.Time, takeoffSpeed, profile.jumpChainWindow,
                        profile.tripleJumpMinSpeed);
                    velocity.y = stage == 3 ? profile.tripleJumpSpeed
                        : stage == 2 ? profile.doubleJumpSpeed
                        : profile.jumpSpeed;
                }
                SideFlip = sideFlip;
                Grounded = false;
                jumpCutLatched = false;
                groundLockoutUntil = clock.Time + JumpGroundLockout;
                for (int i = 0; i < listeners.Count; i++)
                    listeners[i].Jumped(Id);
            }

            if (!Grounded)
            {
                // Once the button is released during the rise, the cut sticks for the rest of the
                // ascent so a re-press mid-air cannot restore the floaty rise.
                // The triple jump cannot be cut short (SPEC-013 rule 7).
                if (jumpGate.JumpedSinceGrounded && velocity.y > 0f && !command.JumpHeld && jumpChain.Stage != 3 && !SideFlip && !Rollout)
                    jumpCutLatched = true;
                bool jumpHeld = command.JumpHeld && !jumpCutLatched;
                float extraGravity = MotorMath.ExtraGravity(velocity.y, jumpGate.JumpedSinceGrounded, jumpHeld,
                    -Physics.gravity.y, profile.riseGravityMultiplier, profile.lowJumpGravityMultiplier,
                    profile.fallGravityMultiplier);
                velocity.y -= extraGravity * dt;
            }

            if (wish.sqrMagnitude > MinWishSqr)
            {
                float targetYaw = Mathf.Atan2(wishDirection.x, wishDirection.z) * Mathf.Rad2Deg;
                facingYaw = Mathf.LerpAngle(facingYaw, targetYaw,
                    MotorMath.ExponentialBlend(profile.turnResponsiveness, dt));
            }

            body.MoveRotation(Quaternion.Euler(0f, facingYaw, 0f));
            body.angularVelocity = Vector3.zero;
            body.velocity = velocity;
            lastWrittenVelocity = velocity;
        }

        void EnterDive(PlayerCommand command, RoundClock clock)
        {
            preDiveJumpStage = Grounded ? 0 : jumpChain.Stage;
            State = MotorState.Diving;
            // The dive needs the pitch unlocked, because the motor drives the belly-dive pose itself.
            body.constraints = LooseConstraints;

            // Dive aims along the stick if pushed, otherwise along the runner's current facing (Sunshine-style).
            Vector3 wishDirection = MotorMath.WishDirection(command.Move, command.LookYaw);
            if (wishDirection.sqrMagnitude > MinWishSqr)
                facingYaw = Mathf.Atan2(wishDirection.x, wishDirection.z) * Mathf.Rad2Deg;

            Vector3 flatForward = Quaternion.Euler(0f, facingYaw, 0f) * Vector3.forward;
            Vector3 velocity = flatForward * profile.diveSpeed;
            velocity.y = Mathf.Max(body.velocity.y, profile.diveUpImpulse);
            body.velocity = velocity;
            lastWrittenVelocity = velocity;

            diveStartTime = clock.Time;
            diveEndTime = clock.Time + profile.diveDuration;
            jumpGate.Reset();
            jumpChain.Break();
            SideFlip = false;
            Rollout = false;
            turnaroundUntil = float.NegativeInfinity;
            rolloutBufferedUntil = float.NegativeInfinity;

            for (int i = 0; i < listeners.Count; i++)
                listeners[i].Dived(Id);
        }

        // SPEC-015 rules 1-2. Returns true if the rollout fired and the state changed.
        bool TryRollout(PlayerCommand command, RoundClock clock)
        {
            if (command.JumpPressed)
                rolloutBufferedUntil = clock.Time + profile.jumpBufferTime;
            if (!Grounded || clock.Time > rolloutBufferedUntil || clock.Time - diveStartTime < profile.rolloutDelay)
                return false;
            EnterRollout(clock);
            return true;
        }

        // SPEC-015 rules 3-6.
        void EnterRollout(RoundClock clock)
        {
            State = MotorState.Upright;
            body.constraints = UprightConstraints;
            Quaternion upright = Quaternion.Euler(0f, facingYaw, 0f);
            body.rotation = upright;
            body.angularVelocity = Vector3.zero;

            Vector3 velocity = body.velocity;
            velocity.y = profile.rolloutSpeed;
            body.velocity = velocity;
            lastWrittenVelocity = velocity;

            Grounded = false;
            groundLockoutUntil = clock.Time + JumpGroundLockout;
            jumpGate.MarkJumped();
            // Rollout counts as Stage 1 (or Stage 2 if dived out of a jump), so landing chains into Double/Triple Jump.
            int rolloutChainStage = preDiveJumpStage >= 1 ? 2 : 1;
            jumpChain.MarkStage(rolloutChainStage);
            preDiveJumpStage = 0;
            jumpCutLatched = false;
            SideFlip = false;
            Rollout = true;
            rolloutBufferedUntil = float.NegativeInfinity;
            SetDiveCooldown(clock);

            for (int i = 0; i < listeners.Count; i++)
                listeners[i].Jumped(Id);
        }

        void SimulateDiving(PlayerCommand command, RoundClock clock, float dt)
        {
            if (TryRollout(command, clock))
                return;

            // Stick nudges facing only.
            Vector3 wishDirection = MotorMath.WishDirection(command.Move, command.LookYaw);
            if (wishDirection.sqrMagnitude > MinWishSqr)
            {
                float targetYaw = Mathf.Atan2(wishDirection.x, wishDirection.z) * Mathf.Rad2Deg;
                facingYaw = Mathf.LerpAngle(facingYaw, targetYaw,
                    MotorMath.ExponentialBlend(profile.turnResponsiveness * DiveSteerScale, dt));
            }

            Vector3 velocity;
            if (clock.Time < diveEndTime)
            {
                // The burst: hold the dive speed along the flat facing.
                Vector3 flat = Quaternion.Euler(0f, facingYaw, 0f) * Vector3.forward * profile.diveSpeed;
                velocity = new Vector3(flat.x, body.velocity.y, flat.z);
            }
            else if (Grounded)
            {
                // The slide: bleed the dive speed with the ground deceleration.
                Vector3 flatVel = new Vector3(body.velocity.x, 0f, body.velocity.z);
                flatVel = Vector3.MoveTowards(flatVel, Vector3.zero, profile.groundDeceleration * dt);
                velocity = new Vector3(flatVel.x, body.velocity.y, flatVel.z);

                if (flatVel.magnitude <= profile.diveRecoverSpeed)
                {
                    // Slow enough: the runner picks themselves up. No input, no delay.
                    body.velocity = velocity;
                    lastWrittenVelocity = velocity;
                    SetDiveCooldown(clock);
                    EnterGettingUp(clock);
                    return;
                }
            }
            else
            {
                // Airborne after the burst: keep the horizontal momentum and wait for the landing.
                velocity = body.velocity;
            }

            if (!Grounded)
            {
                // Match jump gravity multipliers so dives feel weighty instead of floaty.
                float mult = velocity.y > 0f ? profile.riseGravityMultiplier : profile.fallGravityMultiplier;
                float extraGravity = Mathf.Max(0f, mult - 1f) * -Physics.gravity.y;
                velocity.y -= extraGravity * dt;
            }

            body.velocity = velocity;
            lastWrittenVelocity = velocity;

            ApplyDivePose(clock);
        }

        // The belly dive is authored, not a physics flop (ADR-0008): the motor drives the pitch and
        // kills the angular velocity so the body cannot tumble under friction.
        void ApplyDivePose(RoundClock clock)
        {
            float pitch = DivePitch(clock);
            Quaternion target = Quaternion.Euler(pitch, facingYaw, 0f);
            body.MoveRotation(target);
            body.angularVelocity = Vector3.zero;
        }

        float DivePitch(RoundClock clock)
        {
            if (profile.divePitch <= 0f)
                return 0f;
            if (profile.divePitchTime <= 0f)
                return profile.divePitch;

            float t = Mathf.Clamp01((clock.Time - diveStartTime) / profile.divePitchTime);
            float eased = 1f - (1f - t) * (1f - t); // ease out: the pitch snaps in, then settles.
            return profile.divePitch * eased;
        }

        void EnterGettingUp(RoundClock clock)
        {
            State = MotorState.GettingUp;
            preDiveJumpStage = 0;
            getUpStartTime = clock.Time;
            getUpFromRotation = body.rotation;
            body.constraints = LooseConstraints;
            body.angularVelocity = Vector3.zero;
            jumpGate.Reset();
        }

        void SimulateGettingUp(PlayerCommand command, RoundClock clock, float dt)
        {
            if (TryRollout(command, clock))
                return;

            float a = profile.getUpDuration <= 0f
                ? 1f
                : Mathf.Clamp01((clock.Time - getUpStartTime) / profile.getUpDuration);

            Quaternion target = Quaternion.Euler(0f, facingYaw, 0f);
            body.MoveRotation(Quaternion.Slerp(getUpFromRotation, target, a));
            body.angularVelocity = Vector3.zero;

            Vector3 flatVel = new Vector3(body.velocity.x, 0f, body.velocity.z);
            flatVel = Vector3.MoveTowards(flatVel, Vector3.zero, profile.groundDeceleration * dt);
            Vector3 settled = new Vector3(flatVel.x, body.velocity.y, flatVel.z);
            body.velocity = settled;
            lastWrittenVelocity = settled;

            if (a < 1f)
                return;

            ExitToUpright();
            for (int i = 0; i < listeners.Count; i++)
                listeners[i].GotUp(Id);
        }

        void ExitToUpright()
        {
            State = MotorState.Upright;
            body.constraints = UprightConstraints;
            body.MoveRotation(Quaternion.Euler(0f, facingYaw, 0f));
            body.angularVelocity = Vector3.zero;
            jumpGate.Reset();
        }

        void SetDiveCooldown(RoundClock clock)
        {
            diveCooldownUntil = clock.Time + profile.diveCooldown;
        }

        // The capsule is a child of the rigidbody root, and the root swings when the body pitches.
        // Probing from the root therefore misses the floor exactly when the runner is lying down,
        // which used to leave the dive holding its speed forever. Probe the collider instead.
        bool ProbeGround(out Vector3 normal)
        {
            normal = Vector3.up;

            Bounds bounds = capsule.bounds;
            float radius = capsule.radius * GroundProbeRadiusScale;
            Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius + GroundProbeLift, bounds.center.z);
            float distance = radius + GroundProbeLift + GroundProbeReach;

            if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, distance,
                    groundMask, QueryTriggerInteraction.Ignore))
            {
                if (Vector3.Angle(hit.normal, Vector3.up) > profile.slopeLimit)
                    return false;
                normal = hit.normal;
                return true;
            }

            // A deep overlap (a hard landing) starts the cast inside the floor, and a cast that
            // begins inside a collider reports nothing. A ray dropped from above still sees it.
            Vector3 rayTop = origin + Vector3.up * GroundProbeReach;
            if (Physics.Raycast(rayTop, Vector3.down, out RaycastHit rayHit,
                    GroundProbeReach + distance, groundMask, QueryTriggerInteraction.Ignore))
            {
                if (Vector3.Angle(rayHit.normal, Vector3.up) > profile.slopeLimit)
                    return false;
                normal = rayHit.normal;
                return true;
            }

            return false;
        }
    }
}
