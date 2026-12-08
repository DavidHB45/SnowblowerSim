using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    public sealed class TierDef
    {
        public string Name = "";
        public int MinClients;
        public float MinReputation;
        public bool NeedsTruck;
        public bool NeedsCrew;
        public bool NeedsCommercial;
        public bool NeedsRankOne;
        public string Unlocks = "";
    }

    /// <summary>Company progression: from a kid with a blower to the best snow company in the city.</summary>
    public static class Tiers
    {
        public static readonly TierDef[] All =
        {
            new TierDef { Name = "Kid With a Blower", Unlocks = "Single-stage blowers, your own street" },
            new TierDef { Name = "Neighborhood Pro", MinClients = 6, MinReputation = 4.0f, Unlocks = "Two-stage blowers" },
            new TierDef { Name = "Route Operator", MinClients = 15, MinReputation = 4.2f, NeedsTruck = true, Unlocks = "28\" two-stage, tracked, other neighborhoods, Main Street" },
            new TierDef { Name = "Small Business", MinClients = 30, MinReputation = 4.3f, NeedsTruck = true, Unlocks = "Hiring crew, three-stage, commercial bids" },
            new TierDef { Name = "Contractor", MinClients = 50, MinReputation = 4.3f, NeedsCrew = true, NeedsCommercial = true, Unlocks = "Tractor blower" },
            new TierDef { Name = "City's Best", MinClients = 80, MinReputation = 4.6f, NeedsCrew = true, NeedsCommercial = true, NeedsRankOne = true, Unlocks = "Skid-steer blower" },
        };

        public static bool Meets(Company c, TierDef t)
        {
            if (c.ActiveClientCount < t.MinClients || c.Rep.Rating < t.MinReputation) return false;
            if (t.NeedsTruck && (c.Vehicles & Vehicles.Pickup) == 0) return false;
            if (t.NeedsCrew && c.Crew.Count == 0) return false;
            if (t.NeedsCommercial && !c.HasCommercial) return false;
            if (t.NeedsRankOne && c.Market.Rank(c.ActiveClientCount, c.Rep.Rating) != 1) return false;
            return true;
        }

        /// <summary>Raise the company's tier as far as it qualifies. Tiers are never lost.</summary>
        public static bool Evaluate(Company c)
        {
            int before = c.Tier;
            while (c.Tier + 1 < All.Length && Meets(c, All[c.Tier + 1])) c.Tier++;
            return c.Tier > before;
        }

        /// <summary>Tier needed to take work in a district.</summary>
        public static int DistrictTier(District d) => d.Kind switch
        {
            DistrictKind.Commercial => 3,
            DistrictKind.Airport => 5,
            DistrictKind.Downtown => 2,
            DistrictKind.Hillside => 2,
            _ => d.DistanceKm <= Transport.MaxWalkKm ? 0 : 2,
        };
    }
}
