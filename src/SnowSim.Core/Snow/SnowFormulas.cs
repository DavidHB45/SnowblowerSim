using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Per-cell snow physics. All inputs SI (kg/m², m, kg/m³, °C, m/s, Pa, s).
    /// Burst-safe: static, pure, blittable args, no allocations or exceptions.
    /// </summary>
    public static class SnowFormulas
    {
        public const float WaterDensity = 1000f;
        public const float MinDensity = 30f;
        public const float MaxNaturalDensity = 550f;
        public const float IceDensity = 917f;
        /// <summary>Snow at or above this density counts as packed (hard, slick).</summary>
        public const float PackedDensity = 400f;

        /// <summary>
        /// Density of freshly fallen snow (kg/m³). Hedstrom &amp; Pomeroy (1998) for temperature,
        /// plus a CROCUS-style wind term (Vionnet et al. 2012) for wind-packed snowfall.
        /// </summary>
        public static float NewSnowDensity(float airTempC, float windSpeed)
        {
            float rho = airTempC <= 0f
                ? 67.92f + 51.25f * M.Exp(airTempC / 2.59f)
                : M.Min(200f, 119.17f + 20f * M.Sqrt(airTempC));
            if (windSpeed > 1f) rho += 26f * (M.Sqrt(windSpeed) - 1f);
            return M.Clamp(rho, 50f, 250f);
        }

        /// <summary>
        /// Fraction of precipitation falling as snow. Linear rain/snow transition from +0.5 to +2.5 °C.
        /// </summary>
        public static float SnowFraction(float airTempC) => 1f - M.InvLerp(0.5f, 2.5f, airTempC);

        /// <summary>
        /// Densification rate dρ/dt (kg/m³/s) from overburden plus destructive metamorphism
        /// (Anderson 1976, as used in SNTHERM/iSnobal). swe is the cell's water equivalent (kg/m²).
        /// </summary>
        public static float SettlementRate(float density, float swe, float snowTempC)
        {
            if (density <= 0f || swe <= 0f) return 0f;
            float t = M.Min(snowTempC, 0f);
            // Overburden: half the column weight on the average layer.
            float stress = 0.5f * swe * M.G;
            float viscosity = 3.6e6f * M.Exp(-0.08f * t + 0.021f * density);
            float overburden = density * stress / viscosity;
            // Destructive metamorphism of fresh snow: fast below 150 kg/m³, fades above.
            float meta = 2.778e-6f * 2.0f * M.Exp(0.04f * t);
            if (density > 150f) meta *= M.Exp(-0.046f * (density - 150f));
            float rate = overburden + density * meta;
            if (snowTempC > -0.5f) rate *= 2f; // wet snow settles faster
            return rate;
        }

        /// <summary>Melt rate (kg/m²/s) by a degree-day model. Paved, dark surfaces melt faster.</summary>
        public static float MeltRate(float airTempC, float surfaceHeatFactor)
        {
            const float ddfPerSecond = 3.0f / 86400f; // 3 mm w.e. per °C per day
            return airTempC <= 0f ? 0f : ddfPerSecond * airTempC * surfaceHeatFactor;
        }

        /// <summary>
        /// Density snow is pressed to under a contact pressure (Pa): boots ~20 kPa, blower tires
        /// ~50 kPa, tracks ~10 kPa, car tires ~200 kPa. Empirical saturating curve to ~600 kg/m³.
        /// </summary>
        public static float CompactedDensity(float currentDensity, float contactPressure)
        {
            float target = 600f - 450f * M.Exp(-contactPressure / 60000f);
            return M.Max(currentDensity, target);
        }

        /// <summary>
        /// Angle of repose (radians) of a snow pile. Dry powder ~35°, settled snow steeper, wet
        /// cohesive snow stands up to ~65°.
        /// </summary>
        public static float ReposeAngle(float density, float snowTempC)
        {
            float wet = M.InvLerp(-2f, 0f, snowTempC);
            float deg = 35f + 0.03f * (density - 100f) + 18f * wet;
            return M.Clamp(deg, 30f, 65f) * M.Deg2Rad;
        }

        /// <summary>
        /// Wind speed (m/s at 10 m) needed to move surface snow. Fresh dry snow drifts at ~5 m/s,
        /// older or wetter snow needs much more (Li &amp; Pomeroy 1997).
        /// </summary>
        public static float DriftThreshold(float density, float snowTempC)
        {
            float wet = M.InvLerp(-3f, 0f, snowTempC);
            float u = 5f + 0.06f * M.Max(0f, density - 80f) + 6f * wet;
            return M.Min(u, 30f);
        }

        /// <summary>Wind transport capacity (kg per m of width per s) above threshold.</summary>
        public static float DriftFlux(float windSpeed, float threshold)
        {
            float excess = windSpeed - threshold;
            return excess <= 0f ? 0f : 5e-5f * excess * excess * excess;
        }

        /// <summary>Density of snow after landing from a throw (broken, re-packed, kg/m³).</summary>
        public static float LandedDensity(float sourceDensity) => M.Clamp(sourceDensity * 1.6f, 250f, 520f);

        /// <summary>
        /// Specific energy (J/kg) to cut, break and convey snow into an impeller. Grows steeply
        /// with density; stageEfficiency is 1 for single-stage, higher for auger-fed machines.
        /// </summary>
        public static float CuttingEnergy(float density, float stageEfficiency)
        {
            float e = 120f * M.Pow(M.Max(density, 50f) / 100f, 1.3f);
            return e / M.Max(stageEfficiency, 0.1f);
        }
    }
}
