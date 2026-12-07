using SnowSim.Core.Machine;

namespace SnowSim.Core.Data
{
    public static partial class MachineCatalog
    {
        public static readonly MachineSpec Glacier30 = new MachineSpec
        {
            Id = "tt30", Name = "Glacier 30 tracked two-stage", Class = MachineClass.TrackedTwoStage, Drive = DriveType.Tracks,
            ClearingWidth = 0.76f, IntakeHeight = 0.58f, OverallWidth = 0.84f, MassKg = 150f,
            RatedPowerW = 8500f, ExitSpeed = 14.8f, StageEfficiency = 1.25f, PackCut = 0.9f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.3f, ContactPressure = 12000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 1.15f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 55f, ChuteYawSpeed = 1.6f,
            FuelTankL = 4.0f, Price = 2799f, ServiceIntervalH = 50f, ServiceCost = 120f, UnlockTier = 2,
        };

        public static readonly MachineSpec Avalanche32 = new MachineSpec
        {
            Id = "th32", Name = "Avalanche 32 three-stage", Class = MachineClass.ThreeStage, Drive = DriveType.Wheels,
            ClearingWidth = 0.81f, IntakeHeight = 0.58f, OverallWidth = 0.89f, MassKg = 140f,
            RatedPowerW = 9500f, ExitSpeed = 15.5f, StageEfficiency = 1.5f, PackCut = 0.95f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.8f, ContactPressure = 60000f, DrivenWeightFraction = 0.7f,
            ChuteExitHeight = 1.15f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 58f, ChuteYawSpeed = 2.0f,
            FuelTankL = 4.5f, Price = 3199f, ServiceIntervalH = 50f, ServiceCost = 130f, UnlockTier = 3,
        };

        public static readonly MachineSpec Tundra36 = new MachineSpec
        {
            Id = "hd36", Name = "Tundra 36 commercial tracked", Class = MachineClass.TrackedTwoStage, Drive = DriveType.Tracks,
            ClearingWidth = 0.91f, IntakeHeight = 0.64f, OverallWidth = 1.00f, MassKg = 190f,
            RatedPowerW = 11000f, ExitSpeed = 16.0f, StageEfficiency = 1.3f, PackCut = 0.95f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.5f, ContactPressure = 13000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 1.25f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 58f, ChuteYawSpeed = 2.0f,
            FuelTankL = 6.0f, Price = 4499f, ServiceIntervalH = 60f, ServiceCost = 160f, NeedsTrailer = true, UnlockTier = 3,
        };

        /// <summary>Compact tractor with a front-mount PTO blower and cab.</summary>
        public static readonly MachineSpec Ranchhand50 = new MachineSpec
        {
            Id = "ct50", Name = "Ranchhand 50 tractor blower", Class = MachineClass.CompactTractor, Drive = DriveType.Wheels, RideOn = true,
            ClearingWidth = 1.27f, IntakeHeight = 0.66f, OverallWidth = 1.40f, MassKg = 900f,
            RatedPowerW = 18000f, ExitSpeed = 17.0f, StageEfficiency = 1.35f, PackCut = 0.95f, ResidualDepth = 0.010f, GravelSafe = true,
            MaxGroundSpeed = 3.0f, ContactPressure = 100000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 2.0f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 2.5f,
            FuelTankL = 25f, Bsfc = 0.27f, Price = 27900f, ServiceIntervalH = 100f, ServiceCost = 350f, NeedsTrailer = true, UnlockTier = 4,
        };

        /// <summary>Skid steer with a 72-inch hydraulic snowblower attachment.</summary>
        public static readonly MachineSpec Loader72 = new MachineSpec
        {
            Id = "sk72", Name = "Loader 72 skid-steer blower", Class = MachineClass.SkidSteer, Drive = DriveType.Wheels, RideOn = true,
            ClearingWidth = 1.83f, IntakeHeight = 0.76f, OverallWidth = 1.90f, MassKg = 3600f,
            RatedPowerW = 45000f, ExitSpeed = 16.0f, StageEfficiency = 1.4f, PackCut = 1.0f, ResidualDepth = 0.012f, GravelSafe = true,
            MaxGroundSpeed = 3.5f, ContactPressure = 180000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 2.3f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 2.5f,
            FuelTankL = 90f, Bsfc = 0.25f, Price = 68000f, ServiceIntervalH = 250f, ServiceCost = 600f, NeedsTrailer = true, UnlockTier = 5,
        };
    }
}
