using System;
using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Tests.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.Sim
{
    public class StormScheduleTests
    {
        internal static Storm TestStorm() => new Storm
        {
            Id = 3, Type = StormType.Moderate, DurationH = 8f, TotalSweMm = 18f,
            TempStartC = -7f, TempEndC = 1f, WindSpeed = 7f, WindToward = 1.1f,
        };

        [Fact]
        public void RealtimeFrames_DeliverTheStormsWholeSnowfall()
        {
            var storm = TestStorm();
            var s = new StormSchedule(storm, StormCadence.Realtime);
            double swe = 0;
            while (s.Hours < storm.DurationH + 0.5f)
            {
                var f = s.Advance(1f / 60f * TimeScale.GameSecondsPerRealSecond);
                if (f.SnowfallDue) swe += f.PrecipRate * f.SnowfallDt;
            }
            Assert.Equal(storm.TotalSweMm, swe, 1);
        }

        [Fact]
        public void Cadence_GatesSettleAndDrift_AndDriftSubStepsStayUnder300s()
        {
            var s = new StormSchedule(TestStorm(), StormCadence.Realtime);
            int settles = 0, drifts = 0, frames = 0;
            while (s.Hours < 1f)
            {
                var f = s.Advance(0.5f);
                frames++;
                Assert.Equal(1, f.SlumpPasses);
                if (f.SettleDue) { settles++; Assert.InRange(f.SettleDt, 60f, 60.6f); }
                if (f.DriftSubSteps > 0) { drifts++; Assert.InRange(f.DriftDt, 10f, 10.6f); }
            }
            Assert.InRange(settles, 59, 60);
            Assert.InRange(drifts, 359, 360);
            var big = new StormSchedule(TestStorm(), StormCadence.Realtime).Advance(1000f);
            Assert.Equal(4, big.DriftSubSteps);
            Assert.Equal(250f, big.DriftDt, 3);
        }

        [Fact]
        public void PlowPasses_ComeDueOnceEach_AtStormPlowTimes()
        {
            var storm = TestStorm();
            var s = new StormSchedule(storm, StormCadence.Realtime);
            int passes = 0;
            while (s.Hours < storm.DurationH + 2f)
            {
                var f = s.Advance(6f);
                for (int k = 0; k < f.PlowPasses; k++)
                    Assert.True(storm.PlowTimes()[passes++] <= f.EndHours);
            }
            Assert.Equal(storm.PlowTimes().Count, passes);
            Assert.True(passes >= 2);
        }

        [Fact]
        public void Frame_WeatherIsTheStormsAtTheFrameStart()
        {
            var storm = TestStorm();
            var s = new StormSchedule(storm, StormCadence.Realtime, startHours: 2f);
            var f = s.Advance(36f);
            Assert.Equal(storm.TempAt(2f), f.AirTempC);
            Assert.Equal(storm.WindAt(2f).x, f.Wind.x);
            Assert.Equal(M.Min(f.AirTempC, 0f), f.SnowTempC);
            Assert.Equal(2.01f, f.EndHours, 4);
        }

        [Fact]
        public void StormRunner_OnTheSchedule_IsBitIdenticalToTheC1Loop()
        {
            var storm = TestStorm();
            var a = KernelBitIdentityTests.SeededYard(7UL);
            var b = KernelBitIdentityTests.SeededYard(7UL);
            var runner = new StormRunner(b, storm);
            var plow = storm.PlowTimes();
            int next = 0;
            float hours = 0f;
            while (hours < storm.DurationH + 2f - 1e-4f)
            {
                float dtH = M.Min(0.25f, storm.DurationH + 2f - hours), dt = dtH * 3600f;
                float t = storm.TempAt(hours);
                Float2 wind = storm.WindAt(hours);
                FrozenC1Steps.Snowfall(a, storm.PrecipRate(hours + 0.5f * dtH) / 3600f, t, Float2.Length(wind), dt);
                FrozenC1Steps.SettleAndMelt(a, t, dt);
                int sub = (int)Math.Ceiling(dt / 300f);
                for (int k = 0; k < sub; k++) FrozenC1Steps.Drift(a, wind, M.Min(t, 0f), dt / sub);
                FrozenC1Steps.Slump(a, M.Min(t, 0f), 2);
                hours += dtH;
                while (next < plow.Count && plow[next] <= hours) { PlowPass.Apply(a); next++; }
                runner.Advance(dtH);
            }
            Assert.Equal(next, runner.PlowPasses);
            KernelBitIdentityTests.AssertBitIdentical(a.Swe, b.Swe, "Swe");
            KernelBitIdentityTests.AssertBitIdentical(a.Depth, b.Depth, "Depth");
        }
    }
}
