using System.Collections.Generic;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>A commercial property putting its snow contract out to bid.</summary>
    public sealed class BidRequest
    {
        public ushort LotId;
        public string District = "";
        public string Property = "";
        public float AreaM2;
        public float DeadlineClock = 6f;
        public float MarketPerPush;
        public float RivalBest;
        /// <summary>Clearing rate needed to finish 25 cm in the 3-hour pre-opening window (m²/min).</summary>
        public float RequiredRate;
    }

    public static class Bidding
    {
        public const float WindowMinutes = 180f;

        public static List<BidRequest> Requests(Company co, ref Rng rng)
        {
            var list = new List<BidRequest>();
            if (co.Tier < 3) return list;
            var taken = co.ClientLots();
            foreach (var d in co.City.Districts)
            {
                if (d.Kind != DistrictKind.Commercial && d.Kind != DistrictKind.Airport) continue;
                if (Tiers.DistrictTier(d) > co.Tier) continue;
                foreach (var l in d.Lots)
                {
                    if (taken.Contains(l.Id)) continue;
                    float area = Pricing.EstimateArea(l, ServicePackage.ParkingLot), market = Pricing.MarketPerPush(l, ServicePackage.ParkingLot);
                    list.Add(new BidRequest
                    {
                        LotId = l.Id, District = d.Name, Property = l.Address, AreaM2 = area, MarketPerPush = market,
                        RivalBest = Pricing.Round(market * rng.Range(0.85f, 1.1f)), RequiredRate = area / WindowMinutes,
                    });
                }
            }
            return list;
        }

        /// <summary>Combined clearing rate of the fleet in 25 cm of settled snow, one operator per machine.</summary>
        public static float FleetRate(Company co)
        {
            var rates = new List<float>();
            foreach (var m in co.Fleet) rates.Add(Productivity.AreaPerMinute(m.Stats, 0.25f, 180f));
            rates.Sort((a, b) => b.CompareTo(a));
            float sum = 0f;
            int operators = 1 + co.Crew.Count;
            for (int i = 0; i < rates.Count && i < operators; i++) sum += rates[i];
            return sum;
        }

        public static bool Capable(Company co, BidRequest r) => FleetRate(co) >= r.RequiredRate;

        public static float WinChance(float price, BidRequest r, float reputation)
        {
            float z = 8f * (r.RivalBest / M.Max(price, 1f) - 1f) + 1.5f * (reputation - 4.3f);
            return 1f / (1f + M.Exp(-z));
        }

        public static Client? Submit(Company co, BidRequest r, float price, ref Rng rng)
        {
            if (!Capable(co, r) || !rng.Chance(WinChance(price, r, co.Rep.Rating))) return null;
            var c = new Client
            {
                Id = co.NextClientId(), Name = r.Property, LotId = r.LotId, District = r.District,
                Package = ServicePackage.ParkingLot, Contract = ContractType.Commercial, PricePerPush = price,
                TriggerCm = 2.5f, DeadlineClock = r.DeadlineClock, Pickiness = 0.7f, ValueTier = 3,
            };
            co.Clients.Add(c);
            co.Market.ClientWon(co.FindLot(r.LotId)?.lot);
            return c;
        }
    }
}
