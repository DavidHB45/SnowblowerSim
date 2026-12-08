using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Machine
{
    /// <summary>Result of one engine/impeller tick.</summary>
    public struct ThrowOutput
    {
        /// <summary>Snow leaving the chute this tick (kg).</summary>
        public float ThrownKg;
        /// <summary>Actual chute exit speed (m/s).</summary>
        public float ExitSpeed;
        /// <summary>Power the engine was asked for (W).</summary>
        public float DemandW;
        public bool Stalled;
        public bool Clogged;
    }

    public static partial class MachineDynamics
    {
        /// <summary>
        /// Advance engine rpm, housing fill, throw, clog and fuel by dt. intakeKg is the snow the
        /// intake sweep took this tick (already limited to free housing space).
        /// </summary>
        public static ThrowOutput Step(ref MachineState st, in MachineStats s, float intakeKg, float density,
            float airTempC, in DriveResult drive, float dt)
        {
            var o = new ThrowOutput();
            if (!st.EngineOn || dt <= 0f) return o;

            // Fresh intake sets the load; a backlog in the housing is worked off at whatever rate
            // the power allows (below), so it slows the throw but doesn't by itself stall the engine.
            float massIn = intakeKg / dt;
            float target = SteadyRpm(s, massIn, density, drive.ResistanceN, drive.GroundSpeed);
            // A packed-full housing still being shoved into snow chokes the rotor.
            bool choked = st.HousingKg >= 0.98f * s.HousingCapacityKg && drive.SnowAhead && drive.GroundSpeed > 0.05f;
            if (choked) target *= 0.3f;
            st.Rpm += (target - st.Rpm) * M.Min(1f, dt / RpmTimeConstant);
            if (st.Rpm < StallRpm)
            {
                st.EngineOn = false;
                st.Rpm = 0f;
                st.HousingKg += intakeKg;
                o.Stalled = true;
                return o;
            }

            float capacity = M.Min(ImpellerCapacity(s, st.Rpm), PowerLimitedRate(s, density, st.Rpm, drive));
            st.HousingKg += intakeKg;
            if (st.Clog < 1f)
            {
                o.ThrownKg = M.Min(st.HousingKg, capacity * dt);
                st.HousingKg -= o.ThrownKg;
            }
            float outRate = o.ThrownKg / dt;
            o.ExitSpeed = s.ExitSpeed * st.Rpm * (1f - 0.25f * M.Clamp01(outRate / M.Max(capacity, 1e-3f)));
            o.Clogged = st.Clog >= 1f;

            st.Clog = M.Clamp01(st.Clog + ClogRate(s, outRate, massIn, density, airTempC, o.ExitSpeed, st.Rpm) * dt);

            o.DemandW = PowerDemand(s, outRate, density, st.Rpm, drive.ResistanceN, drive.GroundSpeed);
            st.FuelL -= FuelRate(s, M.Min(o.DemandW, s.PowerW)) * dt;
            st.HoursRun += dt / 3600f;
            if (st.FuelL <= 0f) { st.FuelL = 0f; st.EngineOn = false; st.Rpm = 0f; }
            return o;
        }

        /// <summary>Snow (kg/s) the engine can cut and throw at this rpm with what's left after driving and idle.</summary>
        public static float PowerLimitedRate(in MachineStats s, float density, float rpm, in DriveResult drive)
        {
            float spare = AvailablePower(s, rpm) - s.IdlePowerW - (s.Drive == MachineDrive.Push || s.HybridDrive ? 0f : drive.ResistanceN * M.Abs(drive.GroundSpeed));
            float v = s.ExitSpeed * rpm;
            float perKg = SnowFormulas.CuttingEnergy(density, s.StageEfficiency) + v * v / (2f * ThrowEfficiency);
            return M.Max(0f, spare) / perKg;
        }

        /// <summary>
        /// Clog build-up per second. Wet, dense snow near freezing sticks to the chute, worst when
        /// the impeller is lugging and the stream is slow. A free-running impeller clears itself.
        /// </summary>
        public static float ClogRate(in MachineStats s, float outRate, float inRate, float density,
            float airTempC, float exitSpeed, float rpm)
        {
            float wet = M.InvLerp(-2f, 0.5f, airTempC) * M.InvLerp(200f, 380f, density);
            float slow = M.Max(0f, 1f - exitSpeed / (0.8f * s.ExitSpeed));
            float build = s.ClogFactor * wet * (outRate / M.Max(s.NominalMassRate, 1e-3f)) * (0.02f + 0.5f * slow);
            float clean = inRate < 0.1f * s.NominalMassRate && rpm > 0.9f ? 0.05f : 0f;
            return build - clean;
        }

        /// <summary>Fuel burn (L/s) at a power output (W). Gasoline 0.74 kg/L.</summary>
        public static float FuelRate(in MachineStats s, float powerW) => powerW / 1000f * s.Bsfc / 3600f / 0.74f;

        /// <summary>Operator clears the chute with the clean-out tool. Intake must be disengaged.</summary>
        public static bool ClearClog(ref MachineState st, in MachineStats s, bool intakeEngaged, float dt)
        {
            if (intakeEngaged) return false;
            st.Clog = M.Max(0f, st.Clog - dt / s.ClogClearTime);
            return true;
        }

        public static bool Restart(ref MachineState st)
        {
            if (st.EngineOn || st.FuelL <= 0f) return false;
            st.EngineOn = true;
            st.Rpm = 0.6f;
            return true;
        }

        /// <summary>Free housing space (kg) the intake may fill this tick.</summary>
        public static float HousingSpace(in MachineState st, in MachineStats s) =>
            st.Clog >= 1f || !st.EngineOn ? 0f : M.Max(0f, s.HousingCapacityKg - st.HousingKg);
    }
}
