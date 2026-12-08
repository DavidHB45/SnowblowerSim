using SnowSim.Core.Machine;

namespace SnowSim.Core.Data
{
    public static partial class MachineCatalog
    {
        public static readonly MachineSpec HondaHss1332 = new MachineSpec
        {
            Id = "honda-hss1332atd", Name = "Honda HSS1332ATD", Class = MachineClass.TwoStage, Drive = MachineDrive.Tracks,
            ClearingWidth = 31.9f * In, IntakeHeight = 21.7f * In, OverallWidth = 0.88f, MassKg = 145f,
            RatedPowerW = 8000f, ExitSpeed = 15.4f, StageEfficiency = 1.3f, PackCut = 0.9f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.4f, ContactPressure = 12000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 1.15f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 58f, ChuteYawSpeed = 2.0f,
            FuelTankL = 6.0f, Price = 4199f, ServiceIntervalH = 50f, ServiceCost = 140f, UnlockTier = 2,
        };

        /// <summary>Hybrid: the engine runs the auger and impeller; electric motors drive the tracks.</summary>
        public static readonly MachineSpec HondaHsm1336i = new MachineSpec
        {
            Id = "honda-hsm1336i", Name = "Honda HSM1336i", Class = MachineClass.TwoStage, Drive = MachineDrive.Tracks, HybridDrive = true,
            ClearingWidth = 36 * In, IntakeHeight = 22.8f * In, OverallWidth = 0.99f, MassKg = 160f,
            RatedPowerW = 8300f, ExitSpeed = 16.5f, StageEfficiency = 1.35f, PackCut = 0.95f, ResidualDepth = 0.006f, GravelSafe = true,
            MaxGroundSpeed = 1.5f, ContactPressure = 13000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 1.2f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 2.4f,
            FuelTankL = 6.1f, Price = 6499f, ServiceIntervalH = 50f, ServiceCost = 160f, UnlockTier = 3,
        };

        /// <summary>Zero-turn with a 36-inch front blower head. Intake height isn't published; 22 in assumed.</summary>
        public static readonly MachineSpec Mammoth36 = new MachineSpec
        {
            Id = "ariens-mammoth-36", Name = "Ariens Mammoth 850 (36\" blower)", Class = MachineClass.RideOn, Drive = MachineDrive.FourWheelDrive, RideOn = true,
            ClearingWidth = 36 * In, IntakeHeight = 22 * In, OverallWidth = 1.25f, MassKg = 680f,
            RatedPowerW = 16000f, ExitSpeed = 13.3f, StageEfficiency = 1.35f, PackCut = 0.95f, ResidualDepth = 0.008f, GravelSafe = true,
            MaxGroundSpeed = 3.5f, ContactPressure = 80000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 1.6f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 2.5f,
            FuelTankL = 19f, Price = 21999f, ServiceIntervalH = 100f, ServiceCost = 300f, NeedsTrailer = true, UnlockTier = 3,
        };

        /// <summary>Articulated sidewalk tractor with a 60-inch ribbon blower: fits a 5-ft sidewalk. Throw not published; ~45 ft assumed.</summary>
        public static readonly MachineSpec TracklessMt7 = new MachineSpec
        {
            Id = "trackless-mt7", Name = "Trackless MT7 (ribbon blower)", Class = MachineClass.RideOn, Drive = MachineDrive.FourWheelDrive, RideOn = true,
            ClearingWidth = 60 * In, IntakeHeight = 38 * In, OverallWidth = 1.55f, MassKg = 3300f,
            RatedPowerW = 40000f, ExitSpeed = 11.6f, StageEfficiency = 1.45f, PackCut = 1.0f, ResidualDepth = 0.010f, GravelSafe = true,
            MaxGroundSpeed = 4.5f, ContactPressure = 120000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 2.2f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 3.0f,
            FuelTankL = 95f, Bsfc = 0.25f, Price = 175000f, ServiceIntervalH = 250f, ServiceCost = 900f, NeedsTrailer = true, UnlockTier = 4,
        };

        /// <summary>Airport rotary blower truck: separate blower engine, drives itself between sites.</summary>
        public static readonly MachineSpec MbMb4 = new MachineSpec
        {
            Id = "mb-equipment-mb4", Name = "M-B Equipment MB4", Class = MachineClass.Airport, Drive = MachineDrive.FourWheelDrive, RideOn = true, RoadVehicle = true,
            ClearingWidth = 102 * In, IntakeHeight = 58 * In, OverallWidth = 2.9f, MassKg = 26000f,
            RatedPowerW = 450000f, ExitSpeed = 21.8f, StageEfficiency = 1.5f, PackCut = 1.0f, ResidualDepth = 0.015f, GravelSafe = true,
            MaxGroundSpeed = 11f, ContactPressure = 600000f, DrivenWeightFraction = 1.0f,
            ChuteExitHeight = 3.2f, DeflectorMinDeg = 10f, DeflectorMaxDeg = 60f, ChuteYawSpeed = 1.5f,
            FuelTankL = 1100f, Bsfc = 0.22f, Price = 950000f, ServiceIntervalH = 500f, ServiceCost = 6000f, UnlockTier = 5,
        };
    }
}
