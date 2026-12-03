using Tumble.Simulation;
using UnityEngine;

namespace Tumble.Presentation
{
    // SPEC-006 Mario/Sunshine-style platformer orbit camera:
    // - Crisp horizontal follow so fast dives/rollouts stay centered
    // - Bounded vertical deadzone so small hops are calm while high jumps never leave the frame
    // - Height-aware air zoom-out & downward pitch bias so landing spots stay visible
    // - Gentle lateral auto-chase when strafing without camera input
    // - Snap-behind recenter (Right Click / R / Left Shoulder)
    // - Un-lagged wall collision pull-in and dive FOV kick
    // Strictly read-only toward simulation (ADR-0001).
    [RequireComponent(typeof(Camera))]
    public sealed class OrbitCamera : MonoBehaviour, IMotorEvents
    {
        const float CollisionProbeRadius = 0.25f;
        const float MinWallDistance = 0.8f;
        const float LookAheadScale = 0.05f;
        const float MaxLookAhead = 0.45f;
        const float GroundProbeDistance = 12f;
        const float AirBiasStartHeight = 1.4f;
        const float AirBiasFullHeight = 6.5f;
        const float AutoFollowMinSpeed = 2.0f;

        [SerializeField] CameraProfile profile;
        [SerializeField] LocalCommandSource look;

        Camera view;
        Transform target;
        PlayerMotor motor;
        Rigidbody targetBody;
        LayerMask collisionMask;

        Vector3 smoothedPivot;
        Vector3 horizontalVel;
        float verticalVel;
        bool hasPivot;

        float currentDistance;
        float distanceVel;
        float airHeightRatio;
        float airHeightVel;
        float fovBoost;
        float diveFovTimer = float.PositiveInfinity;

        bool recentering;
        float recenterElapsed;
        float recenterStartYaw;
        float recenterStartPitch;
        float recenterTargetYaw;

        void Awake()
        {
            view = GetComponent<Camera>();
            collisionMask = BuildCollisionMask();
            if (profile != null)
            {
                currentDistance = profile.cameraDistance;
                view.fieldOfView = profile.cameraFov;
            }
        }

        void OnDestroy()
        {
            if (motor != null)
                motor.RemoveListener(this);
        }

        public void Follow(Transform followTarget)
        {
            if (motor != null)
                motor.RemoveListener(this);

            target = followTarget;
            motor = target != null ? target.GetComponent<PlayerMotor>() : null;
            targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
            if (motor != null)
                motor.AddListener(this);

            hasPivot = false;
            horizontalVel = Vector3.zero;
            verticalVel = 0f;
            airHeightRatio = 0f;
            airHeightVel = 0f;
            recentering = false;
            if (profile != null)
                currentDistance = profile.cameraDistance;
        }

        void LateUpdate()
        {
            if (target == null || profile == null || look == null)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            UpdateYawAndPitch(dt);
            UpdatePivot(dt);

            float targetAirRatio = MeasureAirHeightRatio();
            airHeightRatio = Mathf.SmoothDamp(airHeightRatio, targetAirRatio, ref airHeightVel, 0.14f, Mathf.Infinity, dt);

            float visualPitch = Mathf.Clamp(
                look.LookPitch + profile.airPitchBias * airHeightRatio,
                -20f,
                look.MaxPitch);
            Quaternion orbit = Quaternion.Euler(visualPitch, look.LookYaw, 0f);
            Vector3 backDir = -(orbit * Vector3.forward);

            // Probe from the runner's actual chest so a wall between runner and camera is never missed.
            Vector3 actualChest = target.position + Vector3.up * profile.cameraHeight;
            float desiredDistance = profile.cameraDistance + profile.airZoomOut * airHeightRatio;
            float unobstructedDistance = desiredDistance;
            if (Physics.SphereCast(actualChest, CollisionProbeRadius, backDir, out RaycastHit hit,
                    desiredDistance, collisionMask, QueryTriggerInteraction.Ignore))
            {
                unobstructedDistance = Mathf.Max(MinWallDistance, hit.distance);
            }

            if (unobstructedDistance < currentDistance)
                currentDistance = unobstructedDistance;
            else
                currentDistance = Mathf.SmoothDamp(currentDistance, unobstructedDistance, ref distanceVel,
                    Mathf.Max(0.03f, profile.cameraPositionDamp), Mathf.Infinity, dt);

            transform.SetPositionAndRotation(smoothedPivot + backDir * currentDistance, orbit);

            if (diveFovTimer < profile.diveFovDuration && profile.diveFovDuration > 0f)
            {
                diveFovTimer += dt;
                float t = Mathf.Clamp01(diveFovTimer / profile.diveFovDuration);
                fovBoost = profile.diveFovKick * (1f - t) * (1f - t);
            }
            else
            {
                fovBoost = 0f;
            }
            view.fieldOfView = profile.cameraFov + fovBoost;
        }

