namespace SnowSim.Core.World
{
    /// <summary>Dimensions of a residential street. Tuning data.</summary>
    public sealed class StreetStyle
    {
        public float StreetHalfWidth { get; init; } = 4.5f;
        public float CurbHeight { get; init; } = 0.15f;
        public float CurbWidth { get; init; } = 0.15f;
        public float ParkStripWidth { get; init; } = 1.5f;
        public float SidewalkWidth { get; init; } = 1.5f;
        public bool HasSidewalk { get; init; } = true;
        public float FrontageMin { get; init; } = 15f;
        public float FrontageMax { get; init; } = 22f;
        public float DepthMin { get; init; } = 32f;
        public float DepthMax { get; init; } = 36f;
        public float SetbackMin { get; init; } = 7f;
        public float SetbackMax { get; init; } = 10f;
        public float GradeMin { get; init; } = 0f;
        public float GradeMax { get; init; } = 0.03f;
        public float GravelChance { get; init; } = 0.1f;
        public float CarChance { get; init; } = 0.35f;
        public float DoubleDrivewayChance { get; init; } = 0.55f;
        public float SidePathChance { get; init; } = 0.4f;

        public static readonly StreetStyle Suburban = new StreetStyle();

        public static readonly StreetStyle Hillside = new StreetStyle
        {
            StreetHalfWidth = 3.5f, ParkStripWidth = 0f, HasSidewalk = false,
            FrontageMin = 20f, FrontageMax = 30f, DepthMin = 45f, DepthMax = 60f,
            SetbackMin = 12f, SetbackMax = 28f, GradeMin = 0.05f, GradeMax = 0.15f,
            GravelChance = 0.4f, CarChance = 0.25f, DoubleDrivewayChance = 0.35f, SidePathChance = 0.2f,
        };

        /// <summary>Distance from the street centerline to the front lot line.</summary>
        public float LotFrontY => StreetHalfWidth + CurbWidth + ParkStripWidth + (HasSidewalk ? SidewalkWidth : 0f);
    }
}
