using System.Collections.Generic;
using SnowSim.Core.Machine;

namespace SnowSim.Core.Data
{
    /// <summary>
    /// Physics and economy specs for Dave's ten roster machines (<see cref="MachineRoster"/>).
    /// Widths, intake heights and drive come from the roster's published specs. Power is net
    /// power at the blower; ExitSpeed is calibrated so the in-game throw in ordinary snow is
    /// ~80% of the manufacturer's maximum (MachineCatalogTests checks it). Prices: 2026 USD.
    /// </summary>
    public static partial class MachineCatalog
    {
        private const float In = 0.0254f;

        public static readonly MachineSpec WSnow18D = new MachineSpec
        {
            Id = "westinghouse-wsnow18d", Name = "Westinghouse WSnow18D", Class = MachineClass.SingleStage, Drive = MachineDrive.Push, Electric = true,
            ClearingWidth = 18 * In, IntakeHeight = 10 * In, OverallWidth = 0.52f, MassKg = 15f,
            RatedPowerW = 1300f, ExitSpeed = 10.1f, StageEfficiency = 1.0f, PackCut = 0.3f, ResidualDepth = 0f, GravelSafe = false,
            MaxGroundSpeed = 1.0f, ContactPressure = 35000f, DrivenWeightFraction = 0.3f,
            ChuteExitHeight = 0.65f, DeflectorMinDeg = 15f, DeflectorMaxDeg = 50f, ChuteYawSpeed = 1.2f,
            FuelTankL = 1e6f, Bsfc = 0f, Price = 199f, ServiceIntervalH = 50f, ServiceCost = 20f, UnlockTier = 0,
        };

        public static readonly MachineSpec Toro38475 = new MachineSpec
        {
            Id = "toro-38475", Name = "Toro 38475", Class = MachineClass.SingleStage, Drive = MachineDrive.Push,
            ClearingWidth = 18 * In, IntakeHeight = 12 * In, OverallWidth = 0.53f, MassKg = 24f,
            RatedPowerW = 2000f, ExitSpeed = 9.9f, StageEfficiency = 1.0f, PackCut = 0.4f, ResidualDepth = 0f, GravelSafe = false,
            MaxGroundSpeed = 1.1f, ContactPressure = 38000f, DrivenWeightFraction = 0.3f,
            ChuteExitHeight = 0.75f, DeflectorMinDeg = 15f, DeflectorMaxDeg = 50f, ChuteYawSpeed = 1.2f,
            FuelTankL = 1.9f, Price = 649f, ServiceIntervalH = 25f, ServiceCost = 40f, UnlockTier = 0,
        };

        public static readonly MachineSpec Ariens920036 = new MachineSpec
        {
            Id = "ariens-920036", Name = "Ariens 920036", Class = MachineClass.TwoStage, Drive = MachineDrive.Wheels,
            ClearingWidth = 24 * In, IntakeHeight = 20 * In, OverallWidth = 0.70f, MassKg = 82f,
            RatedPowerW = 4200f, ExitSpeed = 13.0f, StageEfficiency = 1.25f, PackCut = 0.8f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.6f, ContactPressure = 55000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.02f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.0f,
            FuelTankL = 2.3f, Price = 1099f, ServiceIntervalH = 40f, ServiceCost = 80f, UnlockTier = 1,
        };

        public static readonly MachineSpec Toro39961 = new MachineSpec
        {
            Id = "toro-39961", Name = "Toro 39961", Class = MachineClass.TwoStage, Drive = MachineDrive.Wheels,
            ClearingWidth = 28 * In, IntakeHeight = 21 * In, OverallWidth = 0.80f, MassKg = 105f,
            RatedPowerW = 5600f, ExitSpeed = 14.6f, StageEfficiency = 1.25f, PackCut = 0.85f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.8f, ContactPressure = 57000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.10f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.6f,
            FuelTankL = 3.0f, Price = 1599f, ServiceIntervalH = 40f, ServiceCost = 95f, UnlockTier = 1,
        };

        public static readonly MachineSpec Toro38844 = new MachineSpec
        {
            Id = "toro-38844", Name = "Toro 38844", Class = MachineClass.TwoStage, Drive = MachineDrive.Wheels,
            ClearingWidth = 32 * In, IntakeHeight = 21.5f * In, OverallWidth = 0.90f, MassKg = 135f,
            RatedPowerW = 9000f, ExitSpeed = 16.0f, StageEfficiency = 1.3f, PackCut = 0.9f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.9f, ContactPressure = 60000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.15f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 58f, ChuteYawSpeed = 2.0f,
            FuelTankL = 4.5f, Price = 2799f, ServiceIntervalH = 50f, ServiceCost = 120f, UnlockTier = 2,
        };

        /// <summary>All ten, in roster (unlock) order.</summary>
        public static IReadOnlyList<MachineSpec> All => _all ??= new[]
        {
            WSnow18D, Toro38475, Ariens920036, Toro39961, Toro38844, HondaHss1332, HondaHsm1336i, Mammoth36, TracklessMt7, MbMb4,
        };
        private static MachineSpec[]? _all;

        /// <summary>The company's first machine.</summary>
        public static MachineSpec Starter => WSnow18D;

        public static MachineSpec? Find(string id)
        {
            foreach (var m in All) if (m.Id == id) return m;
            return null;
        }
    }
}
