using System.Linq;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;
using Xunit;

namespace SnowSim.Core.Tests.Weather
{
    public class WeatherTests
    {
        private static Storm Make(StormType t, ulong seed = 1)
        {
            var rng = new Rng(seed);
            return StormGenerator.Make(1, t, 10, ref rng);
        }

        [Fact]
        public void PrecipCurve_IntegratesToTotal()
        {
            var s = Make(StormType.Heavy);
            float sum = 0f, dt = 0.01f;
            for (float t = 0f; t < s.DurationH; t += dt) sum += s.PrecipRate(t) * dt;
            Assert.InRange(sum, s.TotalSweMm * 0.98f, s.TotalSweMm * 1.02f);
            Assert.Equal(s.TotalSweMm, s.SweBy(s.DurationH + 1f), 3);
            Assert.InRange(s.SweBy(0.5f * s.DurationH), 0.3f * s.TotalSweMm, 0.8f * s.TotalSweMm);
        }

        [Theory]
        [InlineData(StormType.Flurries, 0.5f, 6f)]
        [InlineData(StormType.Light, 2f, 12f)]
        [InlineData(StormType.Moderate, 6f, 25f)]
        [InlineData(StormType.Heavy, 14f, 50f)]
        [InlineData(StormType.Blizzard, 12f, 60f)]
        [InlineData(StormType.WetHeavy, 10f, 32f)]
        public void StormDepths_MatchTheirNames(StormType t, float loCm, float hiCm)
        {
            for (ulong seed = 0; seed < 30; seed++) Assert.InRange(Make(t, seed).TotalDepthM * 100f, loCm, hiCm);
        }

        [Fact]
        public void Blizzard_IsWindy_WetHeavy_IsNearFreezing()
        {
            Assert.True(Make(StormType.Blizzard).WindSpeed >= 12f);
            var wet = Make(StormType.WetHeavy);
            Assert.InRange(wet.TempStartC, -1.5f, 1f);
        }

        [Fact]
        public void Season_IsDeterministic_AndSnowbeltSized()
        {
            var a = Season.Generate(42, 1);
            var b = Season.Generate(42, 1);
            Assert.Equal(a.Storms.Count, b.Storms.Count);
            Assert.Equal(a.TotalSweMm, b.TotalSweMm, 3);
            for (int y = 1; y <= 6; y++)
            {
                var s = Season.Generate(42, y);
                Assert.InRange(s.Storms.Count, 14, 40);
                Assert.InRange(s.TotalDepthCm, 100f, 500f);
                Assert.True(s.Storms.Zip(s.Storms.Skip(1), (p, q) => q.StartDay > p.StartDay).All(x => x));
            }
            Assert.True(Season.BaselineHighC(68) < Season.BaselineHighC(2));
        }

        [Fact]
        public void Forecast_SharpensAsTheStormNears()
        {
            var s = Make(StormType.Heavy, 9);
            float errFar = 0f, errNear = 0f;
            for (ulong seed = 0; seed < 200; seed++)
            {
                errFar += M.Abs(Forecast.For(s, 72f, seed).ExpectedCm / (s.TotalDepthM * 100f) - 1f);
                errNear += M.Abs(Forecast.For(s, 6f, seed).ExpectedCm / (s.TotalDepthM * 100f) - 1f);
            }
            Assert.True(errNear < 0.5f * errFar);
            var f = Forecast.For(s, 24f, 3);
            Assert.True(f.LowCm < f.ExpectedCm && f.ExpectedCm < f.HighCm);
        }

        [Fact]
        public void Plow_ComesOnceFiveCmIsDown_ThenEveryFewHours()
        {
            var heavy = Make(StormType.Heavy, 4);
            var times = heavy.PlowTimes();
            Assert.True(times.Count >= 3);
            Assert.True(times[0] > 0f);
            Assert.Equal(heavy.DurationH + 1.5f, times.Last(), 3);
            var rng = new Rng(1);
            var tiny = StormGenerator.Make(2, StormType.Flurries, 0, ref rng);
            tiny.TotalSweMm = 1f;
            Assert.Empty(tiny.PlowTimes());
        }
    }
}
