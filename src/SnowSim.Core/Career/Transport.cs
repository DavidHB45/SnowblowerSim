using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>Getting from one job to the next.</summary>
    public static class Transport
    {
        /// <summary>Walking a blower down the street (m/s).</summary>
        public const float WalkSpeed = 1.1f;
        /// <summary>Town driving average, plowed-ish roads in a storm (km/h).</summary>
        public const float DriveKmh = 28f;
        public const float LoadUnloadMin = 4f;
        /// <summary>Farther than this from the yard you can't sensibly walk the machine (km).</summary>
        public const float MaxWalkKm = 0.6f;

        /// <summary>Road speed of a machine that drives itself between sites (km/h).</summary>
        public const float RoadVehicleKmh = 50f;

        public static bool CanReach(District d, Vehicles v, bool needsTrailer, bool rideOn, bool roadVehicle = false)
        {
            if (roadVehicle) return true;
            if (needsTrailer)
                return (v & Vehicles.Pickup) != 0 && (v & (rideOn ? Vehicles.EquipmentTrailer : Vehicles.UtilityTrailer)) != 0;
            return d.DistanceKm <= MaxWalkKm || ((v & Vehicles.Pickup) != 0 && (v & Vehicles.UtilityTrailer) != 0);
        }

        /// <summary>
        /// Minutes between two lots. Same district: walk it if the machine walks, else load,
        /// drive the block and unload. Different districts: drive between them via the yard
        /// distances. Returns +∞ when it can't be done with these vehicles.
        /// </summary>
        public static float Minutes(District from, Lot a, District to, Lot b, Vehicles v, bool needsTrailer, bool rideOn, bool roadVehicle = false)
        {
            if (!CanReach(to, v, needsTrailer, rideOn, roadVehicle)) return float.PositiveInfinity;
            if (roadVehicle) return 2f + M.Max(0.2f, M.Abs(from.DistanceKm - to.DistanceKm)) / RoadVehicleKmh * 60f;
            if (from == to)
            {
                float meters = M.Abs(a.Bounds.Center.x - b.Bounds.Center.x) + (a.StreetSide != b.StreetSide ? 15f : 0f) + 10f;
                if (!needsTrailer) return meters / WalkSpeed / 60f;
                return 2f * LoadUnloadMin + meters / 1000f / DriveKmh * 60f;
            }
            float km = M.Max(0.3f, M.Abs(from.DistanceKm - to.DistanceKm) + 0.5f * M.Min(from.DistanceKm, to.DistanceKm));
            return 2f * LoadUnloadMin + km / DriveKmh * 60f;
        }

        /// <summary>From the yard to a district at the start of a shift.</summary>
        public static float FromYard(District d, Vehicles v, bool needsTrailer, bool rideOn, bool roadVehicle = false)
        {
            if (!CanReach(d, v, needsTrailer, rideOn, roadVehicle)) return float.PositiveInfinity;
            if (roadVehicle) return 5f + d.DistanceKm / RoadVehicleKmh * 60f;
            if (d.DistanceKm <= MaxWalkKm && !needsTrailer) return d.DistanceKm * 1000f / WalkSpeed / 60f;
            return 2f * LoadUnloadMin + d.DistanceKm / DriveKmh * 60f;
        }
    }
}
