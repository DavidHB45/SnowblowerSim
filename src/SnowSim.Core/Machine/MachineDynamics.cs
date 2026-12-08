using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Machine
{
    /// <summary>Runtime state of one machine. Blittable.</summary>
    public struct MachineState
    {
        public bool EngineOn;
        /// <summary>Engine speed as a fraction of rated rpm.</summary>
        public float Rpm;
        /// <summary>Chute clog, 0..1. At 1 nothing leaves the chute.</summary>
        public float Clog;
        /// <summary>Snow inside the housing waiting to be thrown (kg).</summary>
        public float HousingKg;
        public float FuelL;
        /// <summary>Two-stage auger halves with a broken shear pin (0, 1 or 2).</summary>
        public byte BrokenShearPins;
        public float HoursRun;

        public static MachineState Fresh(in MachineStats s) =>
            new MachineState { EngineOn = true, Rpm = 1f, FuelL = s.FuelTankL };
    }

    /// <summary>What the resistance/traction model decided for this tick.</summary>
    public struct DriveResult
    {
        public float GroundSpeed;
        public float ResistanceN;
        public float TractionN;
        public bool Slipping;
        /// <summary>The intake is pushing into standing snow.</summary>
        public bool SnowAhead;
    }

    /// <summary>Engine, drive, traction and clog dynamics. Burst-safe static methods.</summary>
    public static partial class MachineDynamics
    {
        public const float StallRpm = 0.45f;
        public const float RpmTimeConstant = 0.4f;
        /// <summary>Impeller conversion efficiency from shaft work to snow kinetic energy.</summary>
        public const float ThrowEfficiency = 0.5f;
        /// <summary>Walking operator: boots on snow plus paddle pull (N).</summary>
        public const float OperatorPushN = 0.35f * 80f * M.G + 60f;

        /// <summary>
        /// Resistance to moving forward into snow: cutting the face, rolling, and the slope.
        /// depthAhead (m) and density (kg/m³) describe the snow at the intake.
        /// </summary>
        public static float Resistance(in MachineStats s, float depthAhead, float density, float gradeRad)
        {
            float cutDepth = M.Min(depthAhead, s.CollapseHeight);
            float cut = 450f * s.ClearingWidth * cutDepth * (M.Max(density, 50f) / 100f);
            float rolling = 0.03f * s.MassKg * M.G;
            return cut + rolling + s.MassKg * M.G * M.Sin(gradeRad);
        }

        /// <summary>Grip available. surfaceGrip: 1 on snow, ~0.6 on packed snow or ice.</summary>
        public static float Traction(in MachineStats s, float surfaceGrip, float gradeRad)
        {
            if (s.Drive == MachineDrive.Push) return OperatorPushN * surfaceGrip;
            return s.GripMu * surfaceGrip * s.MassKg * s.DrivenWeightFraction * M.G * M.Cos(gradeRad);
        }

        /// <summary>Commanded speed → actual ground speed after the speed cap and wheel slip.</summary>
        public static DriveResult Drive(in MachineStats s, float commandSpeed, float depthAhead, float density,
            float gradeRad, float surfaceGrip)
        {
            float v = M.Clamp(commandSpeed, -0.5f * s.MaxGroundSpeed, s.MaxGroundSpeed);
            float res = Resistance(s, v > 0f ? depthAhead : 0f, density, v >= 0f ? gradeRad : -gradeRad);
            float tr = Traction(s, surfaceGrip, gradeRad);
            bool slip = res > tr;
            if (slip) v *= M.Clamp(tr / M.Max(res, 1f), 0f, 1f);
            return new DriveResult { GroundSpeed = v, ResistanceN = res, TractionN = tr, Slipping = slip, SnowAhead = depthAhead > 0.02f };
        }

        /// <summary>
        /// Power demand (W) at a given rpm: cutting, throwing (kinetic, ∝ rpm²), driving, idle.
        /// </summary>
        public static float PowerDemand(in MachineStats s, float massRate, float density, float rpm,
            float resistanceN, float groundSpeed)
        {
            float vExit = s.ExitSpeed * rpm;
            float cut = massRate * SnowFormulas.CuttingEnergy(density, s.StageEfficiency);
            float kinetic = massRate * vExit * vExit / (2f * ThrowEfficiency);
            float drive = s.Drive == MachineDrive.Push || s.HybridDrive ? 0f : resistanceN * M.Abs(groundSpeed);
            return cut + kinetic + drive + s.IdlePowerW;
        }

        /// <summary>Full-throttle power at an rpm fraction: falls with rpm, with 20% torque backup.</summary>
        public static float AvailablePower(in MachineStats s, float rpm) => s.PowerW * rpm * (1.2f - 0.2f * rpm);

        /// <summary>Snow the impeller can process per second (kg/s). Flow and fill both fall with rpm.</summary>
        public static float ImpellerCapacity(in MachineStats s, float rpm) => s.NominalMassRate * 1.6f * rpm * rpm;

        /// <summary>
        /// Steady-state rpm while `feedRate` kg/s of snow is waiting to be processed. The governor
        /// holds rated rpm while it can; past that the engine lugs: rpm drops, the impeller
        /// processes less (the rest backs up in the housing) and throws slower. Scans down from
        /// rated rpm for the highest speed the engine can sustain. Returns 0 if none: a stall.
        /// </summary>
        public static float SteadyRpm(in MachineStats s, float feedRate, float density, float resistanceN, float groundSpeed)
        {
            for (int k = 0; k <= 30; k++)
            {
                float r = 1f - 0.02f * k;
                float processed = M.Min(feedRate, ImpellerCapacity(s, r));
                if (AvailablePower(s, r) >= PowerDemand(s, processed, density, r, resistanceN, groundSpeed)) return r;
            }
            return 0f;
        }
    }
}
