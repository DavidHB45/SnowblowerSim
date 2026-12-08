using System;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Settlement (densification at constant mass, Anderson 1976) and degree-day melt per cell.
    /// Burst-compatible.
    /// </summary>
    public static class SettleKernel
    {
        public static void Apply(Span<float> swe, Span<float> depth, ReadOnlySpan<byte> surface,
            int i, float airTempC, float dt)
        {
            if (depth[i] <= 0f) return;
            float snowT = M.Min(airTempC, 0f);
            float rho = SnowCell.Density(swe[i], depth[i]);
            if (rho < SnowFormulas.MaxNaturalDensity)
            {
                float rate = SnowFormulas.SettlementRate(rho, swe[i], snowT);
                float newRho = M.Min(rho + rate * dt, SnowFormulas.MaxNaturalDensity);
                depth[i] = swe[i] / newRho;
            }
            float melt = SnowFormulas.MeltRate(airTempC, SurfaceHeat(surface[i])) * dt;
            if (melt > 0f) SnowCell.Remove(ref swe[i], ref depth[i], melt);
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
