using SnowSim.Core.Maths;

namespace SnowSim.Core.Weather
{
    /// <summary>What the forecast says, in snow depth (cm), with its uncertainty band.</summary>
    public struct ForecastBand
    {
        public float LowCm;
        public float ExpectedCm;
        public float HighCm;
        /// <summary>Forecast start, hours from the true start (negative = early).</summary>
        public float StartErrorH;
    }

    /// <summary>Forecasts sharpen as the storm gets closer: ±35% at 3 days, ±10% at 6 hours.</summary>
    public static class Forecast
    {
        public static float Sigma(float leadHours) => 0.08f + 0.30f * M.Clamp01(leadHours / 72f);

        public static ForecastBand For(Storm s, float leadHours, ulong seed)
        {
            // Same storm, same lead bucket → same forecast; it updates as the lead shrinks.
            var rng = Rng.Derive(seed ^ (ulong)s.Id * 7919UL, (ulong)(leadHours / 6f));
            float sigma = Sigma(leadHours);
            float bias = M.Exp(sigma * rng.Gaussian());
            float expected = s.TotalDepthM * 100f * bias;
            return new ForecastBand
            {
                ExpectedCm = expected,
                LowCm = expected * M.Exp(-sigma),
                HighCm = expected * M.Exp(sigma),
                StartErrorH = rng.Gaussian() * (0.5f + 4f * M.Clamp01(leadHours / 72f)),
            };
        }
    }
}
