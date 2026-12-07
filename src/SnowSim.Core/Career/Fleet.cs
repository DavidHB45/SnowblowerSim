using System;
using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Career
{
    /// <summary>A machine the company owns.</summary>
    public sealed class OwnedMachine
    {
        public int Uid;
        public string SpecId = "";
        public UpgradeState Upgrades;
        public float HoursSinceService;
        public float TotalHours;
        public byte BrokenShearPins;

        public MachineSpec Spec => MachineCatalog.Find(SpecId) ?? throw new InvalidOperationException($"Unknown machine {SpecId}");
        public MachineStats Stats => SpecResolver.Resolve(Spec, Upgrades, HoursSinceService);
        public bool ServiceDue => HoursSinceService >= Spec.ServiceIntervalH;

        /// <summary>What a buyer pays: 70% new, losing value with hours; half of upgrade spend.</summary>
        public float ResaleValue()
        {
            var m = Spec;
            float upg = 0f;
            foreach (UpgradeTrack t in Enum.GetValues(typeof(UpgradeTrack)))
                for (int l = 1; l <= Upgrades.Level(t); l++) upg += UpgradeTable.Price(m, t, l);
            float hourLife = m.ServiceIntervalH * 40f;
            return (float)Math.Round(m.Price * 0.7f * M.Max(0.25f, 1f - TotalHours / hourLife) + 0.5f * upg);
        }
    }

    [Flags]
    public enum Vehicles : byte
    {
        None = 0,
        /// <summary>Used pickup: drive to districts beyond walking distance.</summary>
        Pickup = 1,
        /// <summary>Utility trailer: haul walk-behinds (up to two) behind the pickup.</summary>
        UtilityTrailer = 2,
        /// <summary>Equipment trailer: haul a tractor or skid steer.</summary>
        EquipmentTrailer = 4,
    }

    public static class VehicleCatalog
    {
        public static float Price(Vehicles v) => v switch
        {
            Vehicles.Pickup => 18500f,
            Vehicles.UtilityTrailer => 1800f,
            Vehicles.EquipmentTrailer => 7500f,
            _ => 0f,
        };

        /// <summary>Shear pin kit and the time to swap a broken pin.</summary>
        public const float ShearPinCost = 12f;
        public const float ShearPinMinutes = 6f;
        public const float FuelPricePerL = 1.05f;
        public const float FuelPricePerLDiesel = 1.15f;
    }
}
