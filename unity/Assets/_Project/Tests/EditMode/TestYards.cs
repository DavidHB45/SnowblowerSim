using NUnit.Framework;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Tests.EditMode
{
    /// <summary>Seeded test grids for the snow job tests.</summary>
    internal static class TestYards
    {
        /// <summary>
        /// A seeded yard with slopes, a 15 cm curb step, mixed surfaces, solid blocks, 10 cm of
        /// snow and a few thrown piles. `walled` makes the border solid so drift is closed.
        /// </summary>
        public static SnowGrid Seeded(ulong seed, int w = 128, int h = 96, bool walled = false)
        {
            var g = new SnowGrid(w, h);
            var rng = new Rng(seed);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = g.Index(x, y);
                g.Ground[i] = 0.004f * x + 0.05f * M.Sin(y * 0.21f) + (y > h / 2 ? 0.15f : 0f);
                g.Surface[i] = (byte)rng.Range(1, 8);
                if (walled && (x == 0 || y == 0 || x == w - 1 || y == h - 1)) g.Solid[i] = 1;
            }
            for (int b = 0; b < 8; b++)
            {
                int bx = rng.Range(2, w - 12), by = rng.Range(2, h - 12), bw = rng.Range(2, 10), bh = rng.Range(2, 10);
                for (int y = by; y < by + bh; y++)
                for (int x = bx; x < bx + bw; x++) g.Solid[g.Index(x, y)] = 1;
            }
            g.FillUniform(0.10f, 120f);
            for (int k = 0; k < 6; k++)
            {
                int i = g.Index(rng.Range(6, w - 6), rng.Range(6, h - 6));
                if (g.Solid[i] == 0) g.AddSnow(i, 0.8f * 300f, 300f);
            }
            return g;
        }

        /// <summary>
        /// Jobs vs Core: |job − core| ≤ 1e-5 × max(1, |core|) per cell (the plan's ceiling; Burst's
        /// double math isn't bit-identical to .NET's). Don't tighten it.
        /// </summary>
        public static void AssertClose(float[] core, float[] job, string name)
        {
            Assert.AreEqual(core.Length, job.Length);
            float worst = 0f;
            int at = -1;
            for (int i = 0; i < core.Length; i++)
            {
                float err = M.Abs(job[i] - core[i]) / M.Max(1f, M.Abs(core[i]));
                if (err > worst) { worst = err; at = i; }
            }
            Assert.LessOrEqual(worst, 1e-5f, $"{name}[{at}]: core {(at >= 0 ? core[at] : 0f):R} vs job {(at >= 0 ? job[at] : 0f):R}");
        }
    }
}
