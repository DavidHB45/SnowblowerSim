using System;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Snowfall per cell. <see cref="Prepare"/> runs once per step (uniform over the grid), then
    /// <see cref="Apply"/> runs per cell. Rain (the warm part of the precipitation) soaks into
    /// existing snow and densifies it. Burst-compatible.
    /// </summary>
    public static class SnowfallKernel
    {
        /// <summary>
        /// Per-step amounts from precipRate (kg/m²/s), air temperature and wind speed over dt seconds.
        /// Returns false when nothing falls (the whole step can be skipped).
        /// </summary>
        public static bool Prepare(float precipRate, float airTempC, float windSpeed, float dt,
            out float snow, out float rain, out float density)
        {
            snow = 0f;
            rain = 0f;
            density = 0f;
            if (precipRate <= 0f) return false;
            float snowFrac = SnowFormulas.SnowFraction(airTempC);
            density = SnowFormulas.NewSnowDensity(airTempC, windSpeed);
            snow = precipRate * dt * snowFrac;
            rain = precipRate * dt * (1f - snowFrac);
            return true;
        }

        /// <summary>Add this step's snow (kg/m²) at `density` and soak in `rain` (kg/m²) at cell i.</summary>
        public static void Apply(Span<float> swe, Span<float> depth, int i, float snow, float rain, float density)
        {
            SnowCell.Add(ref swe[i], ref depth[i], snow, density);
            if (rain > 0f && depth[i] > 0f) swe[i] = M.Min(swe[i] + rain, depth[i] * SnowFormulas.MaxNaturalDensity);
        }
    }
}
