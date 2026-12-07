using SnowSim.Core.Machine;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Throw
{
    /// <summary>Turns chute settings and snow type into a launch and a landing spread.</summary>
    public static class ThrowModel
    {
        /// <summary>Drag constant of light powder clumps (1/m).</summary>
        public const float PowderDrag = 0.085f;
        /// <summary>Drag constant of wet, heavy clumps (1/m).</summary>
        public const float WetDrag = 0.035f;
        /// <summary>Stream mass rate (kg/s) at which the jet's own cohesion halves the drag.</summary>
        public const float CohesionRate = 12f;

        /// <summary>
        /// Effective drag constant. Powder breaks up and slows fast (and drifts on the wind); wet
        /// snow flies in heavy clumps; a fat stream shields itself and carries further.
        /// </summary>
        public static float Drag(float density, float airTempC, float massRate)
        {
            float wet = M.Max(M.InvLerp(90f, 320f, density), 0.5f * M.InvLerp(-3f, 0f, airTempC));
            float k = M.Lerp(PowderDrag, WetDrag, M.Clamp01(wet));
            return k / (1f + M.Max(massRate, 0f) / CohesionRate);
        }

        /// <summary>Chute exit position in world space (Y up). groundY is the ground under the machine.</summary>
        public static Float3 ExitPoint(in MachinePose pose, in MachineStats s, float groundY)
        {
            Float2 p = pose.ToWorld(0f, 0.5f * s.HousingDepth);
            return new Float3(p.x, groundY + s.ChuteExitHeight, p.y);
        }

        public static Float3 LaunchVelocity(in MachinePose pose, in MachineStats s, float exitSpeed)
        {
            float pitch = M.Clamp(pose.Deflector, s.DeflectorMinRad, s.DeflectorMaxRad);
            Float2 d = pose.ThrowDirection;
            float h = exitSpeed * M.Cos(pitch);
            return new Float3(d.x * h, exitSpeed * M.Sin(pitch), d.y * h);
        }

        /// <summary>
        /// Landing spread (1σ, m) along and across the throw. Grows with flight time; powder fans
        /// out more than wet snow; gusty wind adds scatter.
        /// </summary>
        public static Float2 Spread(float flightTime, float density, float windSpeed)
        {
            float loose = 1f - M.InvLerp(90f, 320f, density);
            float along = 0.12f + flightTime * (0.15f + 0.25f * loose) + 0.02f * windSpeed;
            float across = 0.08f + flightTime * (0.08f + 0.15f * loose) + 0.03f * windSpeed;
            return new Float2(along, across);
        }

        /// <summary>Throw distance on flat ground at nominal load — the number the shop shows.</summary>
        public static float NominalRange(in MachineStats s, float density, float airTempC, float pitchRad)
        {
            float rate = s.NominalMassRate;
            float exit = s.ExitSpeed * (1f - 0.25f * 0.625f);
            return Ballistics.Range(exit, pitchRad, s.ChuteExitHeight, Drag(density, airTempC, rate), 0f);
        }
    }
}
