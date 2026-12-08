using System;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using Xunit;

namespace SnowSim.Core.Tests.Snow
{
    /// <summary>
    /// U1-S1: lifting snowfall, settle/melt and commit into kernels, and slump's tan into a scratch
    /// pass, must not change a single bit. A seeded storm runs on two identical grids: one through
    /// the frozen C1 loops, one through SnowGrid's kernel-based steps. Every cell must match exactly.
    /// </summary>
    public class KernelBitIdentityTests
    {
        /// <summary>A seeded yard: random slopes, surfaces, solid blocks, starting snow and a spike.</summary>
        internal static SnowGrid SeededYard(ulong seed, int w = 72, int h = 56)
        {
            var g = new SnowGrid(w, h);
            var rng = new Rng(seed);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = g.Index(x, y);
                g.Ground[i] = 0.02f * x * 0.1f + 0.05f * MathF.Sin(y * 0.3f) + (x > 40 && x < 44 ? 0.15f : 0f);
                g.Surface[i] = (byte)rng.Range(1, 8);
            }
            for (int b = 0; b < 6; b++)
            {
                int bx = rng.Range(2, w - 10), by = rng.Range(2, h - 10), bw = rng.Range(2, 8), bh = rng.Range(2, 8);
                for (int y = by; y < by + bh; y++)
                for (int x = bx; x < bx + bw; x++) g.Solid[g.Index(x, y)] = 1;
            }
            g.FillUniform(0.10f, 120f);
            for (int k = 0; k < 4; k++)
            {
                int i = g.Index(rng.Range(5, w - 5), rng.Range(5, h - 5));
                if (g.Solid[i] == 0) g.AddSnow(i, 0.9f * 320f, 320f);
            }
            return g;
        }

        private static void FrozenStep(SnowGrid g, float t, Float2 wind, float precip, float dt)
        {
            FrozenC1Steps.Snowfall(g, precip, t, Float2.Length(wind), dt);
            FrozenC1Steps.SettleAndMelt(g, t, dt);
            int sub = (int)Math.Ceiling(dt / 300f);
            for (int k = 0; k < sub; k++) FrozenC1Steps.Drift(g, wind, M.Min(t, 0f), dt / sub);
            FrozenC1Steps.Slump(g, M.Min(t, 0f), 2);
        }

        private static void KernelStep(SnowGrid g, float t, Float2 wind, float precip, float dt)
        {
            g.StepSnowfall(precip, t, Float2.Length(wind), dt);
            g.StepSettleAndMelt(t, dt);
            int sub = (int)Math.Ceiling(dt / 300f);
            for (int k = 0; k < sub; k++) g.StepDrift(wind, M.Min(t, 0f), dt / sub);
            g.StepSlump(M.Min(t, 0f), 2);
        }

        [Theory]
        [InlineData(1UL)]
        [InlineData(2026UL)]
        public void SeededStorm_KernelSteps_AreBitIdenticalToC1(ulong seed)
        {
            var a = SeededYard(seed);
            var b = SeededYard(seed);
            var rng = new Rng(seed ^ 0xABCDUL);
            for (int s = 0; s < 32; s++)
            {
                // Temperature walks from -8 °C up through +2 °C, so rain, melt and settling all run.
                float t = -8f + 10f * s / 31f;
                var wind = new Float2(rng.Range(-9f, 9f), rng.Range(-9f, 9f));
                float precip = rng.Range(0f, 6f) / 3600f;
                float dt = s % 3 == 0 ? 900f : 420f;
                FrozenStep(a, t, wind, precip, dt);
                KernelStep(b, t, wind, precip, dt);
            }
            AssertBitIdentical(a.Swe, b.Swe, "Swe");
            AssertBitIdentical(a.Depth, b.Depth, "Depth");
            Assert.True(a.TotalMass() > 0.0);
        }

        [Fact]
        public void AddAndRemove_InstanceMethods_MatchSnowCellHelpers()
        {
            float swe = 0f, depth = 0f;
            SnowCell.Add(ref swe, ref depth, 12f, 150f);
            float took = SnowCell.Remove(ref swe, ref depth, 5f);
            var g = new SnowGrid(1, 1);
            g.AddSnow(0, 12f, 150f);
            Assert.Equal(took, g.RemoveSnow(0, 5f));
            Assert.Equal(BitConverter.SingleToInt32Bits(swe), BitConverter.SingleToInt32Bits(g.Swe[0]));
            Assert.Equal(BitConverter.SingleToInt32Bits(depth), BitConverter.SingleToInt32Bits(g.Depth[0]));
        }

        internal static void AssertBitIdentical(float[] expected, float[] actual, string name)
        {
            Assert.Equal(expected.Length, actual.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                int e = BitConverter.SingleToInt32Bits(expected[i]), a = BitConverter.SingleToInt32Bits(actual[i]);
                if (e != a) Assert.Fail($"{name}[{i}] differs: C1 {expected[i]:R} vs kernels {actual[i]:R}");
            }
        }
    }
}
