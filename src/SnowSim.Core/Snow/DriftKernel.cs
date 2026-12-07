using System;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Wind drifting of loose snow. Donor-cell upwind transport along X and Y. Wind speed is
    /// reduced in the lee of anything taller upwind (a house, a parked car, the pile you just
    /// threw), so drifts form behind obstacles and refill cleared driveways on windy nights.
    /// Two gather passes like <see cref="SlumpKernel"/>. Grid edges are open: the upwind edge
    /// receives what it sends (long fetch), the downwind edge loses snow.
    /// </summary>
    public static class DriftKernel
    {
        /// <summary>Snow denser than this is too bonded to drift.</summary>
        public const float MaxErodibleDensity = 250f;
        /// <summary>Density of wind-deposited snow (wind slab).</summary>
        public const float DepositDensity = 280f;
        /// <summary>Height difference (m) over which the lee shelter fades out.</summary>
        public const float ShelterHeight = 0.6f;
        public const float MinShelter = 0.15f;

        /// <summary>Pass 1: limited outflow fluxes (kg/m/s) along X and Y for cell (x, y).</summary>
        public static void Outflow(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth,
            ReadOnlySpan<float> ground, ReadOnlySpan<byte> solid, int w, int h, int x, int y,
            float cellSize, Float2 wind, float snowTempC, float dt, out float qx, out float qy)
        {
            qx = 0f;
            qy = 0f;
            int i = y * w + x;
            float u = Float2.Length(wind);
            if (u < 1e-3f || solid[i] != 0 || depth[i] <= 0f) return;
            float rho = swe[i] / depth[i];
            if (rho >= MaxErodibleDensity) return;

            int sx = wind.x > 0f ? 1 : -1, sy = wind.y > 0f ? 1 : -1;
            bool xDominant = M.Abs(wind.x) >= M.Abs(wind.y);
            int ux = xDominant ? x - sx : x, uy = xDominant ? y : y - sy;
            float shelter = 1f;
            if (ux >= 0 && uy >= 0 && ux < w && uy < h)
            {
                int up = uy * w + ux;
                shelter = solid[up] != 0
                    ? MinShelter
                    : M.Clamp(1f - M.Max(0f, ground[up] + depth[up] - ground[i] - depth[i]) / ShelterHeight, MinShelter, 1f);
            }

            float q = SnowFormulas.DriftFlux(u * shelter, SnowFormulas.DriftThreshold(rho, snowTempC));
            if (q <= 0f) return;
            qx = q * M.Abs(wind.x) / u;
            qy = q * M.Abs(wind.y) / u;
            if (Blocked(solid, w, h, x + sx, y)) qx = 0f;
            if (Blocked(solid, w, h, x, y + sy)) qy = 0f;

            float outMass = (qx + qy) * dt / cellSize;
            if (outMass > swe[i]) { float k = swe[i] / outMass; qx *= k; qy *= k; }
        }

        private static bool Blocked(ReadOnlySpan<byte> solid, int w, int h, int x, int y) =>
            x >= 0 && y >= 0 && x < w && y < h && solid[y * w + x] != 0;

        /// <summary>Pass 2: net swe (kg/m²) and depth (m) change for cell (x, y).</summary>
        public static void Apply(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth,
            ReadOnlySpan<byte> solid, ReadOnlySpan<float> qxs, ReadOnlySpan<float> qys,
            int w, int h, int x, int y, float cellSize, Float2 wind, float dt,
            out float dSwe, out float dDepth)
        {
            dSwe = 0f;
            dDepth = 0f;
            int i = y * w + x;
            if (solid[i] != 0) return;
            int sx = wind.x > 0f ? 1 : -1, sy = wind.y > 0f ? 1 : -1;
            float inX = Upwind(solid, qxs, w, h, x - sx, y, qxs[i]);
            float inY = Upwind(solid, qys, w, h, x, y - sy, qys[i]);
            float k = dt / cellSize;
            float inMass = (inX + inY) * k;
            float outMass = (qxs[i] + qys[i]) * k;
            float rho = depth[i] > 1e-6f ? swe[i] / depth[i] : DepositDensity;
            dSwe = inMass - outMass;
            dDepth = inMass / DepositDensity - outMass / M.Max(rho, SnowFormulas.MinDensity);
        }

        private static float Upwind(ReadOnlySpan<byte> solid, ReadOnlySpan<float> q, int w, int h, int x, int y, float edgeValue)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return edgeValue;
            int j = y * w + x;
            return solid[j] != 0 ? 0f : q[j];
        }
    }
}
