namespace Tumble.Simulation
{
    // Double and triple jump stages (SPEC-013). Plain C# so the rules are testable without physics.
    public sealed class JumpChain
    {
        int lastStage;
        float landedTime = float.NegativeInfinity;

        // Stage of the most recent jump: 1, 2 or 3. 0 before the first jump or after a break.
        public int Stage => lastStage;

        // Call on the tick the runner lands. fromJump is false for a walk-off or any other fall.
        public void Landed(float time, bool fromJump)
        {
            if (fromJump && lastStage > 0)
                landedTime = time;
            else
                Break();
        }

        // Call when the runner leaves the ground without jumping, dives without rolling out, or is teleported.
        public void Break()
        {
            lastStage = 0;
            landedTime = float.NegativeInfinity;
        }

        // Starts or advances a chain from a dive rollout (SPEC-015), so landing from a rollout
        // chains into a double or triple jump within the window.
        public void MarkStage(int stage)
        {
            lastStage = stage;
            landedTime = float.NegativeInfinity;
        }

        // Decides the stage for a jump that fires now, and records it.
        public int NextStage(float time, float horizontalSpeed, float window, float tripleMinSpeed)
        {
            int stage = 1;
            if (time - landedTime <= window)
            {
                if (lastStage == 1)
                    stage = 2;
                else if (lastStage == 2 && horizontalSpeed >= tripleMinSpeed)
                    stage = 3;
            }

            lastStage = stage;
            landedTime = float.NegativeInfinity;
            return stage;
        }
    }
}
