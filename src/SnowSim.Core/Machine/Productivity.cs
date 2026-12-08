using SnowSim.Core.Maths;

namespace SnowSim.Core.Machine
{
    /// <summary>How fast a machine clears area in given snow — for crews, bids and the shop.</summary>
    public static class Productivity
    {
        /// <summary>Share of time actually cutting full-width (turns, overlap, edges, cleanup).</summary>
        public const float FieldEfficiency = 0.6f;

        /// <summary>Fastest ground speed (m/s) holding ≥ 85% rpm without wheel slip, in uniform snow.</summary>
        public static float SustainableSpeed(in MachineStats s, float depthM, float density)
        {
            float cut = M.Max(0f, M.Min(depthM, s.CollapseHeight) - s.ResidualDepth);
            float best = 0.05f;
            for (int k = 1; k <= 80; k++)
            {
                float v = s.MaxGroundSpeed * k / 80f;
                float rate = s.ClearingWidth * cut * v * density;
                float res = MachineDynamics.Resistance(s, depthM, density, 0f);
                if (res > MachineDynamics.Traction(s, 1f, 0f)) break;
                float rpm = MachineDynamics.SteadyRpm(s, rate, density, res, v);
                if (rpm < 0.85f || rate > MachineDynamics.ImpellerCapacity(s, rpm)) break; // or it backs up
                best = v;
            }
            return best;
        }

        /// <summary>Area cleared per minute (m²/min). Snow deeper than the collapse height takes extra passes.</summary>
        public static float AreaPerMinute(in MachineStats s, float depthM, float density)
        {
            float v = SustainableSpeed(s, depthM, density);
            int passes = depthM > s.CollapseHeight ? (int)System.Math.Ceiling(depthM / s.CollapseHeight) : 1;
            return s.ClearingWidth * v * 60f * FieldEfficiency / passes;
        }
    }
}
