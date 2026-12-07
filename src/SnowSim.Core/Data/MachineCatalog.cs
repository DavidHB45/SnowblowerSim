using System.Collections.Generic;
using SnowSim.Core.Machine;

namespace SnowSim.Core.Data
{
    /// <summary>
    /// The ten machines, smallest to largest. Original names and designs; numbers sit in the
    /// range of real machines of each class (2020s spec sheets: width, intake height, net power,
    /// throw distance, weight, street price).
    /// </summary>
    public static partial class MachineCatalog
    {
        public static readonly MachineSpec Flurry21 = new MachineSpec
        {
            Id = "ss21", Name = "Flurry 21 single-stage", Class = MachineClass.SingleStage, Drive = DriveType.PaddleAssist,
            ClearingWidth = 0.53f, IntakeHeight = 0.30f, OverallWidth = 0.60f, MassKg = 36f,
            RatedPowerW = 2600f, ExitSpeed = 10.5f, StageEfficiency = 1.0f, PackCut = 0.35f, ResidualDepth = 0f, GravelSafe = false,
            MaxGroundSpeed = 1.1f, ContactPressure = 40000f, DrivenWeightFraction = 0.3f,
            ChuteExitHeight = 0.75f, DeflectorMinDeg = 15f, DeflectorMaxDeg = 50f, ChuteYawSpeed = 1.2f,
            FuelTankL = 2.0f, Price = 549f, ServiceIntervalH = 25f, ServiceCost = 40f, UnlockTier = 0,
        };

        /// <summary>The 22-inch starter (matches BlowerGeometry.SingleStage22 and the T1 model).</summary>
        public static readonly MachineSpec Squall22 = new MachineSpec
        {
            Id = "ss22", Name = "Squall 22 single-stage", Class = MachineClass.SingleStage, Drive = DriveType.PaddleAssist,
            ClearingWidth = 0.56f, IntakeHeight = 0.33f, OverallWidth = 0.63f, MassKg = 45f,
            RatedPowerW = 3600f, ExitSpeed = 11.5f, StageEfficiency = 1.0f, PackCut = 0.45f, ResidualDepth = 0f, GravelSafe = false,
            MaxGroundSpeed = 1.2f, ContactPressure = 42000f, DrivenWeightFraction = 0.3f,
            ChuteExitHeight = 0.80f, DeflectorMinDeg = 15f, DeflectorMaxDeg = 50f, ChuteYawSpeed = 1.2f,
            FuelTankL = 2.3f, Price = 749f, ServiceIntervalH = 25f, ServiceCost = 45f, UnlockTier = 0,
        };

        public static readonly MachineSpec Drift24 = new MachineSpec
        {
            Id = "ts24", Name = "Drift 24 two-stage", Class = MachineClass.TwoStage, Drive = DriveType.Wheels,
            ClearingWidth = 0.61f, IntakeHeight = 0.53f, OverallWidth = 0.70f, MassKg = 95f,
            RatedPowerW = 5200f, ExitSpeed = 13.0f, StageEfficiency = 1.25f, PackCut = 0.8f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.6f, ContactPressure = 55000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.05f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.0f,
            FuelTankL = 2.8f, Price = 1149f, ServiceIntervalH = 40f, ServiceCost = 80f, UnlockTier = 1,
        };

        public static readonly MachineSpec Ridge26 = new MachineSpec
        {
            Id = "ts26", Name = "Ridge 26 two-stage", Class = MachineClass.TwoStage, Drive = DriveType.Wheels,
            ClearingWidth = 0.66f, IntakeHeight = 0.53f, OverallWidth = 0.76f, MassKg = 105f,
            RatedPowerW = 6300f, ExitSpeed = 13.8f, StageEfficiency = 1.25f, PackCut = 0.8f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.7f, ContactPressure = 55000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.08f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.0f,
            FuelTankL = 3.0f, Price = 1399f, ServiceIntervalH = 40f, ServiceCost = 85f, UnlockTier = 1,
        };

        public static readonly MachineSpec Summit28 = new MachineSpec
        {
            Id = "ts28", Name = "Summit 28 two-stage", Class = MachineClass.TwoStage, Drive = DriveType.Wheels,
            ClearingWidth = 0.71f, IntakeHeight = 0.56f, OverallWidth = 0.81f, MassKg = 120f,
            RatedPowerW = 7500f, ExitSpeed = 14.5f, StageEfficiency = 1.25f, PackCut = 0.85f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.8f, ContactPressure = 58000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.12f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.6f,
            FuelTankL = 3.5f, Price = 1899f, ServiceIntervalH = 40f, ServiceCost = 95f, UnlockTier = 2,
        };

        /// <summary>All ten, in ladder order.</summary>
        public static IReadOnlyList<MachineSpec> All => _all ??= new[]
        {
            Flurry21, Squall22, Drift24, Ridge26, Summit28, Glacier30, Avalanche32, Tundra36, Ranchhand50, Loader72,
        };
        private static MachineSpec[]? _all;

        public static MachineSpec? Find(string id)
        {
            foreach (var m in All) if (m.Id == id) return m;
            return null;
        }
    }
}
