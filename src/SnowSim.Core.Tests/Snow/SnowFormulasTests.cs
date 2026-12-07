using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using Xunit;

namespace SnowSim.Core.Tests.Snow
{
    public class SnowFormulasTests
    {
        [Theory]
        [InlineData(-15f, 60f, 80f)]   // cold powder
        [InlineData(-5f, 70f, 90f)]
        [InlineData(0f, 115f, 125f)]   // near-freezing, heavy
        [InlineData(1f, 135f, 145f)]
        public void NewSnowDensity_MatchesHedstromPomeroy(float t, float lo, float hi)
        {
            Assert.InRange(SnowFormulas.NewSnowDensity(t, 0f), lo, hi);
        }

        [Fact]
        public void NewSnowDensity_WindPacksSnow()
        {
            Assert.True(SnowFormulas.NewSnowDensity(-8f, 15f) > SnowFormulas.NewSnowDensity(-8f, 0f) + 50f);
        }

        [Fact]
        public void SnowFraction_RainAboveTwoAndHalf()
        {
            Assert.Equal(1f, SnowFormulas.SnowFraction(-3f), 3);
            Assert.Equal(0f, SnowFormulas.SnowFraction(3f), 3);
            Assert.InRange(SnowFormulas.SnowFraction(1.5f), 0.3f, 0.7f);
        }

        [Fact]
        public void Settlement_FreshSnowLosesAboutAThirdOfDepthInADay()
        {
            float rho = 80f, swe = 0.20f * 80f; // 20 cm of fresh snow
            for (int s = 0; s < 24 * 60; s++)
                rho += SnowFormulas.SettlementRate(rho, swe, -5f) * 60f;
            float depthRatio = 80f / rho;
            Assert.InRange(depthRatio, 0.55f, 0.8f);
        }

        [Fact]
        public void Compaction_TiresPackTracksDont()
        {
            Assert.True(SnowFormulas.CompactedDensity(100f, 50000f) >= SnowFormulas.PackedDensity);  // blower tire
            Assert.True(SnowFormulas.CompactedDensity(100f, 10000f) < 250f);                         // tracks
            Assert.True(SnowFormulas.CompactedDensity(100f, 200000f) > 550f);                        // car tire
            Assert.Equal(500f, SnowFormulas.CompactedDensity(500f, 10000f), 2);                      // never loosens
        }

        [Fact]
        public void Repose_WetSnowStandsSteeperThanPowder()
        {
            float powder = SnowFormulas.ReposeAngle(80f, -10f) / M.Deg2Rad;
            float wet = SnowFormulas.ReposeAngle(350f, 0f) / M.Deg2Rad;
            Assert.InRange(powder, 30f, 40f);
            Assert.InRange(wet, 55f, 65f);
        }

        [Fact]
        public void Drift_OnlyAboveThreshold_AndCubic()
        {
            float th = SnowFormulas.DriftThreshold(80f, -10f);
            Assert.InRange(th, 4.5f, 6f);
            Assert.Equal(0f, SnowFormulas.DriftFlux(th - 0.5f, th), 6);
            float q1 = SnowFormulas.DriftFlux(th + 5f, th), q2 = SnowFormulas.DriftFlux(th + 10f, th);
            Assert.Equal(8f, q2 / q1, 2);
            Assert.True(SnowFormulas.DriftThreshold(300f, -10f) > 15f); // settled snow barely drifts
        }

        [Fact]
        public void CuttingEnergy_DenseSnowCostsMore_AugersHelp()
        {
            float powder = SnowFormulas.CuttingEnergy(80f, 1f);
            float wet = SnowFormulas.CuttingEnergy(350f, 1f);
            Assert.True(wet > 5f * powder);
            Assert.True(SnowFormulas.CuttingEnergy(350f, 1.45f) < wet);
        }

        [Fact]
        public void Melt_ZeroBelowFreezing_FasterOnAsphalt()
        {
            Assert.Equal(0f, SnowFormulas.MeltRate(-1f, 1.5f), 6);
            Assert.True(SnowFormulas.MeltRate(3f, 1.5f) > SnowFormulas.MeltRate(3f, 0.8f));
        }
    }
}
