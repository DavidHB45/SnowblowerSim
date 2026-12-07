using System.Collections.Generic;
using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>A competing snow company.</summary>
    public sealed class Rival
    {
        public string Name = "";
        public int Clients;
        public float Reputation;
        /// <summary>Their prices relative to the going rate.</summary>
        public float PriceLevel = 1f;
        /// <summary>Share of the city's served properties they start with.</summary>
        public float Weight;
    }

    /// <summary>
    /// The city's snow removal market. Most properties already have a company (Lot.Incumbent);
    /// you grow by signing the unserved ones and winning the rest away.
    /// </summary>
    public sealed class Market
    {
        public const float ServedShare = 0.55f;
        public readonly List<Rival> Rivals = new List<Rival>();

        /// <summary>Ranking score: size weighted by quality.</summary>
        public static float Score(int clients, float reputation) => clients * M.Pow(M.Clamp(reputation, 0f, 5f) / 5f, 2f);

        public int Rank(int clients, float reputation)
        {
            float me = Score(clients, reputation);
            int rank = 1;
            foreach (var r in Rivals) if (Score(r.Clients, r.Reputation) > me) rank++;
            return rank;
        }

        /// <summary>Hand out the city's properties to rivals at the start of a game.</summary>
        public void AssignIncumbents(City city, ref Rng rng)
        {
            foreach (var d in city.Districts)
            foreach (var l in d.Lots)
            {
                l.Incumbent = -1;
                if (!rng.Chance(ServedShare)) continue;
                float roll = rng.NextFloat(), acc = 0f;
                for (int i = 0; i < Rivals.Count; i++)
                {
                    acc += Rivals[i].Weight;
                    if (roll < acc || i == Rivals.Count - 1) { l.Incumbent = (sbyte)i; Rivals[i].Clients++; break; }
                }
            }
        }

        /// <summary>A client you lost signs with the best-rated rival.</summary>
        public void ClientLost(Lot? lot)
        {
            int best = BestRated();
            if (best < 0) return;
            Rivals[best].Clients++;
            if (lot != null) lot.Incumbent = (sbyte)best;
        }

        /// <summary>You signed a property; if a rival had it, they lose it.</summary>
        public void ClientWon(Lot? lot)
        {
            if (lot == null || lot.Incumbent < 0 || lot.Incumbent >= Rivals.Count) return;
            var r = Rivals[lot.Incumbent];
            if (r.Clients > 0) r.Clients--;
            lot.Incumbent = -1;
        }

        /// <summary>Between seasons rivals' quality drifts and they sign some unserved properties.</summary>
        public void SeasonEnd(City city, ISet<ushort> playerLots, ref Rng rng)
        {
            foreach (var r in Rivals) r.Reputation = M.Clamp(r.Reputation + rng.Range(-0.15f, 0.12f), 3.2f, 4.8f);
            foreach (var d in city.Districts)
            foreach (var l in d.Lots)
                if (l.Incumbent < 0 && !playerLots.Contains(l.Id) && rng.Chance(0.1f))
                {
                    int i = rng.Range(0, Rivals.Count);
                    l.Incumbent = (sbyte)i;
                    Rivals[i].Clients++;
                }
        }

        private int BestRated()
        {
            int best = -1;
            for (int i = 0; i < Rivals.Count; i++) if (best < 0 || Rivals[i].Reputation > Rivals[best].Reputation) best = i;
            return best;
        }

        public static Market Default()
        {
            var m = new Market();
            m.Rivals.Add(new Rival { Name = "Frost Brothers Snow", Reputation = 4.3f, PriceLevel = 1.05f, Weight = 0.2f });
            m.Rivals.Add(new Rival { Name = "Northside Plow & Blow", Reputation = 3.9f, PriceLevel = 0.9f, Weight = 0.35f });
            m.Rivals.Add(new Rival { Name = "Summit Property Services", Reputation = 4.5f, PriceLevel = 1.15f, Weight = 0.45f });
            return m;
        }
    }
}
