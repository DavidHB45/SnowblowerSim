using System;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Commit pass of the two-pass kernels (slump, drift): add each cell's net change, clean up
    /// specks and cap density at ice. Burst-compatible.
    /// </summary>
    public static class CommitKernel
    {
        public static void Apply(Span<float> swe, Span<float> depth,
            ReadOnlySpan<float> dSwe, ReadOnlySpan<float> dDepth, int i)
        {
            swe[i] = M.Max(0f, swe[i] + dSwe[i]);
            depth[i] = M.Max(0f, depth[i] + dDepth[i]);
            if (swe[i] <= 1e-6f || depth[i] <= 1e-7f) { swe[i] = 0f; depth[i] = 0f; }
            else if (swe[i] > depth[i] * SnowFormulas.IceDensity) depth[i] = swe[i] / SnowFormulas.IceDensity;
        }
    }
}
