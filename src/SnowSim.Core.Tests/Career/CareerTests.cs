using System.Linq;
using SnowSim.Core.Career;
using SnowSim.Core.Data;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.Career
{
    public class CareerTests
    {
        [Fact]
        public void NewGame_KidWithABlower()
        {
            var co = NewGame.Create(10);
            Assert.Equal(0, co.Tier);
            Assert.Single(co.Fleet);
            Assert.Equal("westinghouse-wsnow18d", co.Fleet[0].SpecId);
            Assert.Equal(3, co.ActiveClientCount);
            Assert.All(co.Clients, c => Assert.Equal(co.City.Districts[0].Name, c.District));
            Assert.InRange(co.Cash, 250f, NewGame.StartingCash);
            Assert.Equal(4, co.Market.Rank(co.ActiveClientCount, co.Rep.Rating));
            int served = co.City.Districts.SelectMany(d => d.Lots).Count(l => l.Incumbent >= 0);
            Assert.InRange(served, (int)(0.4f * co.City.LotCount), (int)(0.7f * co.City.LotCount));
        }

        [Fact]
        public void Shop_TierLocks_Upgrades_Service_Resale_Vehicles()
        {
            var co = NewGame.Create(10);
            co.Cash = 50000f;
            Assert.Null(co.BuyMachine(MachineCatalog.Ariens920036));          // tier 1 machine
            co.Tier = 1;
            var m = co.BuyMachine(MachineCatalog.Ariens920036)!;
            Assert.NotNull(m);
            float before = co.Cash;
            Assert.True(co.BuyUpgrade(m, UpgradeTrack.Engine));
            Assert.Equal(1, m.Upgrades.Engine);
            Assert.True(co.Cash < before);
            m.HoursSinceService = 60f;
            Assert.True(co.ServiceMachine(m));
            Assert.Equal(0f, m.HoursSinceService, 3);
            Assert.False(co.BuyVehicle(Vehicles.UtilityTrailer));        // trailer needs a truck
            Assert.True(co.BuyVehicle(Vehicles.Pickup));
            Assert.True(co.BuyVehicle(Vehicles.UtilityTrailer));
            float resale = co.SellMachine(m);
            Assert.InRange(resale, 0.6f * MachineCatalog.Ariens920036.Price, MachineCatalog.Ariens920036.Price);
        }

        [Fact]
        public void Transport_WalkOnYourStreet_TruckForTheRest()
        {
            var co = NewGame.Create(10);
            var home = co.City.Districts[0];
            var far = co.City.Districts.First(d => d.DistanceKm > 1f && d.Kind == DistrictKind.Suburban);
            float walk = Transport.Minutes(home, home.Lots[0], home, home.Lots[3], Vehicles.None, false, false);
            Assert.InRange(walk, 0.3f, 3f);
            Assert.True(float.IsInfinity(Transport.FromYard(far, Vehicles.None, false, false)));
            Assert.InRange(Transport.FromYard(far, Vehicles.Pickup | Vehicles.UtilityTrailer, false, false), 8f, 25f);
            Assert.True(float.IsInfinity(Transport.FromYard(far, Vehicles.Pickup | Vehicles.UtilityTrailer, true, true)));
            Assert.InRange(Transport.FromYard(far, Vehicles.None, false, true, roadVehicle: true), 5f, 15f); // the MB4 drives itself
        }

        [Fact]
        public void Tiers_RiseWithClientsAndReputation_NeverFall()
        {
            var co = NewGame.Create(10);
            var rng = new Rng(1);
            for (int i = 0; i < 3; i++)
                co.Clients.Add(new Client { Id = co.NextClientId(), Active = true });
            co.Rep.Rating = 4.1f;
            Assert.True(Tiers.Evaluate(co));
            Assert.Equal(1, co.Tier);
            for (int i = 0; i < 12; i++) co.Clients.Add(new Client { Id = co.NextClientId(), Active = true });
            co.Rep.Rating = 4.3f;
            Tiers.Evaluate(co);
            Assert.Equal(1, co.Tier); // Route Operator needs a truck
            co.Vehicles = Vehicles.Pickup;
            Tiers.Evaluate(co);
            Assert.Equal(2, co.Tier);
            co.Rep.Rating = 3f;
            Tiers.Evaluate(co);
            Assert.Equal(2, co.Tier);
        }

        [Fact]
        public void Calendar_InsuranceMonthly_SeasonalPaysInQuarters()
        {
            var co = NewGame.Create(10);
            co.Clients.Add(new Client { Id = 99, Contract = ContractType.Seasonal, SeasonalPrice = 800f, Active = true });
            float cash = co.Cash;
            Calendar.AdvanceTo(co, 50); // crosses Dec 1 and Jan 1
            float expected = cash + 2f * (200f - co.MonthlyInsurance());
            Assert.Equal(expected, co.Cash, 0);
        }

        [Fact]
        public void Poaching_IsHarderThanSigningTheUnserved()
        {
            var co = NewGame.Create(10);
            var free = co.City.Districts[0].Lots.First(l => l.Incumbent < 0 && !co.ClientLots().Contains(l.Id));
            var held = co.City.Districts[0].Lots.First(l => l.Incumbent >= 0);
            Assert.True(Leads.AcceptChance(co, held, 50f, 50f) < 0.6f * Leads.AcceptChance(co, free, 50f, 50f));
        }

        [Fact]
        public void Bidding_NeedsTheFleet_AndPriceMatters()
        {
            var co = NewGame.Create(10);
            var rng = new Rng(3);
            Assert.Empty(Bidding.Requests(co, ref rng));
            co.Tier = 3;
            var req = Bidding.Requests(co, ref rng).First();
            Assert.False(Bidding.Capable(co, req));
            co.Cash = 100000f;
            co.BuyMachine(MachineCatalog.HondaHsm1336i);
            co.BuyMachine(MachineCatalog.Toro38844);
            co.Hire(ref rng);
            Assert.True(Bidding.FleetRate(co) > Productivity.AreaPerMinute(MachineCatalog.HondaHsm1336i.Let(), 0.25f, 180f));
            Assert.True(Bidding.WinChance(req.RivalBest * 0.9f, req, 4.5f) > Bidding.WinChance(req.RivalBest * 1.1f, req, 4.5f) + 0.3f);
        }

        [Fact]
        public void Crew_ResolvesARoute_FitTrapShows()
        {
            var co = NewGame.Create(10);
            co.Tier = 5; co.Cash = 1e6f; co.Vehicles = Vehicles.Pickup | Vehicles.UtilityTrailer | Vehicles.EquipmentTrailer;
            var rng = new Rng(4);
            var tractor = co.BuyMachine(MachineCatalog.Mammoth36)!;
            foreach (var c in co.Clients) c.Package = ServicePackage.DrivewayAndWalks;
            var stormRng = new Rng(9);
            var storm = StormGenerator.Make(1, StormType.Moderate, 10, ref stormRng);
            var jobs = Jobs.For(storm, co.Clients);
            var e = new Employee { Skill = 0.9f };
            var res = CrewSim.Resolve(co, e, tractor, jobs, storm, ref rng);
            Assert.Equal(jobs.Count, res.Count);
            Assert.All(res, r => Assert.True(r.Measure.UnreachableFraction > 0.1f)); // a tractor can't do walks
            var blower = co.Fleet[0];
            res = CrewSim.Resolve(co, e, blower, jobs, storm, ref rng);
            Assert.All(res, r => Assert.Equal(0f, r.Measure.UnreachableFraction, 3));
        }
    }

    internal static class SpecExt
    {
        public static MachineStats Let(this MachineSpec s) => SpecResolver.Resolve(s, default, 0f);
    }
}
