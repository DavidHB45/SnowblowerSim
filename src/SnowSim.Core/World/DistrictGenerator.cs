using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    /// <summary>Residential streets: a straight street along X with lots on both sides.</summary>
    public static partial class DistrictGenerator
    {
        private static readonly string[] StreetNames =
        {
            "Maple Ave", "Birch Ln", "Juniper Ct", "Alder St", "Cedar Way", "Willow Dr", "Aspen Rd", "Hawthorn Pl",
            "Spruce St", "Linden Ave", "Larch Ln", "Sycamore Dr",
        };

        /// <summary>Generate a residential street with roughly `lotsPerSide` lots on each side.</summary>
        public static District Residential(string name, DistrictKind kind, int lotsPerSide, float distanceKm,
            ref ushort nextLotId, ref Rng rng)
        {
            var st = kind == DistrictKind.Hillside ? StreetStyle.Hillside : StreetStyle.Suburban;
            var d = new District { Name = name, Kind = kind, DistanceKm = distanceKm };
            string street = StreetNames[rng.Range(0, StreetNames.Length)];

            float maxY = 0f, length = 0f;
            for (int side = 1; side >= -1; side -= 2)
            {
                float x = 0f;
                for (int i = 0; i < lotsPerSide; i++)
                {
                    float w = rng.Range(st.FrontageMin, st.FrontageMax);
                    int number = 100 + 4 * i + (side > 0 ? 0 : 1);
                    var lot = LotBuilder.Build(d, st, nextLotId++, x, x + w, side, $"{number} {street}", ref rng);
                    maxY = M.Max(maxY, lot.Bounds.Half.y * 2f + st.LotFrontY);
                    x += w;
                }
                length = M.Max(length, x);
            }

            var road = OrientedRect.FromMinMax(0f, -st.StreetHalfWidth, length, st.StreetHalfWidth);
            d.Features.Add(new Feature { Kind = FeatureKind.Street, Surface = SurfaceType.Asphalt, Rect = road, Layer = 0 });
            d.Streets.Add(road);
            d.Bounds = OrientedRect.FromMinMax(0f, -maxY, length, maxY);
            return d;
        }
    }
}
