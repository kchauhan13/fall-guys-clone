using NUnit.Framework;
using Tumble.Simulation;
using UnityEngine;

namespace Tumble.Tests
{
    // SPEC-014 rule 1.
    public sealed class TurnaroundTests
    {
        const float MinSpeed = 3f;
        const float Angle = 120f;
        static readonly Vector3 RunForward = new Vector3(0f, 0f, 7f);

        [Test]
        public void StickPulledBackAtRun_IsTurnaround()
        {
            Assert.That(MotorMath.IsTurnaround(RunForward, Vector3.back, MinSpeed, Angle), Is.True);
        }

        [Test]
        public void StickSidewaysAtRun_IsNotTurnaround()
        {
            Assert.That(MotorMath.IsTurnaround(RunForward, Vector3.right, MinSpeed, Angle), Is.False);
        }

        [Test]
        public void StickPulledBackTooSlow_IsNotTurnaround()
        {
            Assert.That(MotorMath.IsTurnaround(new Vector3(0f, 0f, 2f), Vector3.back, MinSpeed, Angle), Is.False);
        }

        [Test]
        public void SmallStickDeflection_IsNotTurnaround()
        {
            Assert.That(MotorMath.IsTurnaround(RunForward, Vector3.back * 0.3f, MinSpeed, Angle), Is.False);
        }

        [Test]
        public void VerticalVelocityIsIgnored()
        {
            Vector3 fallingForward = new Vector3(0f, -8f, 4f);
            Assert.That(MotorMath.IsTurnaround(fallingForward, Vector3.back, MinSpeed, Angle), Is.True);
        }
    }
}
