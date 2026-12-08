using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    /// <summary>Ground material. Values are stable (stored per grid cell; melt heat keyed on 1–4).</summary>
    public enum SurfaceType : byte { None = 0, Asphalt = 1, Concrete = 2, Pavers = 3, Gravel = 4, Lawn = 5, Bed = 6, Soil = 7 }

    /// <summary>What a cell is part of. Stored per grid cell; tallies of thrown snow key on it.</summary>
    public enum FeatureKind : byte
    {
        None = 0, Street = 1, Curb = 2, ParkStrip = 3, Sidewalk = 4, Driveway = 5, Apron = 6, Walkway = 7,
        Patio = 8, Lawn = 9, GardenBed = 10, House = 11, Garage = 12, Car = 13, Mailbox = 14, Tree = 15,
        Fence = 16, Hydrant = 17, ParkingLot = 18, ParkingIsland = 19, LightPole = 20, SnowStorage = 21,
        Storefront = 22, Shrub = 23, SidePath = 24,
    }

    /// <summary>Per-job meaning of a cell.</summary>
    public enum ZoneClass : byte
    {
        Neutral = 0,
        /// <summary>The client is paying for this to be clear.</summary>
        MustClear = 1,
        /// <summary>Fine to throw snow here.</summary>
        ThrowOk = 2,
        /// <summary>Allowed but the client notices (beds, shrubs, their own walk before you clear it).</summary>
        ThrowAvoid = 3,
        /// <summary>Street, neighbors, public sidewalk, cars, buildings: complaints, fines, damage.</summary>
        NoThrow = 4,
    }

    /// <summary>Rectangle rotated about its center. Angle in radians, counter-clockwise from +X.</summary>
    public struct OrientedRect
    {
        public Float2 Center;
        public Float2 Half;
        public float Angle;

        public OrientedRect(Float2 center, Float2 half, float angle = 0f) { Center = center; Half = half; Angle = angle; }

        /// <summary>Axis-aligned rect from min/max corners.</summary>
        public static OrientedRect FromMinMax(float x0, float y0, float x1, float y1) =>
            new OrientedRect(new Float2(0.5f * (x0 + x1), 0.5f * (y0 + y1)), new Float2(0.5f * M.Abs(x1 - x0), 0.5f * M.Abs(y1 - y0)));

        public bool Contains(Float2 p)
        {
            Float2 d = M.Rotate(p - Center, -Angle);
            return d.x >= -Half.x && d.x <= Half.x && d.y >= -Half.y && d.y <= Half.y;
        }

        /// <summary>Local coordinate along the rect's own X axis, -Half.x..Half.x.</summary>
        public float LocalX(Float2 p) => M.Rotate(p - Center, -Angle).x;
        public float LocalY(Float2 p) => M.Rotate(p - Center, -Angle).y;

        public float Area => 4f * Half.x * Half.y;
        public float MinX => Center.x - BoundRadiusX;
        public float MaxX => Center.x + BoundRadiusX;
        public float MinY => Center.y - BoundRadiusY;
        public float MaxY => Center.y + BoundRadiusY;
        private float BoundRadiusX => M.Abs(M.Cos(Angle)) * Half.x + M.Abs(M.Sin(Angle)) * Half.y;
        private float BoundRadiusY => M.Abs(M.Sin(Angle)) * Half.x + M.Abs(M.Cos(Angle)) * Half.y;
    }

    /// <summary>One placed piece of the world.</summary>
    public sealed class Feature
    {
        public FeatureKind Kind;
        public SurfaceType Surface;
        public OrientedRect Rect;
        /// <summary>Lot this belongs to (public sidewalk/apron segments take the adjacent lot's id; 0 = none).</summary>
        public ushort LotId;
        /// <summary>Ground height at the rect's -Y edge (m).</summary>
        public float Height;
        /// <summary>Height gain across the rect toward +Y local (m), for sloped driveways and aprons.</summary>
        public float Rise;
        public bool Solid;
        /// <summary>Draw order: higher wins where features overlap.</summary>
        public int Layer;

        public float HeightAt(Float2 p) =>
            Rise == 0f ? Height : Height + Rise * M.Clamp01((Rect.LocalY(p) + Rect.Half.y) / M.Max(2f * Rect.Half.y, 1e-3f));
    }
}
