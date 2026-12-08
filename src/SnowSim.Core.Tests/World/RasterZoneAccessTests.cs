using System.Linq;
using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.World
{
    public class RasterZoneAccessTests
    {
        private static (District d, Lot lot, SnowGrid g) Job(ulong seed, int district = 0, int lotIndex = 2)
        {
            var city = CityGenerator.Generate(seed);
            var d = city.Districts[district];
            var lot = d.Lots[lotIndex];
            return (d, lot, Rasterizer.Rasterize(d, Rasterizer.JobWindow(d, lot)));
        }

        [Fact]
        public void JobWindow_ContainsDrivewayStreetAndNeighbors()
        {
            var (d, lot, g) = Job(11);
            float drive = Rasterizer.Area(g, lot.Id, FeatureKind.Driveway) + Rasterizer.Area(g, lot.Id, FeatureKind.Car);
            Assert.InRange(drive, 0.85f * lot.DrivewayWidth * (lot.DrivewayLength - 3.3f), 1.15f * lot.DrivewayWidth * lot.DrivewayLength);
            Assert.Contains((byte)FeatureKind.Street, g.Feature);
            Assert.True(g.Lot.Any(l => l != 0 && l != lot.Id), "neighbor strip");
            Assert.Contains((byte)1, g.Solid);
        }

        [Fact]
        public void Zones_PackageDecidesWhatMustBeCleared()
        {
            var (d, lot, g) = Job(11);
            int drv = ZoneMap.Count(ZoneMap.Build(g, lot.Id, ServicePackage.Driveway), ZoneClass.MustClear);
            int walks = ZoneMap.Count(ZoneMap.Build(g, lot.Id, ServicePackage.DrivewayAndWalks), ZoneClass.MustClear);
            int full = ZoneMap.Count(ZoneMap.Build(g, lot.Id, ServicePackage.Full), ZoneClass.MustClear);
            Assert.True(drv > 0 && walks > drv && full > walks, $"{drv} {walks} {full}");
            Assert.Equal(ZoneClass.NoThrow, ZoneMap.Classify(FeatureKind.Street, false, ServicePackage.Full));
            Assert.Equal(ZoneClass.NoThrow, ZoneMap.Classify(FeatureKind.Driveway, false, ServicePackage.Full));
            Assert.Equal(ZoneClass.NoThrow, ZoneMap.Classify(FeatureKind.Sidewalk, true, ServicePackage.Driveway));
            Assert.Equal(ZoneClass.ThrowOk, ZoneMap.Classify(FeatureKind.Lawn, true, ServicePackage.Driveway));
            Assert.Equal(ZoneClass.ThrowAvoid, ZoneMap.Classify(FeatureKind.Shrub, true, ServicePackage.Full));
        }

        [Fact]
        public void SouthSideLots_MirrorToTheStreet()
        {
            var city = CityGenerator.Generate(3);
            var d = city.Districts[0];
            var south = d.Lots.First(l => l.StreetSide < 0);
            var apron = d.Features.Single(f => f.LotId == south.Id && f.Kind == FeatureKind.Apron);
            Assert.Equal(-StreetStyle.Suburban.StreetHalfWidth, apron.Rect.MaxY, 2);
            Assert.Equal(0f, apron.HeightAt(new Float2(apron.Rect.Center.x, apron.Rect.MaxY)), 2); // street level at the curb
        }

        [Fact]
        public void Hillside_DrivewayClimbs()
        {
            var city = CityGenerator.Generate(4);
            int hill = city.Districts.FindIndex(x => x.Kind == DistrictKind.Hillside);
            var (d, lot, g) = Job(4, hill, 1);
            var drive = d.Features.Single(f => f.LotId == lot.Id && f.Kind == FeatureKind.Driveway);
            float near = drive.HeightAt(new Float2(drive.Rect.Center.x, lot.StreetSide > 0 ? drive.Rect.MinY : drive.Rect.MaxY));
            float far = drive.HeightAt(new Float2(drive.Rect.Center.x, lot.StreetSide > 0 ? drive.Rect.MaxY : drive.Rect.MinY));
            Assert.True(far - near > 0.04f * 2f * drive.Rect.Half.y, $"{near} → {far}");
        }

        [Fact]
        public void Access_FitTrap()
        {
            var lot = new Lot { Kind = LotKind.Residential, WalkWidth = 1.0f, HasSidePath = true, GateWidth = 0.85f, DrivewayWidth = 3f, DrivewaySurface = SurfaceType.Gravel };
            var small = Access.Check(lot, MachineCatalog.Toro38475, false);
            Assert.True(small.Walks && small.SidePath && small.ThrowsStones);
            var two = Access.Check(lot, MachineCatalog.HondaHss1332, true); // 0.88 m: too wide for an 0.85 m gate
            Assert.True(two.Walks && !two.SidePath && !two.ThrowsStones);
            var tractor = Access.Check(lot, MachineCatalog.Mammoth36, true);
            Assert.True(tractor.Driveway && !tractor.Walks);
            Assert.False(tractor.CanDoAll(ServicePackage.DrivewayAndWalks));
            Assert.True(tractor.CanDoAll(ServicePackage.Driveway));
        }

        [Fact]
        public void Plow_LeavesWindrowInTheApron_AndConservesMass()
        {
            var (d, lot, g) = Job(11);
            g.FillUniform(0.15f, 120f);
            double before = g.TotalMass();
            float moved = PlowPass.Apply(g);
            Assert.True(moved > 0f);
            Assert.Equal(before, g.TotalMass(), 0);
            int apronCells = 0, deep = 0;
            for (int i = 0; i < g.Count; i++)
            {
                if (g.Feature[i] != (byte)FeatureKind.Apron || g.Lot[i] != lot.Id) continue;
                apronCells++;
                if (g.Depth[i] > 0.15f && g.Density(i) > 200f) deep++;
            }
            Assert.True(deep > apronCells / 4, $"{deep}/{apronCells}");
            for (int i = 0; i < g.Count; i++)
                if (g.Feature[i] == (byte)FeatureKind.Street && g.Depth[i] > 0.012f)
                    Assert.True(g.Density(i) > 300f, $"street cell depth {g.Depth[i]} density {g.Density(i)}"); // only the ridge stays on the road
        }
    }
}
