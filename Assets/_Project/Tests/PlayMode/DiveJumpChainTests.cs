using System.Collections;
using NUnit.Framework;
using Tumble.Simulation;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tumble.Tests
{
    public sealed class DiveJumpChainTests
    {
        GameObject floor;
        GameObject runnerObject;
        MotorRig rig;
        MovementProfile profile;

        [SetUp]
        public void SetUp()
        {
            profile = ScriptableObject.CreateInstance<MovementProfile>();
            profile.maxGroundSpeed = 8.5f;
            profile.groundAcceleration = 30f;
            profile.groundDeceleration = 34f;
            profile.turnResponsiveness = 14f;
            profile.airControlMultiplier = 0.75f;
            profile.slopeLimit = 50f;
            profile.jumpSpeed = 12.6f;
            profile.riseGravityMultiplier = 2.3f;
            profile.lowJumpGravityMultiplier = 5f;
            profile.fallGravityMultiplier = 2.8f;
            profile.coyoteTime = 0.10f;
            profile.jumpBufferTime = 0.12f;
            profile.doubleJumpSpeed = 15.6f;
            profile.tripleJumpSpeed = 20.6f;
            profile.jumpChainWindow = 0.22f;
            profile.tripleJumpMinSpeed = 5f;
            profile.sideFlipSpeed = 18.6f;
            profile.sideFlipForwardSpeed = 2.4f;
            profile.sideFlipMinSpeed = 3f;
            profile.sideFlipTurnAngle = 120f;
            profile.sideFlipWindow = 0.10f;
            profile.diveSpeed = 11.8f;
            profile.diveUpImpulse = 3.2f;
            profile.diveDuration = 0.28f;
            profile.diveCooldown = 0.18f;
            profile.diveRecoverSpeed = 2f;
            profile.divePitch = 75f;
            profile.divePitchTime = 0.12f;
            profile.rolloutSpeed = 10.2f;
            profile.rolloutDelay = 0.08f;
            profile.getUpDuration = 0.24f;

            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.layer = LayerMask.NameToLayer("Ground");
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(120f, 1f, 120f);

            runnerObject = new GameObject("Runner");
            runnerObject.layer = LayerMask.NameToLayer("Runner");
            runnerObject.transform.position = new Vector3(0f, 0.05f, 0f);

            var capsule = runnerObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.45f;
            capsule.height = 1.8f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            var body = runnerObject.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            var motor = runnerObject.AddComponent<PlayerMotor>();
            motor.Initialize(new PlayerId(0), profile);

            rig = runnerObject.AddComponent<MotorRig>();
            rig.motor = motor;
            rig.clock = new RoundClock(Time.fixedDeltaTime);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(runnerObject);
            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(profile);
        }

        [UnityTest]
        public IEnumerator Dive_AimsAlongStickDirection_NotCameraLookYaw()
        {
            yield return new WaitForSeconds(0.25f);

            rig.LookYaw = 0f;
            rig.Move = Vector2.right;
            rig.DivePressed = true;

            yield return WaitForFixedTicks(5);

            Vector3 velocity = runnerObject.GetComponent<Rigidbody>().velocity;
            Assert.That(velocity.x, Is.GreaterThan(10f), "Dive should launch along stick direction (+X).");
            Assert.That(Mathf.Abs(velocity.z), Is.LessThan(1f), "Dive should not snap to LookYaw (+Z).");
        }

        [UnityTest]
        public IEnumerator DiveRollout_ChainsIntoDoubleAndTripleJump()
        {
            yield return new WaitForSeconds(0.25f);

            rig.Move = Vector2.up;
            rig.DivePressed = true;
            yield return new WaitForSeconds(0.12f);

            // Rollout out of the dive.
            rig.JumpPressed = true;
            rig.JumpHeld = true;
            yield return WaitForFixedTicks(2);

            Assert.That(rig.motor.Rollout, Is.True, "Jump after rolloutDelay should trigger a rollout.");
            Assert.That(rig.motor.JumpStage, Is.EqualTo(1), "Rollout should start the jump chain at stage 1.");

            // Wait until airborne rollout lands, then chain Double Jump on landing.
            yield return WaitUntilAirborne(0.5f);
            yield return WaitUntilGrounded(2f);
            rig.JumpPressed = true;
            yield return WaitForFixedTicks(2);

            Assert.That(rig.motor.JumpStage, Is.EqualTo(2),
                "Jumping on landing after a dive rollout should chain into a double jump.");

            float doubleJumpHoriz = new Vector2(
                runnerObject.GetComponent<Rigidbody>().velocity.x,
                runnerObject.GetComponent<Rigidbody>().velocity.z).magnitude;
            Assert.That(doubleJumpHoriz, Is.GreaterThan(profile.maxGroundSpeed + 1f),
                "Chained double jump off a rollout should preserve forward dive speed.");

            // Wait until double jump lands, then chain Triple Jump.
            yield return WaitUntilAirborne(0.5f);
            yield return WaitUntilGrounded(2.5f);
            rig.JumpPressed = true;
            yield return WaitForFixedTicks(2);

            Assert.That(rig.motor.JumpStage, Is.EqualTo(3),
                "Jumping on landing after the chained double jump should reach triple jump.");
        }

        [UnityTest]
        public IEnumerator SingleJump_FullHold_ReachesHighSunshineApex()
        {
            yield return new WaitForSeconds(0.25f);

            float maxY = 0f;
            rig.JumpPressed = true;
            rig.JumpHeld = true;

            float deadline = Time.time + 1.5f;
            while (Time.time < deadline)
            {
                maxY = Mathf.Max(maxY, runnerObject.transform.position.y);
                yield return new WaitForFixedUpdate();
                if (rig.motor.Grounded && maxY > 0.5f)
                    break;
            }

            Assert.That(maxY, Is.GreaterThan(3.0f),
                "Full-hold single jump should feel high and bouncy (> 3.0 m on a 1.8 m runner).");
        }

        IEnumerator WaitForFixedTicks(int ticks)
        {
            for (int i = 0; i < ticks; i++)
                yield return new WaitForFixedUpdate();
        }

        IEnumerator WaitUntilAirborne(float timeout)
        {
            float deadline = Time.time + timeout;
            while (Time.time < deadline && rig.motor.Grounded)
                yield return new WaitForFixedUpdate();
        }

        IEnumerator WaitUntilGrounded(float timeout)
        {
            float deadline = Time.time + timeout;
            while (Time.time < deadline && !rig.motor.Grounded)
                yield return new WaitForFixedUpdate();
        }

        sealed class MotorRig : MonoBehaviour
        {
            public PlayerMotor motor;
            public RoundClock clock;
            public Vector2 Move;
            public float LookYaw;
            public bool JumpPressed;
            public bool JumpHeld;
            public bool DivePressed;

            void FixedUpdate()
            {
                clock.Advance();
                var command = new PlayerCommand
                {
                    Tick = clock.Tick,
                    Move = Move,
                    LookYaw = LookYaw,
                    JumpPressed = JumpPressed,
                    JumpHeld = JumpHeld,
                    DivePressed = DivePressed,
                };
                JumpPressed = false;
                DivePressed = false;
                motor.Simulate(command, clock, Time.fixedDeltaTime);
            }
        }
    }
}
