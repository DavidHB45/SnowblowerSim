using SnowSim.Core.Data;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Machine
{
    /// <summary>
    /// Resolved, blittable machine numbers after upgrades and wear. This is what Burst jobs and
    /// the per-tick dynamics read. Build with <see cref="SpecResolver.Resolve"/>.
    /// </summary>
    public struct MachineStats
    {
        public MachineDrive Drive;
        public float ClearingWidth;
        public float IntakeHeight;
        /// <summary>Snow up to this depth falls into the intake in one pass (m).</summary>
        public float CollapseHeight;
        /// <summary>Front-to-back depth of the housing footprint (m).</summary>
        public float HousingDepth;
        public float OverallWidth;
        public float MassKg;
        public float PowerW;
        public float IdlePowerW;
        public float ExitSpeed;
        public float StageEfficiency;
        public float PackCut;
        public float ResidualDepth;
        public bool GravelSafe;
        public float MaxGroundSpeed;
        public float ContactPressure;
        /// <summary>Grip coefficient on loose snow for the driven contact.</summary>
        public float GripMu;
        public float DrivenWeightFraction;
        public float ChuteExitHeight;
        public float DeflectorMinRad;
        public float DeflectorMaxRad;
        public float ChuteYawSpeed;
        /// <summary>Multiplier on chute clog build-up (1 = stock).</summary>
        public float ClogFactor;
        /// <summary>Seconds to clear a full clog.</summary>
        public float ClogClearTime;
        /// <summary>Snow the housing holds before the intake backs up (kg).</summary>
        public float HousingCapacityKg;
        /// <summary>Mass rate the impeller handles without slowing the throw (kg/s).</summary>
        public float NominalMassRate;
        public float FuelTankL;
        public float Bsfc;
        public bool HasLight;
        public bool HybridDrive;
    }

    public static class SpecResolver
    {
        /// <summary>Base spec + upgrades + hours since service → stats.</summary>
        public static MachineStats Resolve(MachineSpec m, UpgradeState up, float hoursSinceService)
        {
            float wear = WearPowerFactor(m, hoursSinceService);
            float h = m.IntakeHeight * (up.Has(Accessory.DriftCutters) ? 1.3f : 1f);
            bool shoes = up.Has(Accessory.PolySkidShoes) && UpgradeTable.Fits(m, Accessory.PolySkidShoes);
            float grip = m.Drive switch
            {
                MachineDrive.Tracks => 0.60f,
                MachineDrive.Wheels => 0.35f + (up.Has(Accessory.TireChains) ? 0.15f : 0f),
                MachineDrive.FourWheelDrive => 0.45f + (up.Has(Accessory.TireChains) ? 0.15f : 0f),
                _ => 0.35f,
            } + UpgradeTable.DriveGripPerLevel * up.Drive;
            float power = m.RatedPowerW * (1f + UpgradeTable.EnginePowerPerLevel * up.Engine) * wear;
            float exit = m.ExitSpeed * (1f + UpgradeTable.ImpellerSpeedPerLevel * up.Impeller);
            float defl = UpgradeTable.ChuteDeflectorDegPerLevel * up.Chute;

            return new MachineStats
            {
                Drive = m.Drive,
                ClearingWidth = m.ClearingWidth,
                IntakeHeight = h,
                CollapseHeight = 1.6f * h,
                HousingDepth = 0.15f + 0.5f * m.IntakeHeight,
                OverallWidth = m.OverallWidth,
                MassKg = m.MassKg,
                PowerW = power,
                IdlePowerW = 0.08f * power,
                ExitSpeed = exit,
                StageEfficiency = m.StageEfficiency,
                PackCut = m.PackCut,
                ResidualDepth = m.ResidualDepth * (shoes ? 2f : 1f),
                GravelSafe = m.GravelSafe || shoes,
                MaxGroundSpeed = m.MaxGroundSpeed * (1f + UpgradeTable.DriveSpeedPerLevel * up.Drive),
                ContactPressure = m.ContactPressure,
                GripMu = grip,
                DrivenWeightFraction = m.DrivenWeightFraction,
                ChuteExitHeight = m.ChuteExitHeight,
                DeflectorMinRad = M.Max(0f, m.DeflectorMinDeg - defl) * M.Deg2Rad,
                DeflectorMaxRad = (m.DeflectorMaxDeg + defl) * M.Deg2Rad,
                ChuteYawSpeed = m.ChuteYawSpeed * (1f + 0.5f * up.Chute),
                ClogFactor = M.Max(0.2f, 1f - UpgradeTable.ChuteClogPerLevel * up.Chute) * (1f + 4f * (1f - wear)), // worn belts slip, chutes clog
                ClogClearTime = up.Has(Accessory.CleanOutTool) ? 3f : 6f,
                HousingCapacityKg = 25f * m.ClearingWidth * h / (0.56f * 0.33f),
                NominalMassRate = 0.0025f * power,
                FuelTankL = m.FuelTankL,
                Bsfc = m.Bsfc,
                HasLight = up.Has(Accessory.LedLight),
                HybridDrive = m.HybridDrive,
            };
        }

        /// <summary>Power multiplier from overdue service: up to 15% loss at one full interval overdue.</summary>
        public static float WearPowerFactor(MachineSpec m, float hoursSinceService)
        {
            float overdue = M.Clamp((hoursSinceService - m.ServiceIntervalH) / M.Max(m.ServiceIntervalH, 1f), 0f, 1f);
            return 1f - 0.15f * overdue;
        }
    }
}
