using System.Collections.Generic;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Throw;

namespace SnowSim.Core.Sim
{
    /// <summary>Operator inputs for one tick.</summary>
    public struct OperatorInput
    {
        /// <summary>Desired ground speed (m/s), negative to back up.</summary>
        public float DriveSpeed;
        /// <summary>Heading change rate (rad/s).</summary>
        public float TurnRate;
        public bool IntakeEngaged;
        /// <summary>Desired chute yaw relative to heading (rad).</summary>
        public float ChuteYawTarget;
        /// <summary>Desired deflector pitch (rad).</summary>
        public float DeflectorTarget;
    }

    /// <summary>Weather the machine works in right now.</summary>
    public struct Conditions
    {
        public float AirTempC;
        /// <summary>Wind vector in world XZ (m/s).</summary>
        public Float2 Wind;
    }

    /// <summary>A buried object at a world position.</summary>
    public sealed class HazardSite
    {
        public Float2 Position;
        public HazardKind Kind;
        public bool Struck;
    }

    /// <summary>One machine working a grid: spec, upgrades, live state and what happened so far.</summary>
    public sealed class MachineRig
    {
        public readonly MachineSpec Spec;
        public readonly UpgradeState Upgrades;
        public MachineStats Stats;
        public MachineState State;
        public MachinePose Pose;
        public Rng Rng;

        public readonly LandingTally Tally = new LandingTally();
        public readonly List<HazardSite> Hazards = new List<HazardSite>();
        public readonly List<Float2> StoneLandings = new List<Float2>();

        public float DepthAhead;
        public float DensityAhead;
        public float LastExitSpeed;
        public float LastGroundSpeed;
        public bool LastSlipping;
        public int Stalls;
        public int Jams;
        public float ClearedKg;
        public float WorkSeconds;

        public MachineRig(MachineSpec spec, UpgradeState upgrades, float hoursSinceService, MachinePose pose, ulong seed)
        {
            Spec = spec;
            Upgrades = upgrades;
            Stats = SpecResolver.Resolve(spec, upgrades, hoursSinceService);
            State = MachineState.Fresh(Stats);
            Pose = pose;
            Rng = new Rng(seed);
        }
    }
}
