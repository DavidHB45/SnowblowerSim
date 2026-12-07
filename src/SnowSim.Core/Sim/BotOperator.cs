using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.World;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// A scripted operator that clears a rectangle in up-and-back lanes: re-aims the chute with
    /// the aim assist, feathers the drive when the engine lugs, clears clogs and restarts after
    /// stalls. Used by headless tests, attract-mode demos, and as a reference for crew AI.
    /// The rectangle's long axis must run along world Y (driveways do).
    /// </summary>
    public static class BotOperator
    {
        public const float CruiseSpeed = 0.6f;
        public const float ReaimSeconds = 0.5f;

        /// <summary>Clear `area`. Returns seconds worked. `runner` (optional) keeps the storm going meanwhile.</summary>
        public static float ClearRect(SnowGrid g, byte[] zones, MachineRig rig, OrientedRect area, float dt,
            float maxSeconds, StormRunner? runner = null, Conditions? fixedWx = null)
        {
            var s = rig.Stats;
            float laneW = 0.85f * s.ClearingWidth;
            float x0 = area.MinX + 0.5f * s.ClearingWidth, x1 = area.MaxX - 0.5f * s.ClearingWidth;
            int lanes = M.Max(1, (int)System.Math.Ceiling((x1 - x0) / laneW) + 1);
            float t = 0f, sinceAim = ReaimSeconds, sinceWeather = 0f;
            for (int lane = 0; lane < lanes && t < maxSeconds; lane++)
            {
                float x = lanes == 1 ? 0.5f * (area.MinX + area.MaxX) : M.Lerp(x0, x1, lane / (float)(lanes - 1));
                bool up = lane % 2 == 0;
                rig.Pose.Position = new Float2(x, up ? area.MinY - 0.3f : area.MaxY + 0.3f);
                rig.Pose.Heading = up ? 0f : M.Pi;
                rig.DepthAhead = 0f;
                sinceAim = ReaimSeconds; // turned around: re-aim before the first throw
                while (t < maxSeconds)
                {
                    float reach = up ? rig.Pose.Position.y + s.HousingDepth - area.MaxY : area.MinY - (rig.Pose.Position.y - s.HousingDepth);
                    if (reach >= 0.05f) break;
                    var wx = fixedWx ?? runner?.ConditionsNow ?? default;
                    if (!rig.State.EngineOn) { Recover(g, rig, dt); t += dt; continue; }
                    if (rig.State.Clog >= 0.9f) { MachineDynamics.ClearClog(ref rig.State, s, false, dt); t += dt; continue; }
                    if ((sinceAim += dt) >= ReaimSeconds)
                    {
                        float rho = rig.DensityAhead > 0f ? rig.DensityAhead : 150f;
                        ThrowPlanner.BestAim(g, zones, rig, rho, wx, out float yaw, out float defl);
                        rig.Pose.ChuteYaw = yaw;
                        rig.Pose.Deflector = defl;
                        sinceAim = 0f;
                    }
                    // Feather: ease off as rpm sags, stop and let the housing empty when it backs up.
                    float ease = M.InvLerp(0.8f, 0.95f, rig.State.Rpm) * (1f - M.InvLerp(0.3f, 0.6f, rig.State.HousingKg / s.HousingCapacityKg));
                    var input = new OperatorInput
                    {
                        DriveSpeed = CruiseSpeed * ease,
                        IntakeEngaged = true, ChuteYawTarget = rig.Pose.ChuteYaw, DeflectorTarget = rig.Pose.Deflector,
                    };
                    MachineTick.Run(g, rig, input, wx, dt);
                    t += dt;
                    if (runner != null && (sinceWeather += dt) >= 60f) { runner.Advance(sinceWeather / 3600f); sinceWeather = 0f; }
                }
            }
            return t;
        }

        /// <summary>Stalled: disengage, clear the chute, pull the cord.</summary>
        private static void Recover(SnowGrid g, MachineRig rig, float dt)
        {
            if (rig.State.Clog > 0f) { MachineDynamics.ClearClog(ref rig.State, rig.Stats, false, dt); return; }
            // Dig the packed snow out of the housing and drop it in front of the machine.
            float kg = 0.5f * rig.State.HousingKg;
            rig.State.HousingKg -= kg;
            g.WorldToCell(rig.Pose.ToWorld(0f, rig.Stats.HousingDepth + 0.2f), out int x, out int y);
            if (g.InBounds(x, y)) g.AddSnow(g.Index(x, y), kg / (g.CellSize * g.CellSize), 350f);
            else rig.Tally.OffGridKg += kg;
            MachineDynamics.Restart(ref rig.State);
        }
    }
}
