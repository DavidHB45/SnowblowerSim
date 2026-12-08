using System;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Angle-of-repose relaxation ("slump"): snow steeper than its repose angle slides to
    /// lower neighbors. Two gather passes so every cell writes only itself (race-free for
    /// IJobParallelFor) and mass is conserved exactly, after a per-cell tan pass:
    ///   Pass 0 (TanRepose): tan of each cell's repose angle into a scratch array, once per
    ///     slump pass (one double tan per cell instead of five; same values, so bit-identical).
    ///   Pass 1 (OutflowScale): how much of each cell's wanted outflow it can actually give.
    ///   Pass 2 (Apply): each cell sums what it gives and what neighbors give it.
    /// Solid cells and grid edges are walls.
    /// </summary>
    public static class SlumpKernel
    {
        /// <summary>Fraction of the over-steep excess moved per pass, per neighbor. Stable at ≤ 0.2.</summary>
        public const float Relax = 0.2f;

        /// <summary>Depth (m) cell `i` wants to send to neighbor `j`, before its supply limit.</summary>
        public static float PairFlow(float surfI, float surfJ, float depthI, float tanRepose, float cellSize)
        {
            if (depthI <= 0f) return 0f;
            float excess = (surfI - surfJ) - tanRepose * cellSize;
            return excess > 0f ? Relax * excess : 0f;
        }

        /// <summary>Pass 0 for cell i: tan of its repose angle (empty cells use powder, 100 kg/m³).</summary>
        public static float TanRepose(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth, int i, float snowTempC)
        {
            float rho = depth[i] > 1e-6f ? swe[i] / depth[i] : 100f;
            return M.Tan(SnowFormulas.ReposeAngle(rho, snowTempC));
        }

        /// <summary>Pass 1 for cell (x, y): the supply scale [0, 1] for its outflows.</summary>
        public static float OutflowScale(ReadOnlySpan<float> depth, ReadOnlySpan<float> ground,
            ReadOnlySpan<byte> solid, ReadOnlySpan<float> tanRepose, int w, int h, int x, int y, float cellSize)
        {
            int i = y * w + x;
            if (solid[i] != 0 || depth[i] <= 0f) return 0f;
            float tan = tanRepose[i];
            float s = ground[i] + depth[i];
            float want = 0f;
            for (int k = 0; k < 4; k++)
            {
                int j = Neighbor(w, h, x, y, k);
                if (j < 0 || solid[j] != 0) continue;
                want += PairFlow(s, ground[j] + depth[j], depth[i], tan, cellSize);
            }
            return want <= 1e-9f ? 0f : M.Min(1f, depth[i] / want);
        }

        /// <summary>
        /// Pass 2 for cell (x, y): net change in swe (kg/m²) and depth (m) from all four neighbors.
        /// </summary>
        public static void Apply(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth,
            ReadOnlySpan<float> ground, ReadOnlySpan<byte> solid, ReadOnlySpan<float> tanRepose,
            ReadOnlySpan<float> scale, int w, int h, int x, int y, float cellSize,
            out float dSwe, out float dDepth)
        {
            dSwe = 0f;
            dDepth = 0f;
            int i = y * w + x;
            if (solid[i] != 0) return;
            float si = ground[i] + depth[i];
            float tanI = tanRepose[i];
            float rhoI = depth[i] > 1e-6f ? swe[i] / depth[i] : 0f;
            for (int k = 0; k < 4; k++)
            {
                int j = Neighbor(w, h, x, y, k);
                if (j < 0 || solid[j] != 0) continue;
                float sj = ground[j] + depth[j];
                float outD = PairFlow(si, sj, depth[i], tanI, cellSize) * scale[i];
                float tanJ = tanRepose[j];
                float inD = PairFlow(sj, si, depth[j], tanJ, cellSize) * scale[j];
                float rhoJ = depth[j] > 1e-6f ? swe[j] / depth[j] : 0f;
                dDepth += inD - outD;
                dSwe += inD * rhoJ - outD * rhoI;
            }
        }

        /// <summary>Index of neighbor k (0 = -X, 1 = +X, 2 = -Y, 3 = +Y), or -1 off-grid.</summary>
        public static int Neighbor(int w, int h, int x, int y, int k)
        {
            switch (k)
            {
                case 0: return x > 0 ? y * w + x - 1 : -1;
                case 1: return x < w - 1 ? y * w + x + 1 : -1;
                case 2: return y > 0 ? (y - 1) * w + x : -1;
                default: return y < h - 1 ? (y + 1) * w + x : -1;
            }
        }
    }
}
