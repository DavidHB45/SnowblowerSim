using System.Collections.Generic;
using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Gameplay
{
    /// <summary>Company star rating: a running average of recent job stars, like a review site.</summary>
    public struct Reputation
    {
        public float Rating;
        public int Reviews;

        public static Reputation Starting => new Reputation { Rating = 4.0f, Reviews = 0 };

        /// <summary>Recent work counts most; early reviews move it a lot.</summary>
        public void Add(float stars)
        {
            Reviews++;
            float alpha = M.Max(0.08f, 1f / (Reviews + 3));
            Rating = M.Clamp(Rating + alpha * (stars - Rating), 0f, 5f);
        }
    }

    /// <summary>How clients and their neighbors react to your work.</summary>
    public static class ClientDynamics
    {
        /// <summary>Update satisfaction after a job. Returns true if the client cancels.</summary>
        public static bool AfterJob(Client c, in JobGrade g, float priceRatio, ref Rng rng)
        {
            c.Satisfaction = M.Clamp01(0.7f * c.Satisfaction + 0.3f * (g.Stars / 5f));
            c.LastStars = g.Stars;
            c.Pushes++;
            float risk = 0f;
            if (g.Stars <= 1.5f) risk += 0.5f;
            if (c.Satisfaction < 0.45f) risk += 2f * (0.45f - c.Satisfaction);
            if (priceRatio > 1.15f) risk += 0.1f * (priceRatio - 1.15f) / 0.1f;
            if (c.Contract == ContractType.Seasonal) risk *= 0.3f; // already paid up; they wait for next year
            bool cancel = rng.Chance(M.Clamp01(risk));
            if (cancel) c.Active = false;
            return cancel;
        }

        /// <summary>
        /// Neighbors who saw a great job ask for a quote. Lots within two doors on the same side,
        /// and the three across the street, each roll on stars and reputation.
        /// </summary>
        public static List<ushort> Referrals(District d, Lot lot, float stars, float reputation,
            ISet<ushort> alreadyClients, ref Rng rng)
        {
            var leads = new List<ushort>();
            if (stars < 4.5f || lot.Kind != LotKind.Residential) return leads;
            float p = M.Clamp(0.006f + 0.01f * (reputation - 4f) + (stars >= 5f ? 0.004f : 0f), 0.002f, 0.03f);
            foreach (var n in d.Lots)
            {
                if (n.Id == lot.Id || alreadyClients.Contains(n.Id)) continue;
                float dx = M.Abs(n.Bounds.Center.x - lot.Bounds.Center.x);
                bool near = n.StreetSide == lot.StreetSide ? dx < 2.5f * lot.Bounds.Half.x * 2f : dx < 1.5f * lot.Bounds.Half.x * 2f;
                if (near && rng.Chance(p)) leads.Add(n.Id);
            }
            return leads;
        }
    }
}
