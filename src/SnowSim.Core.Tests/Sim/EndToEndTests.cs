using System.Linq;
using SnowSim.Core.Data;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.Sim
{
    /// <summary>
    /// The whole chain on a real generated lot: storm → drifting and the city plow → a bot
    /// clears the driveway with the starter blower → the job is measured and graded.
    /// </summary>
    public class EndToEndTests
    {
        public static (SnowGrid g, byte[] zones, Lot lot, OrientedRect area, StormRunner run) Prepare(ulong seed, StormType type)
        {
            var city = CityGenerator.Generate(seed);
            var d = city.Districts[0];
            var lot = d.Lots.First(l => !l.HasCar && l.DrivewaySurface != SurfaceType.Gravel && l.StreetSide > 0);
            var g = Rasterizer.Rasterize(d, Rasterizer.JobWindow(d, lot));
            var zones = ZoneMap.Build(g, lot.Id, ServicePackage.Driveway);
            var drive = d.Features.Single(f => f.LotId == lot.Id && f.Kind == FeatureKind.Driveway).Rect;
            var apron = d.Features.Single(f => f.LotId == lot.Id && f.Kind == FeatureKind.Apron).Rect;
            var area = OrientedRect.FromMinMax(drive.MinX, apron.MinY, drive.MaxX, drive.MaxY);
            var rng = new Rng(seed);
            var storm = StormGenerator.Make(1, type, 10, ref rng);
            storm.StartClock = 22f;
            var run = new StormRunner(g, storm);
            run.RunTo(storm.DurationH + 2f);
            return (g, zones, lot, area, run);
        }

        [Fact]
        public void ModerateStorm_StarterBlower_GoodJob()
        {
            var (g, zones, lot, area, run) = Prepare(21, StormType.Moderate);
            Assert.True(run.PlowPasses >= 1);
            int windrow = 0;
            for (int i = 0; i < g.Count; i++)
                if (g.Feature[i] == (byte)FeatureKind.Apron && g.Lot[i] == lot.Id && g.Density(i) > 300f) windrow++;
            Assert.True(windrow > 20, "the plow left a ridge across the apron");

            var rig = new MachineRig(MachineCatalog.Toro38475, default, 0f, default, 5);
            rig.Tally.Zones = zones;
            double before = g.TotalMass();
            float seconds = BotOperator.ClearRect(g, zones, rig, area, 0.05f, 3600f, null, run.ConditionsNow);
            double after = g.TotalMass() + rig.State.HousingKg + rig.Tally.OffGridKg;
            Assert.InRange(after, before * 0.99, before * 1.01);

            var m = JobMeasure.From(g, zones, lot.Id, rig.Tally);
            var client = new Client { Package = ServicePackage.Driveway, PricePerPush = 50f, Pickiness = 0.5f };
            var rng = new Rng(1);
            var grade = Grading.Grade(m, client, run.Storm.TotalDepthM * 100f, ref rng);
            Assert.True(m.Coverage >= 0.9f, $"coverage {m.Coverage}");
            Assert.True(m.StreetKg < 50f, $"street {m.StreetKg}");
            Assert.True(m.NeighborKg < Grading.StrayAllowance(m, 30f), $"neighbor {m.NeighborKg} of {m.ThrownKg}");
            Assert.Equal(0, rig.Stalls);
            Assert.True(grade.Stars >= 4f, $"stars {grade.Stars} cov {m.Coverage} apron {m.ApronFraction} slick {m.SlickFraction}");
            Assert.InRange(seconds / 60f, 2f, 25f);
        }
    }
}
