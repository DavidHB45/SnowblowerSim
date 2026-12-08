using System.Collections.Generic;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    public static partial class LotBuilder
    {
        private static void AddWalkAndDoor(Lot lot, StreetStyle st, List<Feature> f, AddFn add, float front,
            float hx0, float hx1, float hy0, bool garageLeft, float dx0, float dx1, ref Rng rng)
        {
            float ww = rng.Range(0.9f, 1.3f);
            float doorX = garageLeft ? rng.Range(hx0 + 1.5f, hx0 + 4f) : rng.Range(hx1 - 4f, hx1 - 1.5f);
            lot.DoorPosition = new Float2(doorX, hy0);
            lot.WalkWidth = ww;
            if (rng.Chance(0.4f))
            {
                // Straight walk from the sidewalk to the door.
                add(FeatureKind.Walkway, SurfaceType.Concrete, doorX - 0.5f * ww, front, doorX + 0.5f * ww, hy0, 8);
            }
            else
            {
                // L-walk from the driveway along the house front.
                float wy1 = hy0 - 1.3f, wy0 = wy1 - ww;
                float ax = garageLeft ? dx1 : doorX - 0.5f * ww, bx = garageLeft ? doorX + 0.5f * ww : dx0;
                add(FeatureKind.Walkway, SurfaceType.Concrete, ax, wy0, bx, wy1, 8);
                add(FeatureKind.Walkway, SurfaceType.Concrete, doorX - 0.5f * ww, wy1, doorX + 0.5f * ww, hy0, 8);
            }
            // Stoop / landing.
            add(FeatureKind.Patio, SurfaceType.Pavers, doorX - 1.0f, hy0 - 1.0f, doorX + 1.0f, hy0, 9);
        }

        private static void AddYardDetails(Lot lot, StreetStyle st, List<Feature> f, AddFn add, float x0, float x1,
            float front, float depth, float hx0, float hx1, float hy0, float hd, float dx0, float dx1, float gFront,
            bool garageLeft, ref Rng rng)
        {
            // Foundation bed with shrubs along the house front.
            add(FeatureKind.GardenBed, SurfaceType.Bed, hx0, hy0 - 1.2f, hx1, hy0, 5);
            for (float x = hx0 + 0.8f; x < hx1 - 0.6f; x += rng.Range(1.4f, 2.4f))
                if (M.Abs(x - lot.DoorPosition.x) > 1.4f)
                    add(FeatureKind.Shrub, SurfaceType.Bed, x - 0.4f, hy0 - 1.0f, x + 0.4f, hy0 - 0.2f, 6);

            // Lawn tree away from the hardscape.
            for (int t = 0; t < 6; t++)
            {
                float tx = rng.Range(x0 + 2f, x1 - 2f), ty = rng.Range(front + 2f, hy0 - 3f);
                if (tx > dx0 - 2f && tx < dx1 + 2f) continue;
                if (M.Abs(tx - lot.DoorPosition.x) < 2f) continue;
                add(FeatureKind.Tree, SurfaceType.Soil, tx - 0.2f, ty - 0.2f, tx + 0.2f, ty + 0.2f, 10, solid: true);
                break;
            }

            // Mailbox at the curb beside the driveway.
            float mx = garageLeft ? dx1 + 0.8f : dx0 - 0.8f, my = st.StreetHalfWidth + st.CurbWidth + 0.4f;
            add(FeatureKind.Mailbox, SurfaceType.None, mx - 0.12f, my - 0.12f, mx + 0.12f, my + 0.12f, 10, solid: true, sloped: false);

            // Parked car the client didn't move.
            if (rng.Chance(st.CarChance))
            {
                lot.HasCar = true;
                float cw = 1.9f, cl = 4.7f;
                float cx = lot.DrivewayWidth > 5f ? (rng.Chance(0.5f) ? dx0 + 0.3f + 0.5f * cw : dx1 - 0.3f - 0.5f * cw) : 0.5f * (dx0 + dx1);
                float cy = gFront - 0.8f - 0.5f * cl;
                add(FeatureKind.Car, SurfaceType.None, cx - 0.5f * cw, cy - 0.5f * cl, cx + 0.5f * cw, cy + 0.5f * cl, 10, solid: true);
            }

            // Side path to the back gate on the side away from the garage.
            if (rng.Chance(st.SidePathChance))
            {
                lot.HasSidePath = true;
                lot.GateWidth = rng.Chance(0.5f) ? rng.Range(0.75f, 0.95f) : rng.Range(1.0f, 1.3f);
                float px0 = garageLeft ? hx1 : x0 + 0.3f, px1 = garageLeft ? x1 - 0.3f : hx0;
                float pw = M.Min(1.1f, px1 - px0);
                float pa = garageLeft ? px0 + 0.2f : px1 - 0.2f - pw;
                add(FeatureKind.SidePath, SurfaceType.Pavers, pa, hy0 - 1.2f, pa + pw, hy0 + 0.6f * hd, 6);
            }
        }

        private static void AddHazards(Lot lot, float dx0, float dx1, float front, float gFront, ref Rng rng)
        {
            void Put(HazardKind k, float x, float y) => lot.Hazards.Add(new HazardPlacement { Kind = k, Position = new Float2(x, y) });
            if (rng.Chance(0.3f)) Put(HazardKind.Newspaper, rng.Range(dx0 + 0.5f, dx1 - 0.5f), rng.Range(front, front + 3f));
            if (rng.Chance(0.12f)) Put(HazardKind.Doormat, lot.DoorPosition.x, lot.DoorPosition.y - 0.5f);
            if (rng.Chance(0.1f)) Put(HazardKind.BuriedToy, rng.Range(dx0, dx1), rng.Range(front + 2f, gFront - 1f));
            if (rng.Chance(0.06f)) Put(HazardKind.GardenHose, rng.Range(dx0, dx1), gFront - 0.6f);
            if (rng.Chance(0.04f)) Put(HazardKind.ExtensionCord, rng.Range(dx0, dx1), gFront - 0.3f);
        }
    }
}
