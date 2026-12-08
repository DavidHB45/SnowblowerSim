using SnowSim.Core.Data;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>
    /// Day one: $400, an 18-inch corded electric single-stage, and three neighbors on your own street who said
    /// yes to a kid with a snowblower.
    /// </summary>
    public static class NewGame
    {
        public const float StartingCash = 400f;

        public static Company Create(ulong seed, string companyName = "Harris Snow Co.")
        {
            var co = new Company { Name = companyName, City = CityGenerator.Generate(seed), Cash = StartingCash };
            foreach (var r in Market.Default().Rivals) co.Market.Rivals.Add(r);
            var mrng = Rng.Derive(seed, 78);
            co.Market.AssignIncumbents(co.City, ref mrng);
            co.AddMachine(MachineCatalog.Starter);

            var home = co.City.Districts[0];
            var rng = Rng.Derive(seed, 77);
            int[] picks = { 1, 2, 3 };
            foreach (int i in picks)
            {
                var lot = home.Lots[i];
                var c = new Client
                {
                    Id = co.NextClientId(), Name = lot.Address, LotId = lot.Id, District = home.Name,
                    Package = ServicePackage.Driveway, Contract = ContractType.PerPush, ValueTier = lot.ValueTier,
                    PricePerPush = Pricing.MarketPerPush(lot, ServicePackage.Driveway),
                    DeadlineClock = i == 2 ? 9f : 7f, Pickiness = rng.Range(0.3f, 0.7f),
                };
                co.Clients.Add(c);
                co.Market.ClientWon(lot);
            }
            Calendar.MonthStart(co);
            return co;
        }
    }
}
