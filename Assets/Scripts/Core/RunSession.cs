namespace SurfTour.Core
{
    /// <summary>Per-run data (design 2, 3.4, 7).</summary>
    public sealed class RunSession
    {
        public const float RunStartS = 6f;

        public readonly string worldId;
        public readonly int seed;
        public readonly float runStartS = RunStartS;
        public float maxS = RunStartS;
        public int coinsThisRun;
        public int flipsThisRun;
        public bool adReviveUsed;
        public int coinRevivesUsed;
        public bool rewardedWatchedThisRun;
        public bool doubleCoinsUsed;
        public int previousBest;
        public bool isNewBest;
        public int finalScore;
        public bool Ended;

        // crash snapshot
        public float crashS;
        public float crashTheta;
        public float lastGroundedTheta;
        public float crashTime;

        public RunSession(string worldId, int seed) { this.worldId = worldId; this.seed = seed; }

        public float MaxDistance => maxS - runStartS;

        public void CaptureCrash(float s, float theta, float time)
        {
            crashS = s; crashTheta = theta; crashTime = time;
        }
    }
}
