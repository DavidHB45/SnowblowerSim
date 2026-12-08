using System;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Tests.Snow
{
    /// <summary>
    /// Frozen C1 SlumpKernel (tan computed inline, five times per cell in Apply). Test-only
    /// reference for <see cref="KernelBitIdentityTests"/>; never "fix" it.
    /// </summary>
    internal static class FrozenC1Slump
    {
        private static float Tan(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth, int i, float snowTempC)
        {
            float rho = depth[i] > 1e-6f ? swe[i] / depth[i] : 100f;
            return M.Tan(SnowFormulas.ReposeAngle(rho, snowTempC));
        }

        public static float OutflowScale(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth,
            ReadOnlySpan<float> ground, ReadOnlySpan<byte> solid, int w, int h, int x, int y,
            float cellSize, float snowTempC)
        {
            int i = y * w + x;
            if (solid[i] != 0 || depth[i] <= 0f) return 0f;
            float tan = Tan(swe, depth, i, snowTempC);
            float s = ground[i] + depth[i];
            float want = 0f;
            for (int k = 0; k < 4; k++)
            {
                int j = SlumpKernel.Neighbor(w, h, x, y, k);
                if (j < 0 || solid[j] != 0) continue;
                want += SlumpKernel.PairFlow(s, ground[j] + depth[j], depth[i], tan, cellSize);
            }
            return want <= 1e-9f ? 0f : M.Min(1f, depth[i] / want);
        }

        public static void Apply(ReadOnlySpan<float> swe, ReadOnlySpan<float> depth,
            ReadOnlySpan<float> ground, ReadOnlySpan<byte> solid, ReadOnlySpan<float> scale,
            int w, int h, int x, int y, float cellSize, float snowTempC,
            out float dSwe, out float dDepth)
        {
            dSwe = 0f;
            dDepth = 0f;
            int i = y * w + x;
            if (solid[i] != 0) return;
            float si = ground[i] + depth[i];
            float tanI = Tan(swe, depth, i, snowTempC);
            float rhoI = depth[i] > 1e-6f ? swe[i] / depth[i] : 0f;
            for (int k = 0; k < 4; k++)
            {
                int j = SlumpKernel.Neighbor(w, h, x, y, k);
                if (j < 0 || solid[j] != 0) continue;
                float sj = ground[j] + depth[j];
                float outD = SlumpKernel.PairFlow(si, sj, depth[i], tanI, cellSize) * scale[i];
                float tanJ = Tan(swe, depth, j, snowTempC);
                float inD = SlumpKernel.PairFlow(sj, si, depth[j], tanJ, cellSize) * scale[j];
                float rhoJ = depth[j] > 1e-6f ? swe[j] / depth[j] : 0f;
                dDepth += inD - outD;
                dSwe += inD * rhoJ - outD * rhoI;
            }
        }
    }
}
