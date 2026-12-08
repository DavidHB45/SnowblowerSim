using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// Plays a storm onto a grid: snowfall, settling, melt, drifting, slumping, and the city
    /// plow at its scheduled times. Unity runs the same steps as jobs while the player works.
    /// </summary>
    public sealed class StormRunner
    {
        public readonly Storm Storm;
        public readonly StormSchedule Schedule;
        private readonly SnowGrid _g;
        public float Hours => Schedule.Hours;
        public int PlowPasses { get; private set; }

        public StormRunner(SnowGrid g, Storm storm)
        {
            _g = g;
            Storm = storm;
            Schedule = new StormSchedule(storm, StormCadence.EveryStep);
        }

        public Conditions ConditionsNow => Schedule.ConditionsNow;

        /// <summary>Advance by dtHours (use ≤ 0.25 h steps for stable drifting).</summary>
        public void Advance(float dtHours) => PlowPasses += Run(_g, Schedule.AdvanceHours(dtHours));

        /// <summary>
        /// Apply one scheduled frame to a grid in the reference order: snowfall → settle/melt →
        /// drift sub-steps → slump → plow passes. Unity's SnowWorld runs the same steps as jobs.
        /// </summary>
        public static int Run(SnowGrid g, in StormFrame f)
        {
            if (f.SnowfallDue) g.StepSnowfall(f.PrecipRate, f.SnowfallTempC, f.SnowfallWindSpeed, f.SnowfallDt);
            if (f.SettleDue) g.StepSettleAndMelt(f.SettleTempC, f.SettleDt);
            for (int k = 0; k < f.DriftSubSteps; k++) g.StepDrift(f.DriftWind, f.DriftSnowTempC, f.DriftDt);
            if (f.SlumpPasses > 0) g.StepSlump(f.SnowTempC, f.SlumpPasses);
            for (int k = 0; k < f.PlowPasses; k++) PlowPass.Apply(g);
            return f.PlowPasses;
        }

        /// <summary>Run until `hours` from storm start.</summary>
        public void RunTo(float hours, float stepHours = 0.25f)
        {
            while (Hours < hours - 1e-4f) Advance(M.Min(stepHours, hours - Hours));
        }
    }
}
