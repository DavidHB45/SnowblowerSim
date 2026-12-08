using SnowSim.Core.Machine;

namespace SnowSim.Core.World
{
    /// <summary>Which parts of a job a machine can physically do.</summary>
    public struct AccessReport
    {
        public bool Driveway;
        public bool Walks;
        public bool SidePath;
        public bool Sidewalk;
        /// <summary>Not gravel-safe on a gravel driveway: it will throw stones.</summary>
        public bool ThrowsStones;
        /// <summary>A parked car pinches the driveway narrower than the machine.</summary>
        public bool CarBlocks;

        public bool CanDoAll(ServicePackage p) =>
            Driveway && !CarBlocks &&
            (p == ServicePackage.Driveway || Walks) &&
            (p != ServicePackage.Full || (SidePath && Sidewalk));
    }

    /// <summary>
    /// The fit trap: the biggest machine is the wrong tool for walks, stoops and garden gates.
    /// </summary>
    public static class Access
    {
        /// <summary>How far a machine may straddle onto lawn or bed beside a walk (m).</summary>
        public const float WalkStraddle = 0.3f;

        public static AccessReport Check(Lot lot, MachineSpec m, bool gravelSafe)
        {
            float w = m.OverallWidth;
            var r = new AccessReport
            {
                Driveway = lot.Kind != LotKind.Storefront || !m.RideOn,
                Walks = !m.RideOn && lot.WalkWidth + WalkStraddle >= w,
                SidePath = !m.RideOn && (!lot.HasSidePath || lot.GateWidth >= w + 0.05f),
                Sidewalk = lot.Kind == LotKind.Commercial || w <= 1.5f + WalkStraddle,
                ThrowsStones = lot.DrivewaySurface == SurfaceType.Gravel && !gravelSafe,
            };
            if (lot.Kind == LotKind.Storefront)
            {
                r.Walks = w <= lot.WalkWidth;
                r.Sidewalk = r.Walks;
            }
            if (lot.HasCar && lot.Kind == LotKind.Residential)
            {
                // Single-car driveway with the car in it: you work around it on what's left.
                float free = lot.DrivewayWidth - (lot.DrivewayWidth > 5f ? 2.2f : 0f);
                r.CarBlocks = lot.DrivewayWidth <= 5f ? false : free < w;
            }
            return r;
        }
    }
}
