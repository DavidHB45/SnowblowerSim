using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using Xunit;

namespace SnowSim.Core.Tests.Snow
{
    public class GridToolsTests
    {
        [Fact]
        public void Raycast_HitsTheSnowSurface()
        {
            var g = new SnowGrid(100, 100, 0.1f, new Float2(-5f, -5f));
            g.FillUniform(0.2f, 100f);
            var dir = new Float3(0.6f, -0.8f, 0f);
            Assert.True(GridRaycast.Raycast(g, new Float3(-2f, 3f, 1f), dir, 20f, out var hit));
            Assert.Equal(0.2f, hit.y, 2);
            Assert.Equal(-2f + 0.6f * (2.8f / 0.8f), hit.x, 1);
            Assert.Equal(1f, hit.z, 3);
        }

        [Fact]
        public void Raycast_MissesOffTheGrid_AndUpward()
        {
            var g = new SnowGrid(20, 20);
            Assert.False(GridRaycast.Raycast(g, new Float3(1f, 2f, 1f), new Float3(0f, 1f, 0f), 10f, out _));
            Assert.False(GridRaycast.Raycast(g, new Float3(-5f, 2f, -5f), new Float3(-0.6f, -0.8f, 0f), 10f, out _));
        }

        [Fact]
        public void DropColumn_AddsAOneMetreDisc_AndReportsItsMass()
        {
            var g = new SnowGrid(41, 41);
            g.Solid[g.Index(20, 21)] = 1;
            double kg = SnowPiles.DropColumn(g, g.CellCenter(20, 20), 1f, 0.5f, 300f);
            Assert.Equal(1f, g.Depth[g.Index(20, 20)], 4);
            Assert.Equal(0f, g.Depth[g.Index(20, 21)]);
            Assert.Equal(0f, g.Depth[g.Index(20, 26)]);
            Assert.Equal(kg, g.TotalMass(), 3);
            Assert.InRange(kg, 0.7 * 300 * 3.14159 * 0.25, 1.3 * 300 * 3.14159 * 0.25);
        }
    }
}