        void UpdateYawAndPitch(float dt)
        {
            if (look.TimeSinceLookInput <= 0.02f)
                recentering = false;

            if (look.ConsumeRecenterPressed())
            {
                recentering = true;
                recenterElapsed = 0f;
                recenterStartYaw = look.LookYaw;
                recenterStartPitch = look.LookPitch;
                recenterTargetYaw = target.eulerAngles.y;
            }

            if (recentering)
            {
                float duration = Mathf.Max(0.01f, profile.recenterDuration);
                recenterElapsed += dt;
                float t = Mathf.Clamp01(recenterElapsed / duration);
                float eased = 1f - (1f - t) * (1f - t);
                float yaw = Mathf.LerpAngle(recenterStartYaw, recenterTargetYaw, eased);
                float pitch = Mathf.Lerp(recenterStartPitch, profile.defaultPitch, eased);
                look.SetLook(yaw, pitch);
                if (t >= 1f)
                    recentering = false;
                return;
            }

            if (targetBody == null || profile.autoFollowSpeed <= 0f || look.TimeSinceLookInput < profile.autoFollowDelay)
                return;

            Vector3 flatVel = new Vector3(targetBody.velocity.x, 0f, targetBody.velocity.z);
            if (flatVel.magnitude < AutoFollowMinSpeed)
                return;

            Vector3 velDir = flatVel.normalized;
            Vector3 camForward = Quaternion.Euler(0f, look.LookYaw, 0f) * Vector3.forward;
            Vector3 camRight = Quaternion.Euler(0f, look.LookYaw, 0f) * Vector3.right;

            // Don't spin the camera around when running straight back toward the viewer (e.g. side-flip setup).
            if (Vector3.Dot(velDir, camForward) < -0.65f)
                return;

            float lateral = Vector3.Dot(velDir, camRight);
            float deltaYaw = Mathf.DeltaAngle(look.LookYaw, Mathf.Atan2(velDir.x, velDir.z) * Mathf.Rad2Deg);
            float maxStep = profile.autoFollowSpeed * Mathf.Abs(lateral) * dt;
            float nextYaw = look.LookYaw + Mathf.Clamp(deltaYaw, -maxStep, maxStep);
            look.SetLookYaw(nextYaw);
        }

        void UpdatePivot(float dt)
        {
            Vector3 lookAhead = Vector3.zero;
            if (targetBody != null)
            {
                Vector3 flatVel = new Vector3(targetBody.velocity.x, 0f, targetBody.velocity.z);
                lookAhead = Vector3.ClampMagnitude(flatVel * LookAheadScale, MaxLookAhead);
            }

            Vector3 desiredPivot = target.position + Vector3.up * profile.cameraHeight + lookAhead;
            if (!hasPivot)
            {
                smoothedPivot = desiredPivot;
                hasPivot = true;
                return;
            }

            float xzDamp = Mathf.Max(0.01f, profile.cameraPositionDamp);
            Vector3 horizCurrent = new Vector3(smoothedPivot.x, 0f, smoothedPivot.z);
            Vector3 horizDesired = new Vector3(desiredPivot.x, 0f, desiredPivot.z);
            Vector3 horizNext = Vector3.SmoothDamp(horizCurrent, horizDesired, ref horizontalVel, xzDamp, Mathf.Infinity, dt);

            // Bounded vertical deadzone: small hops stay calm, but high jumps pull the camera smoothly
            // so the runner never exits the top of the frame.
            float targetY = desiredPivot.y;
            bool airborne = motor != null && !motor.Grounded;
            if (airborne && profile.verticalDeadzone > 0f)
            {
                float diff = desiredPivot.y - smoothedPivot.y;
                if (Mathf.Abs(diff) <= profile.verticalDeadzone)
                    targetY = smoothedPivot.y;
                else
                    targetY = desiredPivot.y - Mathf.Sign(diff) * profile.verticalDeadzone;
            }

            float yDamp = Mathf.Max(0.01f, profile.verticalFollowDamp);
            float yNext = Mathf.SmoothDamp(smoothedPivot.y, targetY, ref verticalVel, yDamp, Mathf.Infinity, dt);
            smoothedPivot = new Vector3(horizNext.x, yNext, horizNext.z);
        }

        float MeasureAirHeightRatio()
        {
            if (motor == null || motor.Grounded)
                return 0f;

            Vector3 origin = target.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, GroundProbeDistance,
                    collisionMask, QueryTriggerInteraction.Ignore))
                return 1f;

            float height = Mathf.Max(0f, target.position.y - hit.point.y);
            return Mathf.InverseLerp(AirBiasStartHeight, AirBiasFullHeight, height);
        }

        public void Dived(PlayerId id)
        {
            diveFovTimer = 0f;
            if (profile != null)
                fovBoost = profile.diveFovKick;
        }

        public void Jumped(PlayerId id) { }
        public void Landed(PlayerId id, float impactSpeed) { }
        public void GotUp(PlayerId id) { }
        public void Grabbed(PlayerId id) { }
        public void GrabBroke(PlayerId id) { }

        static LayerMask BuildCollisionMask()
        {
            int mask = 0;
            int ground = LayerMask.NameToLayer("Ground");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            if (ground >= 0) mask |= 1 << ground;
            if (obstacle >= 0) mask |= 1 << obstacle;
            return mask != 0 ? mask : ~0;
        }
    }
}
