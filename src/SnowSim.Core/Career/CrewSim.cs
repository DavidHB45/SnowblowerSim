using System.Collections.Generic;
using SnowSim.Core.Data;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>One off-screen job a crew member did.</summary>
    public struct CrewJobResult
    {
        public Job Job;
        public JobMeasure Measure;
        public float FinishedH;
        public float MachineHours;
    }

    /// <summary>
    /// Resolves a crew member's route without simulating every cell: time from machine
    /// productivity in this storm's snow, quality from skill and machine fit.
    /// </summary>
    public static class CrewSim
    {
        public static List<CrewJobResult> Resolve(Company co, Employee e, OwnedMachine m, List<Job> route, Storm storm, ref Rng rng)
        {
            var results = new List<CrewJobResult>();
            var stats = m.Stats;
            var spec = m.Spec;
            float depth = storm.TotalDepthM * 0.85f; // settled a little by the time you're there
            float rho = SnowFormulas.NewSnowDensity(storm.TempAt(storm.DurationH), storm.WindSpeed) * 1.25f;
            float rate = Productivity.AreaPerMinute(stats, depth, rho) * (0.6f + 0.45f * e.Skill);
            float clock = M.Max(0f, storm.DurationH - 1f);
            District? prevD = null; Lot? prevLot = null;

            foreach (var job in route)
            {
                var found = co.FindLot(job.Client.LotId);
                if (found == null) continue;
                var (d, lot) = found.Value;
                float travel = prevD == null ? Transport.FromYard(d, co.Vehicles, spec.NeedsTrailer, spec.RideOn, spec.RoadVehicle)
                    : Transport.Minutes(prevD, prevLot!, d, lot, co.Vehicles, spec.NeedsTrailer, spec.RideOn, spec.RoadVehicle);
                if (float.IsInfinity(travel)) continue;
                var access = Access.Check(lot, spec, stats.GravelSafe);
                float area = Pricing.EstimateArea(lot, job.Client.Package);
                float minutes = 5f + area / M.Max(rate, 0.5f);
                clock += (travel + minutes) / 60f;

                var me = new JobMeasure { MustClearCells = 1000, ApronCells = 50 };
                float coverage = M.Clamp(0.9f + 0.08f * e.Skill + 0.02f * rng.Gaussian(), 0.6f, 1f);
                me.ClearedCells = (int)(coverage * 1000f);
                me.BareCells = (int)(me.ClearedCells * M.Clamp01((spec.Class == MachineClass.SingleStage ? 0.85f : 0.5f) + 0.1f * e.Skill));
                me.SlickCells = (int)(1000f * 0.03f * (1f - e.Skill));
                me.ApronCleared = rng.Chance(0.75f + 0.25f * e.Skill) ? 50 : 20;
                if (rng.Chance(0.3f * (1f - e.Skill))) me.StreetKg = 80f;
                if (rng.Chance(0.1f * (1f - e.Skill))) me.NeighborKg = 40f;
                if (access.ThrowsStones && rng.Chance(0.15f)) me.DamageHits = 1;
                me.UnreachableFraction = Unreachable(access, lot, job.Client.Package, area);
                me.MinutesLate = Jobs.MinutesLate(clock, job.DeadlineH);
                results.Add(new CrewJobResult { Job = job, Measure = me, FinishedH = clock, MachineHours = minutes / 60f });
                prevD = d; prevLot = lot;
            }
            return results;
        }

        /// <summary>Share of the job the machine can't physically do.</summary>
        public static float Unreachable(in AccessReport a, Lot lot, ServicePackage p, float area)
        {
            if (area <= 0f) return 0f;
            float miss = 0f;
            if (!a.Walks && (p == ServicePackage.DrivewayAndWalks || p == ServicePackage.Full)) miss += lot.WalkWidth * 9f + 2f;
            if (!a.SidePath && p == ServicePackage.Full && lot.HasSidePath) miss += 9f;
            if (!a.Sidewalk && (p == ServicePackage.Full || p == ServicePackage.Storefront)) miss += 1.5f * lot.Bounds.Half.x * 2f;
            if (a.CarBlocks) miss += 0.2f * lot.DrivewayWidth * lot.DrivewayLength;
            return M.Clamp01(miss / area);
        }
    }
}
