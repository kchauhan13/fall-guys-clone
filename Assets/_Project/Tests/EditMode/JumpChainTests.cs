using NUnit.Framework;
using Tumble.Simulation;

namespace Tumble.Tests
{
    // SPEC-013 rules 1-5.
    public sealed class JumpChainTests
    {
        const float Window = 0.15f;
        const float TripleMin = 4.5f;
        const float Run = 7f;

        JumpChain chain;

        [SetUp]
        public void SetUp()
        {
            chain = new JumpChain();
        }

        [Test]
        public void FirstJump_IsStageOne()
        {
            Assert.That(chain.NextStage(0f, Run, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void JumpInsideWindowAfterLanding_IsStageTwo()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            Assert.That(chain.NextStage(0.9f, Run, Window, TripleMin), Is.EqualTo(2));
        }

        [Test]
        public void BufferedJumpOnLandingTick_ContinuesChain()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            Assert.That(chain.NextStage(0.8f, Run, Window, TripleMin), Is.EqualTo(2));
        }

        [Test]
        public void JumpAfterWindow_RestartsAtStageOne()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            Assert.That(chain.NextStage(1.0f, Run, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void ThirdJumpAtRunSpeed_IsStageThree()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            chain.NextStage(0.85f, Run, Window, TripleMin);
            chain.Landed(1.9f, true);
            Assert.That(chain.NextStage(1.95f, Run, Window, TripleMin), Is.EqualTo(3));
        }

        [Test]
        public void ThirdJumpTooSlow_IsStageOne()
        {
            chain.NextStage(0f, 0f, Window, TripleMin);
            chain.Landed(0.8f, true);
            chain.NextStage(0.85f, 0f, Window, TripleMin);
            chain.Landed(1.9f, true);
            Assert.That(chain.NextStage(1.95f, 1f, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void JumpAfterTriple_IsStageOne()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            chain.NextStage(0.85f, Run, Window, TripleMin);
            chain.Landed(1.9f, true);
            chain.NextStage(1.95f, Run, Window, TripleMin);
            chain.Landed(3.4f, true);
            Assert.That(chain.NextStage(3.45f, Run, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void LandingFromWalkOff_BreaksChain()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, false);
            Assert.That(chain.NextStage(0.85f, Run, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void Break_ResetsStage()
        {
            chain.NextStage(0f, Run, Window, TripleMin);
            chain.Landed(0.8f, true);
            chain.Break();
            Assert.That(chain.Stage, Is.EqualTo(0));
            Assert.That(chain.NextStage(0.85f, Run, Window, TripleMin), Is.EqualTo(1));
        }

        [Test]
        public void MarkStage_AfterDiveRollout_ChainsIntoDoubleAndTriple()
        {
            chain.MarkStage(1);
            chain.Landed(0.5f, true);
            Assert.That(chain.NextStage(0.6f, Run, Window, TripleMin), Is.EqualTo(2));

            chain.Landed(1.4f, true);
            Assert.That(chain.NextStage(1.5f, Run, Window, TripleMin), Is.EqualTo(3));
        }
    }
}
