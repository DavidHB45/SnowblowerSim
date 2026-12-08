using System.Linq;
using SnowSim.Core.Maths;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.World
{
    public class CityGeneratorTests
    {
        [Fact]
        public void SameSeed_SameCity_DifferentSeed_DifferentCity()
        {
            var a = CityGenerator.Generate(1234);
            var b = CityGenerator.Generate(1234);
            var c = CityGenerator.Generate(999);
            Assert.Equal(a.LotCount, b.LotCount);
            var fa = a.Districts[0].Features; var fb = b.Districts[0].Features;
            Assert.Equal(fa.Count, fb.Count);
            for (int i = 0; i < fa.Count; i++) Assert.Equal(fa[i].Rect.Center.x, fb[i].Rect.Center.x, 4);
            Assert.NotEqual(a.Districts[0].Lots[0].Address + a.Districts[0].Lots[0].DrivewayWidth,
                            c.Districts[0].Lots[0].Address + c.Districts[0].Lots[0].DrivewayWidth);
        }

        [Fact]
        public void City_HasEveryDistrictKind_UniqueLotIds_OrderedRoughlyByDistance()
        {
            var city = CityGenerator.Generate(7);
            foreach (DistrictKind k in new[] { DistrictKind.Suburban, DistrictKind.Hillside, DistrictKind.Downtown, DistrictKind.Commercial })
                Assert.Contains(k, city.Districts.Select(d => d.Kind));
            var ids = city.Districts.SelectMany(d => d.Lots).Select(l => l.Id).ToList();
            Assert.Equal(ids.Count, ids.Distinct().Count());
            Assert.True(city.LotCount > 80);
            Assert.Equal(0.3f, city.Districts[0].DistanceKm, 2);
        }

        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        public void ResidentialLots_AreSane(ulong seed)
        {
            var city = CityGenerator.Generate(seed);
            foreach (var d in city.Districts.Where(d => d.Kind == DistrictKind.Suburban || d.Kind == DistrictKind.Hillside))
            foreach (var lot in d.Lots)
            {
                Assert.InRange(lot.DrivewayWidth, 2.8f, 6.5f);
                Assert.InRange(lot.WalkWidth, 0.9f, 1.3f);
                Assert.True(lot.DrivewayLength > 5f, $"{lot.Address} driveway {lot.DrivewayLength}");
                var drive = d.Features.Single(f => f.LotId == lot.Id && f.Kind == FeatureKind.Driveway);
                var house = d.Features.Single(f => f.LotId == lot.Id && f.Kind == FeatureKind.House);
                Assert.True(drive.Rect.MinX >= lot.Bounds.MinX - 0.01f && drive.Rect.MaxX <= lot.Bounds.MaxX + 0.01f);
                Assert.False(house.Rect.Contains(drive.Rect.Center));
                Assert.Equal(lot.StreetSide > 0, house.Rect.Center.y > 0f);
                if (d.Kind == DistrictKind.Hillside) Assert.InRange(lot.DrivewayGrade, 0.05f, 0.15f);
            }
        }

        [Fact]
        public void Downtown_AndCommercial_HaveSnowStorage()
        {
            var city = CityGenerator.Generate(5);
            var town = city.Districts.First(d => d.Kind == DistrictKind.Downtown);
            Assert.All(town.Lots, l => Assert.Equal(LotKind.Storefront, l.Kind));
            Assert.Contains(FeatureKind.SnowStorage, town.Features.Select(f => f.Kind));
            var mall = city.Districts.First(d => d.Kind == DistrictKind.Commercial);
            Assert.Single(mall.Lots);
            Assert.True(mall.Features.Single(f => f.Kind == FeatureKind.ParkingLot).Rect.Area > 1500f);
            var airport = city.Districts.Single(d => d.Kind == DistrictKind.Airport);
            Assert.True(airport.Features.Single(f => f.Kind == FeatureKind.ParkingLot).Rect.Area > 12000f);
            Assert.DoesNotContain(FeatureKind.ParkingIsland, airport.Features.Select(f => f.Kind));
        }
    }
}
