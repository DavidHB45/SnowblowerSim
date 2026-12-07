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
            if (precipRate <= 0f) return;
            float snowFrac = SnowFormulas.SnowFraction(airTempC);
            float rho = SnowFormulas.NewSnowDensity(airTempC, windSpeed);
            float snow = precipRate * dt * snowFrac;
            float rain = precipRate * dt * (1f - snowFrac);
            for (int i = 0; i < Count; i++)
            {
                AddSnow(i, snow, rho);
                if (rain > 0f && Depth[i] > 0f) Swe[i] = M.Min(Swe[i] + rain, Depth[i] * SnowFormulas.MaxNaturalDensity);
            }
        }

        /// <summary>Settlement (densification at constant mass) and melt.</summary>
        public void StepSettleAndMelt(float airTempC, float dt)
        {
            float snowT = M.Min(airTempC, 0f);
            for (int i = 0; i < Count; i++)
            {
                if (Depth[i] <= 0f) continue;
                float rho = Density(i);
                if (rho < SnowFormulas.MaxNaturalDensity)
                {
                    float rate = SnowFormulas.SettlementRate(rho, Swe[i], snowT);
                    float newRho = M.Min(rho + rate * dt, SnowFormulas.MaxNaturalDensity);
                    Depth[i] = Swe[i] / newRho;
                }
                float melt = SnowFormulas.MeltRate(airTempC, SurfaceHeat(Surface[i])) * dt;
                if (melt > 0f) RemoveSnow(i, melt);
            }
        }

        /// <summary>Press snow under a contact patch (tire, boot, track) to its compacted density.</summary>
        public void Compact(int i, float contactPressure)
        {
            if (Depth[i] <= 0f) return;
            float rho = SnowFormulas.CompactedDensity(Density(i), contactPressure);
            Depth[i] = Swe[i] / rho;
        }

        /// <summary>Angle-of-repose relaxation, `passes` times.</summary>
        public void StepSlump(float snowTempC, int passes = 1)
        {
            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    ScratchA[y * Width + x] = SlumpKernel.OutflowScale(Swe, Depth, Ground, Solid, Width, Height, x, y, CellSize, snowTempC);
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    SlumpKernel.Apply(Swe, Depth, Ground, Solid, ScratchA, Width, Height, x, y, CellSize, snowTempC, out float ds, out float dd);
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
            for (int i = 0; i < Count; i++)
            {
                Swe[i] = M.Max(0f, Swe[i] + dSwe[i]);
                Depth[i] = M.Max(0f, Depth[i] + dDepth[i]);
                if (Swe[i] <= 1e-6f || Depth[i] <= 1e-7f) { Swe[i] = 0f; Depth[i] = 0f; }
                else if (Swe[i] > Depth[i] * SnowFormulas.IceDensity) Depth[i] = Swe[i] / SnowFormulas.IceDensity;
            }
        }

        /// <summary>Melt multiplier by World.SurfaceType (dark pavement absorbs more heat).</summary>
        public static float SurfaceHeat(byte surface)
        {
            switch (surface)
            {
                case 1: return 1.5f;  // Asphalt
                case 2: return 1.2f;  // Concrete
                case 3: return 1.1f;  // Pavers
                case 4: return 1.0f;  // Gravel
                default: return 0.8f; // Lawn, soil, beds
            }
        }
    }
}
