using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using Unity.Jobs;

namespace SnowSim.Snow
{
    /// <summary>
    /// Schedules the snow jobs on a <see cref="PinnedGrid"/>, chained in StormRunner's order:
    /// snowfall → settle/melt → drift sub-steps → slump. Plow passes are main-thread Core
    /// (PlowPass.Apply) and are not scheduled here. Each Schedule* returns the chain's last handle.
    /// </summary>
    public static class SnowSteps
    {
        public const int Batch = 256;

        public static JobHandle ScheduleSnowfall(PinnedGrid p, float precipRate, float airTempC, float windSpeed, float dt, JobHandle dep)
        {
            if (!SnowfallKernel.Prepare(precipRate, airTempC, windSpeed, dt, out float snow, out float rain, out float rho)) return dep;
            return new SnowfallJob { Swe = p.Swe, Depth = p.Depth, Snow = snow, Rain = rain, Density = rho }
                .Schedule(p.Count, Batch, dep);
        }

        public static JobHandle ScheduleSettleMelt(PinnedGrid p, float airTempC, float dt, JobHandle dep) =>
            new SettleMeltJob { Swe = p.Swe, Depth = p.Depth, Surface = p.Surface, AirTempC = airTempC, Dt = dt }
                .Schedule(p.Count, Batch, dep);

        public static JobHandle ScheduleSlump(PinnedGrid p, float snowTempC, int passes, JobHandle dep)
        {
            for (int k = 0; k < passes; k++)
            {
                dep = new SlumpTanJob { Swe = p.Swe, Depth = p.Depth, Tan = p.Tan, SnowTempC = snowTempC }
                    .Schedule(p.Count, Batch, dep);
                dep = new SlumpOutflowJob
                {
                    Depth = p.Depth, Ground = p.Ground, Tan = p.Tan, Solid = p.Solid, Scale = p.Scale,
                    Width = p.Width, Height = p.Height, CellSize = p.CellSize,
                }.Schedule(p.Count, Batch, dep);
                dep = new SlumpApplyJob
                {
                    Swe = p.Swe, Depth = p.Depth, Ground = p.Ground, Tan = p.Tan, Scale = p.Scale, Solid = p.Solid,
                    DSwe = p.DSwe, DDepth = p.DDepth, Width = p.Width, Height = p.Height, CellSize = p.CellSize,
                }.Schedule(p.Count, Batch, dep);
                dep = ScheduleCommit(p, dep);
            }
            return dep;
        }

        public static JobHandle ScheduleDrift(PinnedGrid p, Float2 wind, float snowTempC, float dt, JobHandle dep)
        {
            dep = new DriftOutflowJob
            {
                Swe = p.Swe, Depth = p.Depth, Ground = p.Ground, Solid = p.Solid, Qx = p.Qx, Qy = p.Qy,
                Width = p.Width, Height = p.Height, CellSize = p.CellSize, SnowTempC = snowTempC, Dt = dt, Wind = wind,
            }.Schedule(p.Count, Batch, dep);
            dep = new DriftApplyJob
            {
                Swe = p.Swe, Depth = p.Depth, Qx = p.Qx, Qy = p.Qy, Solid = p.Solid, DSwe = p.DSwe, DDepth = p.DDepth,
                Width = p.Width, Height = p.Height, CellSize = p.CellSize, Dt = dt, Wind = wind,
            }.Schedule(p.Count, Batch, dep);
            return ScheduleCommit(p, dep);
        }

        private static JobHandle ScheduleCommit(PinnedGrid p, JobHandle dep) =>
            new CommitJob { Swe = p.Swe, Depth = p.Depth, DSwe = p.DSwe, DDepth = p.DDepth }
                .Schedule(p.Count, Batch, dep);

        /// <summary>One storm frame's grid work, in StormRunner.Run's order (plows excluded).</summary>
        public static JobHandle ScheduleFrame(PinnedGrid p, in StormFrame f, JobHandle dep)
        {
            if (f.SnowfallDue) dep = ScheduleSnowfall(p, f.PrecipRate, f.SnowfallTempC, f.SnowfallWindSpeed, f.SnowfallDt, dep);
            if (f.SettleDue) dep = ScheduleSettleMelt(p, f.SettleTempC, f.SettleDt, dep);
            for (int k = 0; k < f.DriftSubSteps; k++) dep = ScheduleDrift(p, f.DriftWind, f.DriftSnowTempC, f.DriftDt, dep);
            if (f.SlumpPasses > 0) dep = ScheduleSlump(p, f.SnowTempC, f.SlumpPasses, dep);
            return dep;
        }
    }
}
