namespace SnowSim.Core.World
{
    /// <summary>What the client bought.</summary>
    public enum ServicePackage : byte
    {
        /// <summary>Driveway and apron (including the windrow the city plow left).</summary>
        Driveway,
        /// <summary>Plus front walk and stoop.</summary>
        DrivewayAndWalks,
        /// <summary>Plus the public sidewalk out front and the side path to the back gate.</summary>
        Full,
        /// <summary>Downtown: the sidewalk in front of the shop.</summary>
        Storefront,
        /// <summary>Commercial: parking lot, entrance and building sidewalk.</summary>
        ParkingLot,
    }

    /// <summary>Per-job zone classes: what must be cleared and where snow may go.</summary>
    public static class ZoneMap
    {
        public static ZoneClass Classify(FeatureKind k, bool ownLot, ServicePackage p)
        {
            if (k == FeatureKind.None) return ZoneClass.Neutral;
            if (!ownLot) return ZoneClass.NoThrow;
            bool walks = p == ServicePackage.DrivewayAndWalks || p == ServicePackage.Full;
            switch (k)
            {
                case FeatureKind.Driveway:
                case FeatureKind.Apron:
                    return p == ServicePackage.Storefront ? ZoneClass.NoThrow : ZoneClass.MustClear;
                case FeatureKind.ParkingLot:
                    return ZoneClass.MustClear;
                case FeatureKind.Walkway:
                case FeatureKind.Patio:
                    return walks ? ZoneClass.MustClear : ZoneClass.ThrowAvoid;
                case FeatureKind.Sidewalk:
                    return p == ServicePackage.Full || p == ServicePackage.Storefront || p == ServicePackage.ParkingLot
                        ? ZoneClass.MustClear : ZoneClass.NoThrow;
                case FeatureKind.SidePath:
                    return p == ServicePackage.Full ? ZoneClass.MustClear : ZoneClass.ThrowAvoid;
                case FeatureKind.Lawn:
                case FeatureKind.ParkStrip:
                case FeatureKind.SnowStorage:
                case FeatureKind.ParkingIsland:
                    return ZoneClass.ThrowOk;
                case FeatureKind.GardenBed:
                case FeatureKind.Shrub:
                case FeatureKind.Curb:
                    return ZoneClass.ThrowAvoid;
                default:
                    return ZoneClass.NoThrow; // street, buildings, cars, mailbox, trees, poles
            }
        }

        public static byte[] Build(Snow.SnowGrid g, ushort lotId, ServicePackage p)
        {
            var z = new byte[g.Count];
            for (int i = 0; i < g.Count; i++)
                z[i] = (byte)Classify((FeatureKind)g.Feature[i], g.Lot[i] == lotId && lotId != 0, p);
            return z;
        }

        public static int Count(byte[] zones, ZoneClass c)
        {
            int n = 0;
            foreach (var b in zones) if (b == (byte)c) n++;
            return n;
        }
    }
}
