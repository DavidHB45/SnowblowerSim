using SnowSim.Core.Maths;

namespace SnowSim.Core.Throw
{
    /// <summary>
    /// Flight of a snow parcel with quadratic air drag relative to the wind:
    ///   dv/dt = g − k |v − w| (v − w),   k = 0.5 ρ_air C_d A / m  (1/m).
    /// Semi-implicit Euler at a fixed step. World frame: +Y up. Burst-safe.
    /// </summary>
    public static class Ballistics
    {
        public const float Step = 0.005f;
        public const float MaxTime = 6f;

        /// <summary>
        /// Fly from `start` with `velocity` until the parcel drops to `landingY`. Returns the landing
        /// point; flightTime is the time in the air.
        /// </summary>
        public static Float3 Simulate(Float3 start, Float3 velocity, Float3 wind, float k, float landingY,
            out float flightTime)
        {
            Float3 p = start, v = velocity;
            float t = 0f;
            while (t < MaxTime)
            {
                Float3 rel = v - wind;
                float speed = Float3.Length(rel);
                Float3 acc = new Float3(0f, -M.G, 0f) - rel * (k * speed);
                v = v + acc * Step;
                Float3 next = p + v * Step;
                t += Step;
                if (next.y <= landingY && v.y < 0f)
                {
                    float f = (p.y - landingY) / M.Max(p.y - next.y, 1e-6f);
                    p = Float3.Lerp(p, next, M.Clamp01(f));
                    flightTime = t - Step * (1f - M.Clamp01(f));
                    return new Float3(p.x, landingY, p.z);
                }
                p = next;
            }
            flightTime = t;
            return new Float3(p.x, landingY, p.z);
        }

        /// <summary>Horizontal distance flown over flat ground from a given launch height.</summary>
        public static float Range(float speed, float pitchRad, float launchHeight, float k, float headwind)
        {
            var v = new Float3(0f, speed * M.Sin(pitchRad), speed * M.Cos(pitchRad));
            var land = Simulate(new Float3(0f, launchHeight, 0f), v, new Float3(0f, 0f, -headwind), k, 0f, out _);
            return land.z;
        }
    }
}
