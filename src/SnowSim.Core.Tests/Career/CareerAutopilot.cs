using System.Collections.Generic;
using System.Linq;
using SnowSim.Core.Career;
using SnowSim.Core.Data;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;

namespace SnowSim.Core.Tests.Career
{
    /// <summary>
    /// A sensible player for the economy audit: does every job, takes leads at the going rate,
    /// buys the next machine when it can afford it, gets a truck, hires, bids. Not optimal —
    /// a check that the career is winnable and paced, not a strategy guide.
    /// </summary>
    public sealed class CareerAutopilot
    {
        public readonly Company Co;
        private Rng _rng;
        private readonly Employee _owner = new Employee { Id = 0, Name = "Owner", Skill = 0.8f };
        public readonly List<string> Log = new List<string>();

        public CareerAutopilot(ulong seed) { Co = NewGame.Create(seed); _rng = new Rng(seed + 5); }

        public void PlaySeason()
        {
            var season = Season.Generate(Co.City.Seed, Co.SeasonYear);
            if (Co.Tier >= 3) Bid();
            int n = 0;
            foreach (var storm in season.Storms)
            {
                Shop();
                PlayStorm(storm);
                if (++n % 4 == 0 && Co.Cash > 1500f) Flyers();
            }
            Log.Add($"Y{Co.SeasonYear} tier {Co.Tier} clients {Co.ActiveClientCount} rep {Co.Rep.Rating:F2} cash {Co.Cash:F0} fleet {string.Join(",", Co.Fleet.Select(f => f.SpecId))} crew {Co.Crew.Count}");
            Calendar.SeasonEnd(Co, ref _rng);
        }

        private void PlayStorm(Storm storm)
        {
            var report = new StormReport();
            var jobs = Jobs.For(storm, Co.Clients);
            var workers = new List<(Employee e, OwnedMachine m)> { (_owner, BestWalkBehind()) };
            var spare = Co.Fleet.Where(m => m != workers[0].m).OrderByDescending(m => m.Spec.Price).ToList();
            foreach (var e in Co.Crew)
            {
                var m = Co.FindMachine(e.MachineUid) ?? spare.FirstOrDefault();
                if (m == null) continue;
                spare.Remove(m);
                e.MachineUid = m.Uid;
                workers.Add((e, m));
            }
            // Commercial lots go to whoever has the biggest machine.
            var ordered = jobs.OrderBy(j => j.Client.Contract == ContractType.Commercial ? 0 : 1).ThenBy(j => j.Client.District).ThenBy(j => j.DeadlineH).ToList();
            int per = (int)System.Math.Ceiling(ordered.Count / (float)workers.Count);
            float crewHours = 0f;
            for (int w = 0; w < workers.Count; w++)
            {
                var route = ordered.Skip(w * per).Take(per).ToList();
                var (e, m) = workers[w];
                var results = CrewSim.Resolve(Co, e, m, route, storm, ref _rng);
                foreach (var r in results)
                {
                    float fuel = r.MachineHours * m.Stats.PowerW * 0.6f * m.Spec.Bsfc / 1000f / 0.74f;
                    Settlement.SettleJob(Co, r.Job, r.Measure, r.FinishedH, m, r.MachineHours, fuel, report, ref _rng);
                }
                foreach (var j in route.Where(j => j.State == JobState.Pending)) Settlement.MissJob(Co, j, report, ref _rng);
                if (e != _owner && results.Count > 0) crewHours = M.Max(crewHours, results.Last().FinishedH - (storm.DurationH - 1f));
            }
            Settlement.CloseStorm(Co, storm, crewHours, report, ref _rng);
            foreach (var lead in report.NewLeads) Leads.Offer(Co, lead, lead.MarketPrice, ref _rng);
        }

        private OwnedMachine BestWalkBehind() =>
            Co.Fleet.Where(m => !m.Spec.RideOn).OrderByDescending(m => m.Spec.Price).First();

        private void Shop()
        {
            foreach (var m in Co.Fleet.ToList()) if (m.ServiceDue) Co.ServiceMachine(m);
            int clients = Co.ActiveClientCount;
            if (Co.Tier >= 2 && (Co.Vehicles & Vehicles.Pickup) == 0 && Co.Cash > 19500f) { Co.BuyVehicle(Vehicles.Pickup); Co.BuyVehicle(Vehicles.UtilityTrailer); }
            if (Co.Tier >= 1 && (Co.Vehicles & Vehicles.Pickup) == 0 && clients >= 12 && Co.Cash > 20800f) { Co.BuyVehicle(Vehicles.Pickup); Co.BuyVehicle(Vehicles.UtilityTrailer); }
            var best = BestWalkBehind().Spec;
            foreach (var next in MachineCatalog.All.Where(s => !s.RideOn && s.Price > best.Price && s.UnlockTier <= Co.Tier).OrderByDescending(s => s.Price))
                if (Co.Cash > next.Price + 1500f) { Co.BuyMachine(next); break; }
            if (Co.Tier >= 3 && clients > 18 * (1 + Co.Crew.Count) && Co.Cash > 3000f)
            {
                var e = Co.Hire(ref _rng);
                if (e != null && Co.Fleet.Count < Co.Crew.Count + 1) Co.BuyMachine(MachineCatalog.Ariens920036);
            }
            var owner = BestWalkBehind();
            if (Co.Cash > 4000f) Co.BuyUpgrade(owner, UpgradeTrack.Engine);
        }

        private void Flyers()
        {
            var open = Co.City.Districts.Where(d => Tiers.DistrictTier(d) <= Co.Tier && d.Kind != SnowSim.Core.World.DistrictKind.Commercial).ToList();
            var d = open[_rng.Range(0, open.Count)];
            foreach (var lead in Leads.Flyers(Co, d, ref _rng)) Leads.Offer(Co, lead, lead.MarketPrice, ref _rng);
        }

        private void Bid()
        {
            if (Co.Fleet.All(m => m.Spec.Price < MachineCatalog.HondaHsm1336i.Price) && Co.Cash > MachineCatalog.HondaHsm1336i.Price + 3000f)
                Co.BuyMachine(MachineCatalog.HondaHsm1336i);
            foreach (var r in Bidding.Requests(Co, ref _rng)) Bidding.Submit(Co, r, r.RivalBest * 0.97f, ref _rng);
        }
    }
}
