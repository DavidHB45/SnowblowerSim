using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Throw;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// Reference per-tick update of a machine on a snow grid: steer, drive, sweep, engine,
    /// throw, land, pack. Unity's MonoBehaviour does the same sequence with physics-driven
    /// motion and Burst jobs for the grid parts; T1 uses this to test whole jobs headless.
    /// </summary>
    public static class MachineTick
    {
        public const float BootPressure = 20000f;

        public static void Run(SnowGrid g, MachineRig rig, in OperatorInput input, in Conditions wx, float dt)
        {
            ref var s = ref rig.Stats;
            // Chute and deflector move at the machine's swivel speed.
            float maxYaw = s.ChuteYawSpeed * dt;
            rig.Pose.ChuteYaw += M.Clamp(input.ChuteYawTarget - rig.Pose.ChuteYaw, -maxYaw, maxYaw);
            rig.Pose.Deflector = M.Clamp(input.DeflectorTarget, s.DeflectorMinRad, s.DeflectorMaxRad);
            rig.Pose.Heading += input.TurnRate * dt;

            float grip = SurfaceGrip(g, rig.Pose);
            var drive = MachineDynamics.Drive(s, input.DriveSpeed, rig.DepthAhead, rig.DensityAhead, 0f, grip);
            // A machine that isn't eating snow can't be shoved through a deep bank: it just piles up.
            bool eating = input.IntakeEngaged && rig.State.EngineOn && MachineDynamics.HousingSpace(rig.State, s) > 0.5f;
            if (!eating && drive.GroundSpeed > 0f && DepthAt(g, rig.Pose.ToWorld(0f, s.HousingDepth + 0.1f)) > 0.6f * s.IntakeHeight)
                drive.GroundSpeed = 0f;
            rig.Pose = rig.Pose.Advance(drive.GroundSpeed * dt);
            rig.LastGroundSpeed = drive.GroundSpeed;
            rig.LastSlipping = drive.Slipping;

            var sweep = new SweepResult();
            if (input.IntakeEngaged && rig.State.EngineOn)
            {
                float space = MachineDynamics.HousingSpace(rig.State, s);
                sweep = IntakeSweep.Sweep(g, rig.Pose, s, rig.State.BrokenShearPins, space);
                rig.DepthAhead = sweep.DepthAhead;
                rig.DensityAhead = sweep.DensityAhead;
                CheckHazards(rig);
            }
            float rho = sweep.TakenKg > 0f ? sweep.AverageDensity : M.Max(rig.DensityAhead, 100f);

            bool wasOn = rig.State.EngineOn;
            var o = MachineDynamics.Step(ref rig.State, s, sweep.TakenKg, rho, wx.AirTempC, drive, dt);
            if (wasOn && !rig.State.EngineOn && o.Stalled) rig.Stalls++;
            rig.LastExitSpeed = o.ExitSpeed;
            rig.ClearedKg += sweep.TakenKg;
            if (input.IntakeEngaged) rig.WorkSeconds += dt;

            if (o.ThrownKg > 0f) ThrowSnow(g, rig, o, rho, wx, dt, sweep.GravelCellsScraped > 0);
            PackUnderfoot(g, rig);
        }

        private static void ThrowSnow(SnowGrid g, MachineRig rig, in ThrowOutput o, float rho, in Conditions wx,
            float dt, bool stones)
        {
            ref var s = ref rig.Stats;
            float groundY = GroundAt(g, rig.Pose.Position);
            Float3 start = ThrowModel.ExitPoint(rig.Pose, s, groundY);
            Float3 v = ThrowModel.LaunchVelocity(rig.Pose, s, o.ExitSpeed);
            Float3 wind = new Float3(wx.Wind.x, 0f, wx.Wind.y);
            float k = ThrowModel.Drag(rho, wx.AirTempC, o.ThrownKg / dt);
            Float3 land = Ballistics.Simulate(start, v, wind, k, groundY, out float t);
            Float2 c = new Float2(land.x, land.z);
            Float2 sigma = ThrowModel.Spread(t, rho, Float2.Length(wx.Wind));
            Deposition.Splat(g, c, c - rig.Pose.Position, sigma, o.ThrownKg, SnowFormulas.LandedDensity(rho), rig.Tally);
            if (stones && rig.Rng.Chance(0.2f))
            {
                // Stones fly flatter and further than snow.
                Float3 sl = Ballistics.Simulate(start, v * 1.1f, wind, 0.01f, groundY, out _);
                rig.StoneLandings.Add(new Float2(sl.x, sl.z));
            }
        }

        private static void CheckHazards(MachineRig rig)
        {
            ref var s = ref rig.Stats;
            foreach (var h in rig.Hazards)
            {
                if (h.Struck) continue;
                Float2 d = h.Position - rig.Pose.Position;
                float lat = Float2.Dot(d, rig.Pose.Right), fwd = Float2.Dot(d, rig.Pose.Forward);
                if (M.Abs(lat) > 0.5f * s.ClearingWidth || fwd < 0f || fwd > s.HousingDepth) continue;
                h.Struck = true;
                var outcome = Hazards.Strike(h.Kind, rig.Spec.Class, rig.State.Rpm, ref rig.Rng);
                Hazards.Apply(ref rig.State, outcome);
                if (outcome == HazardOutcome.Jammed) rig.Jams++;
            }
        }

        /// <summary>Wheels and the operator's boots pack whatever snow is left where they step.</summary>
        private static void PackUnderfoot(SnowGrid g, MachineRig rig)
        {
            ref var s = ref rig.Stats;
            float wheelLat = 0.4f * s.ClearingWidth;
            Pack(g, rig.Pose.ToWorld(-wheelLat, -0.05f), s.ContactPressure);
            Pack(g, rig.Pose.ToWorld(wheelLat, -0.05f), s.ContactPressure);
            if (!rig.Spec.RideOn) Pack(g, rig.Pose.ToWorld(0f, -1.0f), BootPressure);
        }

        private static void Pack(SnowGrid g, Float2 p, float pressure)
        {
            g.WorldToCell(p, out int x, out int y);
            if (g.InBounds(x, y)) g.Compact(g.Index(x, y), pressure);
        }

        public static float DepthAt(SnowGrid g, Float2 p)
        {
            g.WorldToCell(p, out int x, out int y);
            return g.InBounds(x, y) ? g.Depth[g.Index(x, y)] : 0f;
        }

        public static float GroundAt(SnowGrid g, Float2 p)
        {
            g.WorldToCell(p, out int x, out int y);
            return g.InBounds(x, y) ? g.Ground[g.Index(x, y)] : 0f;
        }

        /// <summary>1 on loose snow or bare pavement, 0.6 on packed snow.</summary>
        public static float SurfaceGrip(SnowGrid g, in MachinePose pose)
        {
            g.WorldToCell(pose.Position, out int x, out int y);
            if (!g.InBounds(x, y)) return 1f;
            int i = g.Index(x, y);
            return g.Depth[i] > 0.005f && g.Density(i) >= SnowFormulas.PackedDensity ? 0.6f : 1f;
        }
    }
}
