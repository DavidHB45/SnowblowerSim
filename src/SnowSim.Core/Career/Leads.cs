using System.Collections.Generic;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    public enum LeadSource : byte { Referral, Online, Flyer }

    /// <summary>A property owner asking for a quote.</summary>
    public sealed class Lead
    {
        public ushort LotId;
        public string District = "";
        public ServicePackage Package;
        public ContractType Contract;
        public float MarketPrice;
        public LeadSource Source;
    }

    public static class Leads
    {
        public const float FlyerCost = 120f;

        public static Lead? Make(Company co, ushort lotId, LeadSource src, ref Rng rng)
        {
            var found = co.FindLot(lotId);
            if (found == null) return null;
            var (d, lot) = found.Value;
            if (lot.Kind == LotKind.Commercial) return null; // commercial and airport work comes through bids
            float r = rng.NextFloat();
            var pkg = lot.Kind == LotKind.Storefront ? ServicePackage.Storefront
                : r < 0.5f ? ServicePackage.Driveway : r < 0.85f ? ServicePackage.DrivewayAndWalks : ServicePackage.Full;
            var contract = rng.Chance(0.25f) ? ContractType.Seasonal : ContractType.PerPush;
            return new Lead
            {
                LotId = lotId, District = d.Name, Package = pkg, Contract = contract, Source = src,
                MarketPrice = contract == ContractType.Seasonal ? Pricing.MarketSeasonal(lot, pkg) : Pricing.MarketPerPush(lot, pkg),
            };
        }

        /// <summary>Inbound requests after a storm, from districts the company can work.</summary>
        public static List<Lead> Online(Company co, ref Rng rng)
        {
            var list = new List<Lead>();
            float lambda = 0.4f + 0.5f * M.Max(0f, co.Rep.Rating - 4f) + M.Min(0.6f, co.Rep.Reviews / 100f);
            var taken = co.ClientLots();
            var open = new List<ushort>();
            foreach (var d in co.City.Districts)
                if (Tiers.DistrictTier(d) <= co.Tier)
                    foreach (var l in d.Lots) if (!taken.Contains(l.Id) && l.Kind != LotKind.Commercial) open.Add(l.Id);
            for (float p = lambda; open.Count > 0 && rng.NextFloat() < p; p -= 1f)
            {
                var lead = Make(co, open[rng.Range(0, open.Count)], LeadSource.Online, ref rng);
                if (lead != null) list.Add(lead);
            }
            return list;
        }

        /// <summary>Door-hang flyers on one street.</summary>
        public static List<Lead> Flyers(Company co, District d, ref Rng rng)
        {
            var list = new List<Lead>();
            if (Tiers.DistrictTier(d) > co.Tier || !co.Spend(FlyerCost, LedgerCategory.Marketing, $"Flyers: {d.Name}")) return list;
            var taken = co.ClientLots();
            float p = M.Clamp(0.05f + 0.03f * (co.Rep.Rating - 4f), 0.02f, 0.12f);
            foreach (var l in d.Lots)
                if (!taken.Contains(l.Id) && rng.Chance(p))
                {
                    var lead = Make(co, l.Id, LeadSource.Flyer, ref rng);
                    if (lead != null) list.Add(lead);
                }
            return list;
        }

        /// <summary>Quote a price. Returns the new client if they sign.</summary>
        public static Client? Offer(Company co, Lead lead, float price, ref Rng rng)
        {
            var found = co.FindLot(lead.LotId);
            if (!rng.Chance(AcceptChance(co, found?.lot, price, lead.MarketPrice))) return null;
            var c = new Client
            {
                Id = co.NextClientId(), Name = found?.lot.Address ?? "", LotId = lead.LotId, District = lead.District,
                Package = lead.Package, Contract = lead.Contract, ValueTier = found?.lot.ValueTier ?? 2,
                TriggerCm = rng.Chance(0.2f) ? 2.5f : 5f, DeadlineClock = rng.Chance(0.6f) ? 7f : rng.Range(8f, 10f),
                Pickiness = rng.Range(0.2f, 0.9f),
            };
            if (lead.Contract == ContractType.Seasonal) c.SeasonalPrice = price; else c.PricePerPush = price;
            if (found?.lot.Kind == LotKind.Storefront) c.DeadlineClock = 7f;
            co.Clients.Add(c);
            co.Market.ClientWon(found?.lot);
            return c;
        }

        /// <summary>
        /// Acceptance for a quote. A property already served by a rival only switches if you
        /// look better than them: their reputation and lower prices hold it.
        /// </summary>
        public static float AcceptChance(Company co, Lot? lot, float price, float market)
        {
            float p = Pricing.AcceptChance(price, market, co.Rep.Rating);
            if (lot == null || lot.Incumbent < 0 || lot.Incumbent >= co.Market.Rivals.Count) return p;
            var r = co.Market.Rivals[lot.Incumbent];
            float edge = 1.5f * (co.Rep.Rating - r.Reputation) + 4f * (r.PriceLevel - price / M.Max(market, 1f)) - 1.2f;
            return p * M.Clamp01(1f / (1f + M.Exp(-edge)));
        }
    }
}
