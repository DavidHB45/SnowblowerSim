using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    public static partial class DistrictGenerator
    {
        private static readonly string[] Shops =
        {
            "Bakery", "Hardware", "Pharmacy", "Diner", "Bookshop", "Barber", "Florist", "Bank", "Cafe", "Outfitter",
            "Pizza", "Dentist",
        };

        /// <summary>
        /// Main street: storefronts on both sides, 3.5 m sidewalks. Each shop pays to have its
        /// frontage clear by opening. A 0.8 m strip along the curb is the only legal place for snow.
        /// </summary>
        public static District Downtown(string name, int shopsPerSide, float distanceKm, ref ushort nextLotId, ref Rng rng)
        {
            var d = new District { Name = name, Kind = DistrictKind.Downtown, DistanceKm = distanceKm };
            const float half = 6f, curb = 0.15f, storage = 0.8f, walk = 3.5f;
            float yBuild = half + curb + walk, length = 0f;
            for (int side = 1; side >= -1; side -= 2)
            {
                float x = 0f;
                for (int i = 0; i < shopsPerSide; i++)
                {
                    float w = rng.Range(6f, 14f);
                    ushort id = nextLotId++;
                    var lot = new Lot
                    {
                        Id = id, Kind = LotKind.Storefront, StreetSide = side, ValueTier = 2,
                        Address = $"{200 + 2 * i + (side > 0 ? 0 : 1)} Main St ({Shops[rng.Range(0, Shops.Length)]})",
                        Bounds = Flip(OrientedRect.FromMinMax(x, half, x + w, yBuild + 12f), side),
                        DoorPosition = new Float2(x + 0.5f * w, side * yBuild), WalkWidth = walk,
                    };
                    Add(d, FeatureKind.Curb, SurfaceType.Concrete, x, half, x + w, half + curb, id, 1, side, curb);
                    Add(d, FeatureKind.SnowStorage, SurfaceType.Concrete, x, half + curb, x + w, half + curb + storage, id, 3, side, curb);
                    Add(d, FeatureKind.Sidewalk, SurfaceType.Concrete, x, half + curb + storage, x + w, yBuild, id, 2, side, curb);
                    Add(d, FeatureKind.Storefront, SurfaceType.None, x, yBuild, x + w, yBuild + 12f, id, 10, side, curb, solid: true);
                    if (rng.Chance(0.4f))
                    {
                        float px = x + rng.Range(1f, w - 1f);
                        Add(d, FeatureKind.LightPole, SurfaceType.None, px - 0.15f, half + curb + 0.3f, px + 0.15f, half + curb + 0.6f, id, 11, side, curb, solid: true);
                    }
                    if (rng.Chance(0.25f)) lot.Hazards.Add(new HazardPlacement { Kind = Machine.HazardKind.IceChunk,
                        Position = new Float2(x + rng.Range(1f, w - 1f), side * (half + curb + storage + 0.5f)) });
                    d.Lots.Add(lot);
                    x += w;
                }
                length = M.Max(length, x);
            }
            var road = OrientedRect.FromMinMax(0f, -half, length, half);
            d.Features.Add(new Feature { Kind = FeatureKind.Street, Surface = SurfaceType.Asphalt, Rect = road });
            d.Streets.Add(road);
            d.Bounds = OrientedRect.FromMinMax(0f, -yBuild - 12f, length, yBuild + 12f);
            return d;
        }

        private static OrientedRect Flip(OrientedRect r, int side) =>
            side > 0 ? r : new OrientedRect(new Float2(r.Center.x, -r.Center.y), r.Half, -r.Angle);

        private static void Add(District d, FeatureKind k, SurfaceType s, float x0, float y0, float x1, float y1, ushort lot,
            int layer, int side, float height, bool solid = false)
        {
            d.Features.Add(new Feature
            {
                Kind = k, Surface = s, Rect = Flip(OrientedRect.FromMinMax(x0, y0, x1, y1), side), LotId = lot,
                Layer = layer, Height = height, Solid = solid,
            });
        }
    }
}
