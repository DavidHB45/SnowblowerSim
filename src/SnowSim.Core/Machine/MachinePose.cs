using SnowSim.Core.Maths;

namespace SnowSim.Core.Machine
{
    /// <summary>
    /// Where the machine is. Position is the housing rear-center on the ground (world XZ).
    /// Heading 0 faces +Z; positive heading turns toward +X. ChuteYaw is relative to heading
    /// (0 = straight ahead, +π/2 = to the right). Deflector is the launch pitch above horizontal.
    /// </summary>
    public struct MachinePose
    {
        public Float2 Position;
        public float Heading;
        public float ChuteYaw;
        public float Deflector;

        public Float2 Forward => new Float2(M.Sin(Heading), M.Cos(Heading));
        public Float2 Right => new Float2(M.Cos(Heading), -M.Sin(Heading));

        /// <summary>Local (lateral x, forward z) → world XZ.</summary>
        public Float2 ToWorld(float lateral, float forward) => Position + Right * lateral + Forward * forward;

        /// <summary>World horizontal direction of the throw.</summary>
        public Float2 ThrowDirection => new Float2(M.Sin(Heading + ChuteYaw), M.Cos(Heading + ChuteYaw));

        public MachinePose Advance(float distance)
        {
            var p = this;
            p.Position = Position + Forward * distance;
            return p;
        }
    }
}
