using SnowSim.Core.Data;
using SnowSim.Core.Sim;
using Xunit;

namespace SnowSim.Core.Tests.Sim
{
    public class GameClockTests
    {
        [Fact]
        public void TimeScale_IsTenGameSecondsPerRealSecond() =>
            Assert.Equal(10f, TimeScale.GameSecondsPerRealSecond);

        [Fact]
        public void SixRealMinutes_IsOneStormHour()
        {
            var c = new GameClock();
            for (int f = 0; f < 360 * 60; f++) c.Tick(1f / 60f);
            Assert.Equal(1f, c.StormHours, 3);
        }

        [Fact]
        public void Tick_ReturnsScaledGameDt()
        {
            var c = new GameClock();
            Assert.Equal(0.5f, c.Tick(0.05f), 5);
            Assert.Equal(0.5, c.GameSeconds, 5);
        }

        [Fact]
        public void Pause_StopsTime()
        {
            var c = new GameClock { Paused = true };
            Assert.Equal(0f, c.Tick(0.05f));
            Assert.Equal(0.0, c.GameSeconds);
            Assert.True(float.IsPositiveInfinity(c.RealSecondsFor(60f)));
        }

        [Fact]
        public void FastForward_MultipliesScale_AndIsClamped()
        {
            var c = new GameClock { FastForward = 6f };
            Assert.Equal(6f, c.Tick(0.1f), 4);
            c.FastForward = 1000f;
            Assert.Equal(60f, c.FastForward);
            c.FastForward = 0f;
            Assert.Equal(1f, c.FastForward);
        }

        [Fact]
        public void Hitch_IsClampedToMaxRealDt()
        {
            var c = new GameClock();
            Assert.Equal(TimeScale.MaxRealDt * 10f, c.Tick(3f), 4);
            Assert.Equal(0f, c.Tick(-1f));
        }

        [Fact]
        public void StartHours_SetsTheClock()
        {
            var c = new GameClock(2.5f);
            Assert.Equal(2.5f, c.StormHours, 5);
            Assert.Equal(6f, c.RealSecondsFor(60f), 4);
        }

        [Fact]
        public void StepScale_WalksTheDebugLadder_AndStopsAtTheEnds()
        {
            var c = new GameClock();
            Assert.Equal(30f, c.StepScale(+1));
            Assert.Equal(10f, c.StepScale(-1));
            Assert.Equal(5f, c.StepScale(-1));
            for (int k = 0; k < 20; k++) c.StepScale(-1);
            Assert.Equal(1f, c.Scale);
            for (int k = 0; k < 20; k++) c.StepScale(+1);
            Assert.Equal(600f, c.Scale);
            c.Scale = 45f; // off the ladder
            Assert.Equal(30f, c.StepScale(-1));
            c.Scale = 45f;
            Assert.Equal(60f, c.StepScale(+1));
        }
    }
}
