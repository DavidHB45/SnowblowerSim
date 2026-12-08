using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    public static partial class DistrictGenerator
    {
        private static readonly string[] Businesses =
        {
            "Medical Center", "Grocery", "Office Park", "Library", "Fitness Club", "Clinic", "Bank Branch", "School",
        };

        /// <summary>
        /// One commercial property: a parking lot with islands, light poles and staff cars, a
        /// sidewalk along the building, and a designated snow storage corner.
        /// </summary>
        public static District Commercial(string name, float distanceKm, ref ushort nextLotId, ref Rng rng) =>
            Commercial(name, distanceKm, ref nextLotId, ref rng, DistrictKind.Commercial, 50f, 70f, 38f, 50f, null);

        /// <summary>The regional airport's apron: the only place the MB4 makes sense.</summary>
        public static District Airport(string name, float distanceKm, ref ushort nextLotId, ref Rng rng) =>
            Commercial(name, distanceKm, ref nextLotId, ref rng, DistrictKind.Airport, 160f, 200f, 90f, 110f, "Regional Airport apron");

        private static District Commercial(string name, float distanceKm, ref ushort nextLotId, ref Rng rng,
            DistrictKind kind, float wMin, float wMax, float dMin, float dMax, string? property)
        {
            var d = new District { Name = name, Kind = kind, DistanceKm = distanceKm };
            ushort id = nextLotId++;
            float w = rng.Range(wMin, wMax), depth = rng.Range(dMin, dMax);
            bool islands = kind == DistrictKind.Commercial;
            const float half = 5f, curb = 0.15f;
            float y0 = half + curb, yWalk = y0 + depth, yBuild = yWalk + 3f;
            float ex0 = 0.5f * w - 4f, ex1 = 0.5f * w + 4f;

            void F(FeatureKind k, SurfaceType s, float ax, float ay, float bx, float by, int layer, bool solid = false, float h = curb) =>
                d.Features.Add(new Feature { Kind = k, Surface = s, Rect = OrientedRect.FromMinMax(ax, ay, bx, by), LotId = id, Layer = layer, Solid = solid, Height = h });

            F(FeatureKind.Curb, SurfaceType.Concrete, -2f, half, ex0, y0, 1);
            F(FeatureKind.Curb, SurfaceType.Concrete, ex1, half, w + 2f, y0, 1);
            d.Features.Add(new Feature { Kind = FeatureKind.Apron, Surface = SurfaceType.Asphalt, LotId = id, Layer = 2,
                Rect = OrientedRect.FromMinMax(ex0, half, ex1, y0), Height = 0f, Rise = curb });
            F(FeatureKind.ParkingLot, SurfaceType.Asphalt, 0f, y0, w, yWalk, 2);
            F(FeatureKind.Lawn, SurfaceType.Lawn, -2f, y0, 0f, yBuild, 2);
            F(FeatureKind.Lawn, SurfaceType.Lawn, w, y0, w + 2f, yBuild, 2);
            F(FeatureKind.Sidewalk, SurfaceType.Concrete, 0f, yWalk, w, yBuild, 3);
            F(FeatureKind.Storefront, SurfaceType.None, 0f, yBuild, w, yBuild + 15f, 10, solid: true);
            F(FeatureKind.SnowStorage, SurfaceType.Asphalt, 0f, y0, 10f, y0 + 10f, 4);

            for (float iy = y0 + 14f; islands && iy < yWalk - 8f; iy += 15f)
            {
                F(FeatureKind.ParkingIsland, SurfaceType.Lawn, 12f, iy, w - 12f, iy + 2f, 5, h: curb + 0.15f);
                for (float px = 14f; px < w - 13f; px += 15f)
                    F(FeatureKind.LightPole, SurfaceType.None, px - 0.2f, iy + 0.8f, px + 0.2f, iy + 1.2f, 10, solid: true);
            }
            int cars = rng.Range(2, 6);
            for (int c = 0; c < cars; c++)
            {
                float cx = rng.Range(14f, w - 4f), cy = yWalk - 3.5f;
                F(FeatureKind.Car, SurfaceType.None, cx - 1.2f, cy - 2.4f, cx + 1.2f, cy + 2.4f, 10, solid: true);
            }

            var lot = new Lot
            {
                Id = id, Kind = LotKind.Commercial, StreetSide = 1, ValueTier = 3,
                Address = property != null ? $"{name} {property}" : $"{name} {Businesses[rng.Range(0, Businesses.Length)]}",
                Bounds = OrientedRect.FromMinMax(-2f, half, w + 2f, yBuild + 15f),
                DrivewayWidth = ex1 - ex0, DrivewayLength = depth, DrivewaySurface = SurfaceType.Asphalt,
                DoorPosition = new Float2(0.5f * w, yBuild), WalkWidth = 3f, HasCar = cars > 0,
            };
            if (rng.Chance(0.5f)) lot.Hazards.Add(new HazardPlacement { Kind = Machine.HazardKind.IceChunk,
                Position = new Float2(0.5f * w, y0 + 1f) });
            d.Lots.Add(lot);

            var road = OrientedRect.FromMinMax(-10f, -half, w + 10f, half);
            d.Features.Add(new Feature { Kind = FeatureKind.Street, Surface = SurfaceType.Asphalt, Rect = road });
            d.Streets.Add(road);
            d.Bounds = OrientedRect.FromMinMax(-10f, -half, w + 10f, yBuild + 15f);
            return d;
        }
    }
}
