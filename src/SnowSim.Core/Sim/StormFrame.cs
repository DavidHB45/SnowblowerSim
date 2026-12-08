using SnowSim.Core.Maths;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// What the storm runs this frame, from <see cref="StormSchedule.Advance"/>. Blittable, so a
    /// Unity job scheduler can read it directly. Every "Due" step carries its own accumulated dt
    /// and the weather at the start of its interval.
    /// </summary>
    public struct StormFrame
    {
        /// <summary>Storm hours at the start and end of this frame.</summary>
        public float StartHours, EndHours;
        /// <summary>Weather at the frame start (slump, machine Conditions).</summary>
        public float AirTempC;
        public Float2 Wind;
        public float SnowTempC => AirTempC < 0f ? AirTempC : 0f;

        /// <summary>Slump passes this frame (every frame).</summary>
        public int SlumpPasses;

        public bool SnowfallDue;
        /// <summary>kg/m²/s at the middle of the snowfall interval.</summary>
        public float PrecipRate;
        public float SnowfallDt, SnowfallTempC, SnowfallWindSpeed;

        public bool SettleDue;
        public float SettleDt, SettleTempC;

        /// <summary>Drift sub-steps due this frame (0 = none), each DriftDt seconds long.</summary>
        public int DriftSubSteps;
        public float DriftDt, DriftSnowTempC;
        public Float2 DriftWind;

        /// <summary>City plow passes that came due during this frame.</summary>
        public int PlowPasses;

        public Conditions Conditions => new Conditions { AirTempC = AirTempC, Wind = Wind };
    }
}
