using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Throw;
using SnowSim.Core.World;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// Predicts where the stream will land and picks a good chute setting. Unity uses Predict
    /// for the on-ground landing preview; BestAim is the aim assist (and the test bot's brain).
    /// </summary>
    public static class ThrowPlanner
    {
        public static Float2 Predict(SnowGrid g, in MachinePose pose, in MachineStats s, float exitSpeed,
            float density, in Conditions wx, float massRate) => Predict(g, pose, s, exitSpeed, density, wx, massRate, out _);

        public static Float2 Predict(SnowGrid g, in MachinePose pose, in MachineStats s, float exitSpeed,
            float density, in Conditions wx, float massRate, out float flightTime)
        {
            float groundY = MachineTick.GroundAt(g, pose.Position);
            Float3 start = ThrowModel.ExitPoint(pose, s, groundY);
            Float3 v = ThrowModel.LaunchVelocity(pose, s, exitSpeed);
            float k = ThrowModel.Drag(density, wx.AirTempC, massRate);
            Float3 land = Ballistics.Simulate(start, v, new Float3(wx.Wind.x, 0f, wx.Wind.y), k, groundY, out flightTime);
            return new Float2(land.x, land.z);
        }

        /// <summary>Desirability of snow landing at one point for this job.</summary>
        public static float CellScore(SnowGrid g, byte[] zones, Float2 p)
        {
            g.WorldToCell(p, out int x, out int y);
            if (!g.InBounds(x, y)) return -5f;
            int i = g.Index(x, y);
            switch ((ZoneClass)zones[i])
            {
                case ZoneClass.ThrowOk: return 3f - M.Min(1.5f, 2f * g.Depth[i]); // spread the piles
                case ZoneClass.Neutral: return 1f;
                case ZoneClass.ThrowAvoid: return 0f;
                // Onto ground still to be cleared: double handling, but legal. Onto cleared ground: undoing work.
                case ZoneClass.MustClear: return g.Depth[i] > SnowGrid.ClearDepth ? -0.5f : -3f;
                default: return -25f; // street, neighbors, public sidewalk, cars, buildings
            }
        }

        /// <summary>
        /// Score a landing over its spray footprint (center and ±1.8σ along and across), with a
        /// penalty for piling within a meter of must-clear ground (it slumps back).
        /// </summary>
        public static float Score(SnowGrid g, byte[] zones, Float2 p, Float2 dir, Float2 sigma)
        {
            float len = Float2.Length(dir);
            Float2 a = len > 1e-4f ? dir * (1f / len) : new Float2(0f, 1f), c = new Float2(a.y, -a.x);
            float s = 2f * CellScore(g, zones, p)
                + CellScore(g, zones, p + a * (1.8f * sigma.x)) + CellScore(g, zones, p - a * (1.8f * sigma.x))
                + CellScore(g, zones, p + c * (1.8f * sigma.y)) + CellScore(g, zones, p - c * (1.8f * sigma.y));
            s /= 6f;
            for (int k = 0; k < 4; k++)
            {
                Float2 q = p + M.Rotate(new Float2(1f, 0f), k * 0.5f * M.Pi);
                g.WorldToCell(q, out int x, out int y);
                if (g.InBounds(x, y) && zones[g.Index(x, y)] == (byte)ZoneClass.MustClear) { s -= 1.5f; break; }
            }
            return s;
        }

        /// <summary>
        /// Try chute yaws (every 15°) and three deflector angles; return the best-scoring aim.
        /// Small preference for staying near the current aim (cranking the chute takes time).
        /// </summary>
        public static void BestAim(SnowGrid g, byte[] zones, MachineRig rig, float density, in Conditions wx,
            out float yaw, out float deflector)
        {
            var s = rig.Stats;
            float exit = rig.LastExitSpeed > 0.5f * s.ExitSpeed ? rig.LastExitSpeed : 0.9f * s.ExitSpeed;
            float rate = s.NominalMassRate * 0.5f;
            float bestScore = float.MinValue;
            yaw = rig.Pose.ChuteYaw;
            deflector = rig.Pose.Deflector;
            float[] pitches = { 25f * M.Deg2Rad, 38f * M.Deg2Rad, 50f * M.Deg2Rad };
            for (int a = -10; a <= 10; a++)
            {
                float candYaw = a * 15f * M.Deg2Rad;
                foreach (float pitch in pitches)
                {
                    var pose = rig.Pose;
                    pose.ChuteYaw = candYaw;
                    pose.Deflector = pitch;
                    Float2 land = Predict(g, pose, s, exit, density, wx, rate, out float flight);
                    Float2 sigma = ThrowModel.Spread(flight, density, Float2.Length(wx.Wind));
                    float sc = Score(g, zones, land, land - pose.Position, sigma);
                    sc -= 0.08f * M.Abs(candYaw - rig.Pose.ChuteYaw);
                    if (sc > bestScore) { bestScore = sc; yaw = candYaw; deflector = pitch; }
                }
            }
        }
    }
}
