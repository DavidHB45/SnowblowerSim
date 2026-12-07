using SnowSim.Core.Gameplay;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;

namespace SnowSim.Core.Career
{
    /// <summary>Monthly bills, seasonal installments and the turn of the season.</summary>
    public static class Calendar
    {
        /// <summary>Season days on which a month starts (Nov 15 = 0, then Dec 1, Jan 1, Feb 1, Mar 1).</summary>
        public static readonly int[] MonthStarts = { 0, 16, 47, 78, 106 };

        public static void AdvanceTo(Company co, int day)
        {
            day = M.Min(day, Season.Days);
            foreach (int start in MonthStarts)
                if (start > co.Day && start <= day) MonthStart(co);
            co.Day = M.Max(co.Day, day);
        }

        /// <summary>Insurance goes out; seasonal clients pay a quarter (Dec–Mar).</summary>
        public static void MonthStart(Company co)
        {
            co.Charge(co.MonthlyInsurance(), LedgerCategory.Insurance, "Monthly insurance");
            float rent = co.MonthlyYardRent();
            if (rent > 0f) co.Charge(rent, LedgerCategory.Insurance, "Yard rent");
            foreach (var c in co.Clients)
                if (c.Active && c.Contract == ContractType.Seasonal)
                    co.Earn(Pricing.Round(c.SeasonalPrice / 4f, 1f), LedgerCategory.Seasonal, c.Name);
        }

        /// <summary>
        /// Spring: rivals drift, unhappy clients don't come back, and a new winter starts.
        /// Seasonal clients need 60% satisfaction to renew; per-push clients 50%.
        /// </summary>
        public static int SeasonEnd(Company co, ref Rng rng)
        {
            int lost = 0;
            foreach (var c in co.Clients)
            {
                if (!c.Active) continue;
                float need = c.Contract == ContractType.Seasonal ? 0.6f : 0.5f;
                if (c.Satisfaction < need && rng.Chance(0.7f)) { c.Active = false; lost++; co.Market.ClientLost(co.FindLot(c.LotId)?.lot); }
                c.Pushes = 0;
            }
            co.Market.SeasonEnd(co.City, co.ClientLots(), ref rng);
            co.SeasonYear++;
            co.Day = 0;
            MonthStart(co);
            return lost;
        }
    }
}
