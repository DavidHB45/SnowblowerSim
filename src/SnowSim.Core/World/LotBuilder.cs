using System.Collections.Generic;
using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    /// <summary>
    /// Builds one residential lot on the +Y side of a street running along X (frontage at
    /// y = style.LotFrontY), then mirrors it for the -Y side. District-local meters.
    /// </summary>
    public static partial class LotBuilder
    {
        public static Lot Build(District d, StreetStyle st, ushort id, float x0, float x1, int side, string address, ref Rng rng)
        {
            var f = new List<Feature>();
            float front = st.LotFrontY, depth = rng.Range(st.DepthMin, st.DepthMax);
            float grade = rng.Range(st.GradeMin, st.GradeMax);
            var lot = new Lot
            {
                Id = id, Kind = LotKind.Residential, Address = address, StreetSide = side,
                Bounds = OrientedRect.FromMinMax(x0, front, x1, front + depth),
                DrivewayGrade = grade, ValueTier = 1 + (rng.Chance(0.6f) ? 1 : 0) + (rng.Chance(0.2f) ? 1 : 0),
            };
            float H(float y) => st.CurbHeight + grade * (y - front);
            void Add(FeatureKind k, SurfaceType s, float ax, float ay, float bx, float by, int layer, bool solid = false, bool sloped = true)
            {
                var r = OrientedRect.FromMinMax(ax, ay, bx, by);
                f.Add(new Feature
                {
                    Kind = k, Surface = s, Rect = r, LotId = id, Layer = layer, Solid = solid,
                    Height = sloped ? H(r.MinY) : st.CurbHeight, Rise = sloped ? grade * (r.MaxY - r.MinY) : 0f,
                });
            }

            // Public strip in front of the lot: curb, park strip, sidewalk (credited to this lot).
            float curbOut = st.StreetHalfWidth, curbIn = curbOut + st.CurbWidth;
            Add(FeatureKind.Curb, SurfaceType.Concrete, x0, curbOut, x1, curbIn, 1, sloped: false);
            if (st.ParkStripWidth > 0f)
                Add(FeatureKind.ParkStrip, SurfaceType.Lawn, x0, curbIn, x1, curbIn + st.ParkStripWidth, 2, sloped: false);
            if (st.HasSidewalk)
                Add(FeatureKind.Sidewalk, SurfaceType.Concrete, x0, front - st.SidewalkWidth, x1, front, 3, sloped: false);
            Add(FeatureKind.Lawn, SurfaceType.Lawn, x0, front, x1, front + depth, 4);

            // House, garage, driveway.
            float w = x1 - x0, setback = rng.Range(st.SetbackMin, M.Min(st.SetbackMax, depth - 14f));
            bool dbl = rng.Chance(st.DoubleDrivewayChance);
            float dw = dbl ? rng.Range(5.4f, 6.4f) : rng.Range(2.9f, 3.4f);
            bool garageLeft = rng.Chance(0.5f);
            float hy0 = front + setback, hd = rng.Range(9f, 12f);
            float gw = dw + 0.6f, hw = M.Min(rng.Range(9f, 13f), w - gw - 3.5f);
            float sideGap = M.Max(1.2f, (w - gw - hw) * rng.Range(0.3f, 0.7f));
            float gx0 = garageLeft ? x0 + sideGap : x1 - sideGap - gw, gx1 = gx0 + gw;
            float hx0 = garageLeft ? gx1 : gx0 - hw, hx1 = hx0 + hw;
            float gFront = hy0 - rng.Range(0f, 1.5f);
            Add(FeatureKind.House, SurfaceType.None, hx0, hy0, hx1, hy0 + hd, 10, solid: true);
            Add(FeatureKind.Garage, SurfaceType.None, gx0, gFront, gx1, gFront + 7f, 10, solid: true);

            float dx0 = gx0 + 0.3f, dx1 = gx1 - 0.3f;
            bool gravel = rng.Chance(st.GravelChance);
            var dSurf = gravel ? SurfaceType.Gravel : (rng.Chance(0.6f) ? SurfaceType.Asphalt : SurfaceType.Concrete);
            Add(FeatureKind.Driveway, dSurf, dx0, front, dx1, gFront, 7);
            // Apron: curb cut through park strip and sidewalk, ramps from street level up.
            var apron = OrientedRect.FromMinMax(dx0, curbOut, dx1, front);
            f.Add(new Feature { Kind = FeatureKind.Apron, Surface = gravel ? SurfaceType.Gravel : SurfaceType.Concrete, Rect = apron,
                LotId = id, Layer = 9, Height = 0f, Rise = st.CurbHeight });
            lot.DrivewayWidth = dx1 - dx0;
            lot.DrivewayLength = gFront - curbOut;
            lot.DrivewaySurface = dSurf;

            AddWalkAndDoor(lot, st, f, Add, front, hx0, hx1, hy0, garageLeft, dx0, dx1, ref rng);
            AddYardDetails(lot, st, f, Add, x0, x1, front, depth, hx0, hx1, hy0, hd, dx0, dx1, gFront, garageLeft, ref rng);
            AddHazards(lot, dx0, dx1, front, gFront, ref rng);

            if (side < 0) Mirror(lot, f);
            d.Features.AddRange(f);
            d.Lots.Add(lot);
            return lot;
        }

        public delegate void AddFn(FeatureKind k, SurfaceType s, float ax, float ay, float bx, float by, int layer, bool solid = false, bool sloped = true);

        /// <summary>Flip everything across y = 0 (street centerline) for lots on the -Y side.</summary>
        private static void Mirror(Lot lot, List<Feature> f)
        {
            foreach (var x in f)
            {
                x.Rect.Center = new Float2(x.Rect.Center.x, -x.Rect.Center.y);
                x.Rect.Angle = -x.Rect.Angle;
                x.Height += x.Rise;
                x.Rise = -x.Rise;
            }
            lot.Bounds.Center = new Float2(lot.Bounds.Center.x, -lot.Bounds.Center.y);
            lot.DoorPosition = new Float2(lot.DoorPosition.x, -lot.DoorPosition.y);
            for (int i = 0; i < lot.Hazards.Count; i++)
            {
                var h = lot.Hazards[i];
                h.Position = new Float2(h.Position.x, -h.Position.y);
                lot.Hazards[i] = h;
            }
        }
    }
}
