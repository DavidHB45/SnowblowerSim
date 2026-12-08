using SnowSim.Core.Data;

namespace SnowSim.Core.Machine
{
    /// <summary>
    /// Physics and economy numbers for one machine of Dave's roster (<see cref="MachineRoster"/>),
    /// SI units. Width, intake height and class come from the roster's published specs; power,
    /// exit speed, mass and price are tuning data. Id matches <see cref="MachineRosterEntry.Id"/>.
    /// </summary>
    public sealed class MachineSpec
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public MachineClass Class { get; init; }
        public MachineDrive Drive { get; init; }
        public bool RideOn { get; init; }
        /// <summary>Corded electric: no fuel, no engine stall from flooding, just a cord to manage.</summary>
        public bool Electric { get; init; }
        /// <summary>Electric track motors: drive power doesn't come off the blower engine.</summary>
        public bool HybridDrive { get; init; }
        /// <summary>Drives itself between sites on the road (airport blower).</summary>
        public bool RoadVehicle { get; init; }

        public MachineRosterEntry? Roster => MachineRoster.Find(Id);

        /// <summary>Cut width of the intake (m).</summary>
        public float ClearingWidth { get; init; }
        /// <summary>Intake opening height (m). Snow up to ~1.6× this collapses into the housing.</summary>
        public float IntakeHeight { get; init; }
        /// <summary>Widest point (m): what must fit through gates and between obstacles.</summary>
        public float OverallWidth { get; init; }
        public float MassKg { get; init; }

        public float RatedPowerW { get; init; }
        /// <summary>Snow speed leaving the chute at rated rpm, no load (m/s).</summary>
        public float ExitSpeed { get; init; }
        /// <summary>1 = paddles only; augers and accelerators break dense snow more efficiently.</summary>
        public float StageEfficiency { get; init; }
        /// <summary>Fraction of packed snow the intake can break and take per pass.</summary>
        public float PackCut { get; init; }
        /// <summary>Snow left on pavement (m): 0 for rubber paddles, ~6 mm on skid shoes.</summary>
        public float ResidualDepth { get; init; }
        /// <summary>False when the intake touches the surface and picks up stones on gravel.</summary>
        public bool GravelSafe { get; init; }

        public float MaxGroundSpeed { get; init; }
        /// <summary>Ground contact pressure (Pa): sets how hard it packs the snow it drives on.</summary>
        public float ContactPressure { get; init; }
        /// <summary>Share of weight on driven wheels/tracks.</summary>
        public float DrivenWeightFraction { get; init; }

        public float ChuteExitHeight { get; init; }
        public float DeflectorMinDeg { get; init; }
        public float DeflectorMaxDeg { get; init; }
        /// <summary>Chute swivel speed (rad/s), manual crank or remote.</summary>
        public float ChuteYawSpeed { get; init; }

        public float FuelTankL { get; init; }
        /// <summary>Brake-specific fuel consumption (kg/kWh).</summary>
        public float Bsfc { get; init; } = 0.40f;

        public float Price { get; init; }
        public float ServiceIntervalH { get; init; }
        public float ServiceCost { get; init; }
        /// <summary>Must ride a trailer between job sites (cannot be walked down the street).</summary>
        public bool NeedsTrailer { get; init; }
        /// <summary>Company tier that unlocks it in the shop (see Career.Tiers).</summary>
        public int UnlockTier { get; init; }
    }
}
