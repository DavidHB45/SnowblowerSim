using System.Collections.Generic;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Career
{
    /// <summary>What a storm did to the company.</summary>
    public sealed class StormReport
    {
        public int Jobs;
        public int Missed;
        public float StarsTotal;
        public float Revenue;
        public float Costs;
        public readonly List<Client> Cancelled = new List<Client>();
        public readonly List<Lead> NewLeads = new List<Lead>();
        public bool TierUp;
        public float AverageStars => Jobs == 0 ? 0f : StarsTotal / Jobs;
    }

    /// <summary>Applies job outcomes to the company: money, reviews, clients, machines.</summary>
    public static class Settlement
    {
        public const float MinCallOutHours = 4f;
        /// <summary>Truck fuel, wear and plates per storm worked (per truck; one per two crew).</summary>
        public const float TruckCostPerStorm = 45f;

        public static JobGrade SettleJob(Company co, Job job, in JobMeasure m, float finishedH, OwnedMachine machine,
            float machineHours, float fuelL, StormReport report, ref Rng rng)
        {
            var c = job.Client;
            float depthCm = job.Storm.TotalDepthM * 100f;
            var g = Grading.Grade(m, c, depthCm, ref rng);
            var cat = c.Contract == ContractType.Commercial ? LedgerCategory.Commercial : LedgerCategory.JobPay;
            co.Earn(g.Pay, cat, c.Name);
            co.Earn(g.Tip, LedgerCategory.Tip, c.Name);
            if (g.Fines > 0f) co.Charge(g.Fines, LedgerCategory.Fine, c.Name);
            if (g.DamageClaims > 0f) co.Charge(g.DamageClaims, LedgerCategory.DamageClaim, c.Name);
            float fuelPrice = machine.Spec.Bsfc < 0.3f ? VehicleCatalog.FuelPricePerLDiesel : VehicleCatalog.FuelPricePerL;
            co.Charge(fuelL * fuelPrice, LedgerCategory.Fuel, machine.Spec.Name);
            report.Revenue += g.Pay + g.Tip;
            report.Costs += g.Fines + g.DamageClaims + fuelL * fuelPrice;

            machine.HoursSinceService += machineHours;
            machine.TotalHours += machineHours;
            co.Rep.Add(g.Stars);
            if (g.NeighborComplaint) co.Rep.Rating = M.Max(0f, co.Rep.Rating - 0.05f);

            var found = co.FindLot(c.LotId);
            var lotRef = found?.lot;
            float market = found == null ? c.PricePerPush : Pricing.MarketPerPush(found.Value.lot, c.Package);
            float ratio = c.Contract == ContractType.Seasonal ? 1f : c.PricePerPush / M.Max(market, 1f);
            if (ClientDynamics.AfterJob(c, g, ratio, ref rng)) { report.Cancelled.Add(c); co.Market.ClientLost(lotRef); }
            if (found != null)
                foreach (var id in ClientDynamics.Referrals(found.Value.d, found.Value.lot, g.Stars, co.Rep.Rating, co.ClientLots(), ref rng))
                {
                    var lead = Leads.Make(co, id, LeadSource.Referral, ref rng);
                    if (lead != null) report.NewLeads.Add(lead);
                }

            job.State = JobState.Done;
            job.Grade = g;
            job.FinishedH = finishedH;
            co.JobsDone++;
            report.Jobs++;
            report.StarsTotal += g.Stars;
            return g;
        }

        /// <summary>Never showed up: a one-star review and an angry client.</summary>
        public static void MissJob(Company co, Job job, StormReport report, ref Rng rng)
        {
            var g = new JobGrade { Stars = 0f, Note = "No-show." };
            co.Rep.Add(1f);
            if (ClientDynamics.AfterJob(job.Client, g, 1f, ref rng)) { report.Cancelled.Add(job.Client); co.Market.ClientLost(co.FindLot(job.Client.LotId)?.lot); }
            job.State = JobState.Missed;
            job.Grade = g;
            report.Missed++;
        }

        /// <summary>After all jobs: wages, the calendar, leads, tier.</summary>
        public static void CloseStorm(Company co, Weather.Storm storm, float crewHours, StormReport report, ref Rng rng)
        {
            // Crew get a 4-hour call-out minimum plus 20% payroll overhead (taxes, workers' comp).
            float wages = 0f;
            foreach (var e in co.Crew) wages += e.WagePerHour * M.Max(MinCallOutHours, crewHours) * 1.2f;
            if (wages > 0f) { co.Charge(wages, LedgerCategory.Wages, "Crew"); report.Costs += wages; }
            if ((co.Vehicles & Vehicles.Pickup) != 0 && report.Jobs > 0)
            {
                float truck = TruckCostPerStorm * (1 + co.Crew.Count / 2);
                co.Charge(truck, LedgerCategory.Fuel, "Truck");
                report.Costs += truck;
            }
            Calendar.AdvanceTo(co, storm.StartDay + 1 + (int)((storm.StartClock + storm.DurationH) / 24f));
            report.NewLeads.AddRange(Leads.Online(co, ref rng));
            report.TierUp = Tiers.Evaluate(co);
        }
    }
}
