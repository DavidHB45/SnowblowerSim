using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using Xunit;

namespace SnowSim.Core.Tests.Snow
{
    public class SnowGridTests
    {
        [Fact]
        public void Snowfall_TenMmWaterAtMinusFive_IsAboutTwelveCm()
        {
            var g = new SnowGrid(4, 4);
            float rate = 10f / 3600f; // 10 mm/h
            for (int s = 0; s < 60; s++) g.StepSnowfall(rate, -5f, 0f, 60f);
            Assert.InRange(g.Depth[5], 0.11f, 0.14f);
            Assert.Equal(10f, g.Swe[5], 2);
        }

        [Fact]
        public void Slump_ConservesMass_AndRelaxesToRepose()
        {
            var g = new SnowGrid(41, 41);
            int c = g.Index(20, 20);
            g.AddSnow(c, 0.8f * 300f, 300f); // an 80 cm spike of thrown snow
            double before = g.TotalMass();
            g.StepSlump(-5f, 400);
            Assert.Equal(before, g.TotalMass(), 3);
            Assert.True(g.Depth[c] < 0.4f);
            float tan = M.Tan(SnowFormulas.ReposeAngle(g.Density(c), -5f));
            for (int k = 0; k < 4; k++)
            {
                int j = SlumpKernel.Neighbor(41, 41, 20, 20, k);
                float slope = (g.SurfaceHeight(c) - g.SurfaceHeight(j)) / g.CellSize;
                Assert.True(slope <= tan * 1.3f, $"slope {slope} vs tan {tan}");
            }
        }

        [Fact]
        public void Slump_WallsHoldSnow()
        {
            var g = new SnowGrid(10, 3);
            for (int y = 0; y < 3; y++) g.Solid[g.Index(5, y)] = 1;
            for (int y = 0; y < 3; y++) g.AddSnow(g.Index(4, y), 1f * 300f, 300f);
            g.StepSlump(-5f, 200);
            for (int y = 0; y < 3; y++)
                for (int x = 5; x < 10; x++) Assert.Equal(0f, g.Swe[g.Index(x, y)], 5);
        }

        [Fact]
        public void Drift_PilesAgainstFence_ScoursOpenGround()
        {
            var g = new SnowGrid(60, 20);
            g.FillUniform(0.10f, 80f);
            // Fence across the domain at x = 20; wind blows +X.
            for (int y = 0; y < 20; y++) { int i = g.Index(20, y); g.Solid[i] = 1; g.Swe[i] = 0; g.Depth[i] = 0; }
            for (int s = 0; s < 120; s++) g.StepDrift(new Float2(14f, 0f), -10f, 5f);
            // Snow piles up against the windward face; downstream of the fence it is sheltered.
            float windwardSwe = g.Swe[g.Index(19, 10)];
            float openSwe = g.Swe[g.Index(45, 10)];
            Assert.True(windwardSwe > 8f * 1.5f, $"windward {windwardSwe}");
            Assert.True(windwardSwe > openSwe * 1.5f, $"windward {windwardSwe} open {openSwe}");
        }

        [Fact]
        public void Drift_NoWindNoChange()
        {
            var g = new SnowGrid(10, 10);
            g.FillUniform(0.2f, 90f);
            double before = g.TotalMass();
            g.StepDrift(new Float2(0f, 0f), -5f, 60f);
            Assert.Equal(before, g.TotalMass(), 4);
        }

        [Fact]
        public void SettleAndMelt_ConservesMassBelowFreezing()
        {
            var g = new SnowGrid(5, 5);
            g.FillUniform(0.3f, 90f);
            double before = g.TotalMass();
            for (int s = 0; s < 100; s++) g.StepSettleAndMelt(-4f, 60f);
            Assert.Equal(before, g.TotalMass(), 3);
            Assert.True(g.Depth[0] < 0.3f);
        }

        [Fact]
        public void Compact_KeepsMassRaisesDensity()
        {
            var g = new SnowGrid(2, 2);
            g.FillUniform(0.2f, 100f);
            g.Compact(0, 50000f);
            Assert.Equal(20f, g.Swe[0], 3);
            Assert.True(g.Density(0) >= SnowFormulas.PackedDensity);
        }

        [Fact]
        public void RemoveSnow_TakesFromTop()
        {
            var g = new SnowGrid(1, 1);
            g.AddSnow(0, 10f, 100f);
            Assert.Equal(4f, g.RemoveSnow(0, 4f), 4);
            Assert.Equal(0.06f, g.Depth[0], 4);
            Assert.Equal(6f, g.RemoveSnow(0, 99f), 4);
            Assert.Equal(0f, g.Depth[0], 6);
        }
    }
}
