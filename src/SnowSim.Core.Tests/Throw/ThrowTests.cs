using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Throw;
using Xunit;

namespace SnowSim.Core.Tests.Throw
{
    public class ThrowTests
    {
        private static float Range(MachineSpec m) =>
            ThrowModel.NominalRange(SpecResolver.Resolve(m, default, 0f), 150f, -6f, 45f * M.Deg2Rad);

        [Fact]
        public void Vacuum_MatchesAnalyticRange()
        {
            float v = 12f, a = 45f * M.Deg2Rad;
            Assert.InRange(Ballistics.Range(v, a, 0f, 0f, 0f), v * v / M.G - 0.1f, v * v / M.G + 0.1f);
        }

        [Fact]
        public void ThrowDistances_GrowUpTheRoster()
        {
            Assert.InRange(Range(MachineCatalog.Toro38475), 5f, 7.5f);      // 18" single-stage: 25 ft max
            Assert.InRange(Range(MachineCatalog.Ariens920036), 8.5f, 11f);  // 24" two-stage: 40 ft max
            Assert.InRange(Range(MachineCatalog.Toro39961), 10.5f, 13.5f);  // 28" two-stage: 49 ft max
            Assert.InRange(Range(MachineCatalog.Toro38844), 13f, 16.5f);    // 32" two-stage: 60 ft max
            Assert.True(Range(MachineCatalog.MbMb4) > 30f);                  // airport rotary: 150 ft max
        }

        [Fact]
        public void ImpellerUpgrade_ThrowsFurther()
        {
            var stock = SpecResolver.Resolve(MachineCatalog.Ariens920036, default, 0f);
            var up = SpecResolver.Resolve(MachineCatalog.Ariens920036, new UpgradeState { Impeller = 3 }, 0f);
            float a = 45f * M.Deg2Rad;
            Assert.True(ThrowModel.NominalRange(up, 150f, -6f, a) > ThrowModel.NominalRange(stock, 150f, -6f, a) + 1.5f);
        }

        [Fact]
        public void Wind_HeadwindShortens_TailwindLengthens()
        {
            float k = ThrowModel.Drag(90f, -10f, 5f), a = 40f * M.Deg2Rad;
            float calm = Ballistics.Range(13f, a, 1f, k, 0f);
            Assert.True(Ballistics.Range(13f, a, 1f, k, 8f) < calm - 1f);
            Assert.True(Ballistics.Range(13f, a, 1f, k, -8f) > calm + 1f);
        }

        [Fact]
        public void Crosswind_BlowsPowderSidewaysMoreThanWetSnow()
        {
            var v = new Float3(0f, 9f, 9f);
            var wind = new Float3(8f, 0f, 0f);
            var powder = Ballistics.Simulate(new Float3(0f, 1f, 0f), v, wind, ThrowModel.Drag(80f, -12f, 4f), 0f, out _);
            var wet = Ballistics.Simulate(new Float3(0f, 1f, 0f), v, wind, ThrowModel.Drag(350f, 0f, 4f), 0f, out _);
            Assert.True(powder.x > wet.x + 0.5f);
        }

        [Fact]
        public void LowDeflector_ThrowsShortAndFlat()
        {
            float k = ThrowModel.Drag(150f, -5f, 10f);
            Assert.True(Ballistics.Range(13f, 15f * M.Deg2Rad, 1f, k, 0f) < Ballistics.Range(13f, 42f * M.Deg2Rad, 1f, k, 0f) - 2f);
        }

        [Fact]
        public void Splat_ConservesMass_AndTalliesFeatures()
        {
            var g = new SnowGrid(80, 80);
            for (int i = 0; i < g.Count; i++) g.Feature[i] = (byte)(g.CellCenter(i % 80, i / 80).x < 4f ? 5 : 9);
            var tally = new LandingTally();
            Deposition.Splat(g, new Float2(4f, 4f), new Float2(1f, 0f), new Float2(0.6f, 0.4f), 30f, 300f, tally);
            Assert.Equal(30.0, g.TotalMass(), 2);
            Assert.Equal(30f, tally.ByFeature[5] + tally.ByFeature[9], 2);
            Assert.InRange(tally.ByFeature[5], 10f, 20f);
        }

        [Fact]
        public void Splat_OffGridMassIsTallied()
        {
            var g = new SnowGrid(20, 20);
            var tally = new LandingTally();
            Deposition.Splat(g, new Float2(0f, 1f), new Float2(1f, 0f), new Float2(0.5f, 0.5f), 10f, 300f, tally);
            Assert.InRange(tally.OffGridKg, 3f, 7f);
            Assert.Equal(10.0, g.TotalMass() + tally.OffGridKg, 2);
        }
    }
}
