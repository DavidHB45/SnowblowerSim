namespace SnowSim.Core.Data
{
    /// <summary>
    /// Physical dimensions of a blower, in meters. Blittable so Burst jobs can take it.
    /// Frame: origin on the ground at the housing's rear-center, +Z forward (intake), +Y up.
    /// </summary>
    public readonly struct BlowerGeometry
    {
        public readonly float HousingWidth;
        public readonly float HousingHeight;
        public readonly float HousingDepth;
        public readonly float WheelDiameter;
        public readonly float HandlebarHeight;
        public readonly float HandleReach;
        public readonly float ChuteDiameter;
        public readonly float ChuteLength;

        public BlowerGeometry(float housingWidth, float housingHeight, float housingDepth,
            float wheelDiameter, float handlebarHeight, float handleReach,
            float chuteDiameter, float chuteLength)
        {
            HousingWidth = housingWidth;
            HousingHeight = housingHeight;
            HousingDepth = housingDepth;
            WheelDiameter = wheelDiameter;
            HandlebarHeight = handlebarHeight;
            HandleReach = handleReach;
            ChuteDiameter = chuteDiameter;
            ChuteLength = chuteLength;
        }

        /// <summary>
        /// Tier 1 starter: Westinghouse WSnow18D, 18 in corded-electric single-stage.
        /// Width, intake height and wheel size are the published specs; the rest is read off photos.
        /// </summary>
        public static readonly BlowerGeometry WSnow18D = new BlowerGeometry(
            housingWidth: 18f * 0.0254f,   // 18 in clearing width
            housingHeight: 10f * 0.0254f,  // 10 in intake height
            housingDepth: 0.30f,
            wheelDiameter: 6f * 0.0254f,   // 6 in wheels
            handlebarHeight: 0.95f,
            handleReach: 0.60f,
            chuteDiameter: 0.12f,
            chuteLength: 0.30f);

        /// <summary>
        /// Generic 22-inch single-stage from the September plan. Kept only so older code and tests
        /// still compile; new code uses <see cref="WSnow18D"/> or <see cref="MachineRoster"/>.
        /// </summary>
        public static readonly BlowerGeometry SingleStage22 = new BlowerGeometry(
            housingWidth: 0.56f,    // 22 in
            housingHeight: 0.30f,
            housingDepth: 0.40f,
            wheelDiameter: 0.20f,   // 8 in
            handlebarHeight: 1.00f,
            handleReach: 0.65f,     // handlebar distance behind the housing rear
            chuteDiameter: 0.15f,
            chuteLength: 0.35f);
    }
}
