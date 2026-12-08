using System;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Tests.Snow
{
    /// <summary>
    /// Frozen copy of SnowGrid's whole-grid steps as they were at the end of C1 (before U1-S1 lifted
    /// them into kernels and moved slump's tan into a scratch pass). Test-only: it exists so
    /// <see cref="KernelBitIdentityTests"/> can prove the refactor changed no bit. Never call this
    /// from production code, and never "fix" it.
    /// </summary>
    internal static class FrozenC1Steps
    {
        public static void Snowfall(SnowGrid g, float precipRate, float airTempC, float windSpeed, float dt)
        {
            if (precipRate <= 0f) return;
            float snowFrac = SnowFormulas.SnowFraction(airTempC);
            float rho = SnowFormulas.NewSnowDensity(airTempC, windSpeed);
            float snow = precipRate * dt * snowFrac;
            float rain = precipRate * dt * (1f - snowFrac);
            for (int i = 0; i < g.Count; i++)
            {
                if (snow > 0f)
                {
                    g.Swe[i] += snow;
                    g.Depth[i] += snow / M.Max(rho, SnowFormulas.MinDensity);
                }
                if (rain > 0f && g.Depth[i] > 0f) g.Swe[i] = M.Min(g.Swe[i] + rain, g.Depth[i] * SnowFormulas.MaxNaturalDensity);
            }
        }

        public static void SettleAndMelt(SnowGrid g, float airTempC, float dt)
        {
            float snowT = M.Min(airTempC, 0f);
            for (int i = 0; i < g.Count; i++)
            {
                if (g.Depth[i] <= 0f) continue;
                float rho = g.Density(i);
                if (rho < SnowFormulas.MaxNaturalDensity)
                {
                    float rate = SnowFormulas.SettlementRate(rho, g.Swe[i], snowT);
                    float newRho = M.Min(rho + rate * dt, SnowFormulas.MaxNaturalDensity);
                    g.Depth[i] = g.Swe[i] / newRho;
                }
                float melt = SnowFormulas.MeltRate(airTempC, Heat(g.Surface[i])) * dt;
                if (melt > 0f) Remove(g, i, melt);
            }
        }

        private static void Remove(SnowGrid g, int i, float swe)
        {
            float take = M.Min(swe, g.Swe[i]);
            if (take <= 0f) return;
            float rho = g.Density(i);
            g.Swe[i] -= take;
            g.Depth[i] = g.Swe[i] <= 1e-6f ? 0f : M.Max(0f, g.Depth[i] - take / M.Max(rho, SnowFormulas.MinDensity));
            if (g.Swe[i] <= 1e-6f) g.Swe[i] = 0f;
        }

        private static float Heat(byte surface)
        {
            switch (surface)
            {
                case 1: return 1.5f;
                case 2: return 1.2f;
                case 3: return 1.1f;
                case 4: return 1.0f;
                default: return 0.8f;
            }
        }

        public static void Slump(SnowGrid g, float snowTempC, int passes)
        {
            int n = g.Count, w = g.Width, h = g.Height;
            var scale = new float[n];
            var ds = new float[n];
            var dd = new float[n];
            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    scale[y * w + x] = FrozenC1Slump.OutflowScale(g.Swe, g.Depth, g.Ground, g.Solid, w, h, x, y, g.CellSize, snowTempC);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    FrozenC1Slump.Apply(g.Swe, g.Depth, g.Ground, g.Solid, scale, w, h, x, y, g.CellSize, snowTempC, out ds[i], out dd[i]);
                }
                Commit(g, ds, dd);
            }
        }

        public static void Drift(SnowGrid g, Float2 wind, float snowTempC, float dt)
        {
            int n = g.Count, w = g.Width, h = g.Height;
            var qx = new float[n];
            var qy = new float[n];
            var ds = new float[n];
            var dd = new float[n];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                DriftKernel.Outflow(g.Swe, g.Depth, g.Ground, g.Solid, w, h, x, y, g.CellSize, wind, snowTempC, dt, out qx[i], out qy[i]);
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                DriftKernel.Apply(g.Swe, g.Depth, g.Solid, qx, qy, w, h, x, y, g.CellSize, wind, dt, out ds[i], out dd[i]);
            }
            Commit(g, ds, dd);
        }

        private static void Commit(SnowGrid g, float[] dSwe, float[] dDepth)
        {
            for (int i = 0; i < g.Count; i++)
            {
                g.Swe[i] = M.Max(0f, g.Swe[i] + dSwe[i]);
                g.Depth[i] = M.Max(0f, g.Depth[i] + dDepth[i]);
                if (g.Swe[i] <= 1e-6f || g.Depth[i] <= 1e-7f) { g.Swe[i] = 0f; g.Depth[i] = 0f; }
                else if (g.Swe[i] > g.Depth[i] * SnowFormulas.IceDensity) g.Depth[i] = g.Swe[i] / SnowFormulas.IceDensity;
            }
        }
    }
}
