namespace SnowSim.Core.Data
{
    /// <summary>
    /// Game-clock compression. Machine physics runs in real seconds; the storm, deadlines, plow
    /// times and snowfall run on the game clock (Dave, Dec 7 2026: 6 real minutes = 1 storm hour).
    /// </summary>
    public static class TimeScale
    {
        /// <summary>Game seconds per real second at normal speed.</summary>
        public const float GameSecondsPerRealSecond = 10f;

        /// <summary>Largest real frame time the clock accepts (a hitch never becomes a time jump).</summary>
        public const float MaxRealDt = 0.1f;

        /// <summary>Debug speed ladder ([ and ] in SnowTest), game seconds per real second.</summary>
        public static readonly float[] DebugLadder = { 1f, 2f, 5f, 10f, 30f, 60f, 120f, 300f, 600f };
    }

    /// <summary>
    /// How often (game seconds) the storm's whole-grid steps run in real time. Slump runs every
    /// frame; the rest accumulate game time and run as one step when due.
    /// </summary>
    public readonly struct StormCadence
    {
        public readonly float SnowfallEveryS;
        public readonly float SettleEveryS;
        public readonly float DriftEveryS;
        /// <summary>Longest single drift sub-step (stability).</summary>
        public readonly float DriftMaxSubStepS;
        public readonly int SlumpPassesPerFrame;

        public StormCadence(float snowfallEveryS, float settleEveryS, float driftEveryS, float driftMaxSubStepS, int slumpPasses)
        {
            SnowfallEveryS = snowfallEveryS;
            SettleEveryS = settleEveryS;
            DriftEveryS = driftEveryS;
            DriftMaxSubStepS = driftMaxSubStepS;
            SlumpPassesPerFrame = slumpPasses;
        }

        /// <summary>Unity's live cadence: snowfall every 5 game-s, drift every 10, settle/melt every 60.</summary>
        public static StormCadence Realtime => new StormCadence(5f, 60f, 10f, 300f, 1);

        /// <summary>Every step runs on every Advance (StormRunner's coarse 0.25 h steps, two slump passes).</summary>
        public static StormCadence EveryStep => new StormCadence(0f, 0f, 0f, 300f, 2);
    }
}
