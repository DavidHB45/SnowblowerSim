using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Reference whole-grid steps. Unity runs the same per-cell kernels as Burst jobs; these
    /// loops are the ground truth that T1 tests check.
    /// </summary>
    public sealed partial class SnowGrid
    {
        /// <summary>Snowfall: precipRate in kg/m²/s (= mm/s water). Rain part densifies existing snow.</summary>
        public void StepSnowfall(float precipRate, float airTempC, float windSpeed, float dt)
        {
            if (!SnowfallKernel.Prepare(precipRate, airTempC, windSpeed, dt, out float snow, out float rain, out float rho)) return;
            for (int i = 0; i < Count; i++) SnowfallKernel.Apply(Swe, Depth, i, snow, rain, rho);
        }

        /// <summary>Settlement (densification at constant mass) and melt.</summary>
        public void StepSettleAndMelt(float airTempC, float dt)
        {
            for (int i = 0; i < Count; i++) SettleKernel.Apply(Swe, Depth, Surface, i, airTempC, dt);
        }

        /// <summary>Press snow under a contact patch (tire, boot, track) to its compacted density.</summary>
        public void Compact(int i, float contactPressure)
        {
            if (Depth[i] <= 0f) return;
            float rho = SnowFormulas.CompactedDensity(Density(i), contactPressure);
            Depth[i] = Swe[i] / rho;
        }

        /// <summary>Angle-of-repose relaxation, `passes` times. Each pass: tan, outflow scale, apply, commit.</summary>
        public void StepSlump(float snowTempC, int passes = 1)
        {
            for (int p = 0; p < passes; p++)
            {
                for (int i = 0; i < Count; i++) ScratchD[i] = SlumpKernel.TanRepose(Swe, Depth, i, snowTempC);
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    ScratchA[y * Width + x] = SlumpKernel.OutflowScale(Depth, Ground, Solid, ScratchD, Width, Height, x, y, CellSize);
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    SlumpKernel.Apply(Swe, Depth, Ground, Solid, ScratchD, ScratchA, Width, Height, x, y, CellSize, out float ds, out float dd);
                    int i = y * Width + x;
                    ScratchB[i] = ds;
                    ScratchC[i] = dd;
                }
                Commit(ScratchB, ScratchC);
            }
        }

        /// <summary>Wind drifting. wind is the 10 m wind vector in grid axes (m/s).</summary>
        public void StepDrift(Float2 wind, float snowTempC, float dt)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                DriftKernel.Outflow(Swe, Depth, Ground, Solid, Width, Height, x, y, CellSize, wind, snowTempC, dt, out float qx, out float qy);
                int i = y * Width + x;
                ScratchA[i] = qx;
                ScratchB[i] = qy;
            }
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                DriftKernel.Apply(Swe, Depth, Solid, ScratchA, ScratchB, Width, Height, x, y, CellSize, wind, dt, out float ds, out float dd);
                int i = y * Width + x;
                ScratchC[i] = dd;
                ScratchD[i] = ds;
            }
            Commit(ScratchD, ScratchC);
        }

        private void Commit(float[] dSwe, float[] dDepth)
        {
            for (int i = 0; i < Count; i++) CommitKernel.Apply(Swe, Depth, dSwe, dDepth, i);
        }

        /// <summary>Melt multiplier by World.SurfaceType. See <see cref="SettleKernel.SurfaceHeat"/>.</summary>
        public static float SurfaceHeat(byte surface) => SettleKernel.SurfaceHeat(surface);
    }
}
