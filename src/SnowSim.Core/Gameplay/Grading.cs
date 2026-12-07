using SnowSim.Core.Maths;

namespace SnowSim.Core.Gameplay
{
    /// <summary>The verdict on one job.</summary>
    public struct JobGrade
    {
        public float Stars;
        public float Pay;
        public float Tip;
        public float Fines;
        public float DamageClaims;
        /// <summary>The neighbor called to complain (hits company reputation).</summary>
        public bool NeighborComplaint;
        public string Note;
    }

    /// <summary>Turns a job's measured facts into stars, pay and consequences. Tuning data inline.</summary>
    public static class Grading
    {
        public const float StreetFine = 100f;
        public const float CarStoneClaim = 350f;
        public const float WindowStoneClaim = 250f;

        /// <summary>Stars from coverage alone: 98% → 5, 95% → 4.5, 90% → 4, 80% → 3, 60% → 2.</summary>
        public static float CoverageStars(float c)
        {
            if (c >= 0.98f) return 5f;
            if (c >= 0.95f) return M.Lerp(4.5f, 5f, (c - 0.95f) / 0.03f);
            if (c >= 0.90f) return M.Lerp(4f, 4.5f, (c - 0.90f) / 0.05f);
            if (c >= 0.80f) return M.Lerp(3f, 4f, (c - 0.80f) / 0.10f);
            if (c >= 0.60f) return M.Lerp(2f, 3f, (c - 0.60f) / 0.20f);
            return M.Lerp(0.5f, 2f, M.Clamp01(c / 0.60f));
        }

        /// <summary>Stray spray nobody minds: a fixed amount or 7% of what was thrown, whichever is more.</summary>
        public static float StrayAllowance(in JobMeasure m, float fixedKg) => M.Max(fixedKg, 0.07f * m.ThrownKg);

        public static float LatenessPenalty(float minutesLate) =>
            minutesLate <= 0f ? 0f : minutesLate <= 60f ? 1f : minutesLate <= 180f ? 2f : 3.5f;

        public static JobGrade Grade(in JobMeasure m, Client c, float depthCm, ref Rng rng)
        {
            float coverage = m.Coverage * (1f - m.UnreachableFraction);
            float s = CoverageStars(coverage);
            s += 0.25f * c.Pickiness * M.Clamp01((m.BareFraction - 0.6f) / 0.4f);
            s -= 1.5f * m.SlickFraction * (0.5f + c.Pickiness);
            if (m.ApronCells > 0 && m.ApronFraction < 0.8f) s -= 1f;
            if (m.StreetKg > StrayAllowance(m, 50f)) s -= 0.5f;
            if (m.NeighborKg > StrayAllowance(m, 30f)) s -= 0.75f;
            if (m.OnBedsKg > 100f) s -= 0.5f * c.Pickiness;
            if (m.OnCarsKg > 5f) s -= 1f;
            if (m.OnBuildingsKg > 20f) s -= 0.5f;
            s -= 2f * m.DamageHits;
            s -= LatenessPenalty(m.MinutesLate);
            s = (float)System.Math.Round(M.Clamp(s, 0f, 5f) * 2f) / 2f;

            var g = new JobGrade { Stars = s, NeighborComplaint = m.NeighborKg > StrayAllowance(m, 30f), Note = "" };
            if (m.StreetKg > M.Max(200f, 0.15f * m.ThrownKg)) { g.Fines = StreetFine; g.Note += "Ticketed for snow in the road. "; }
            if (m.DamageHits > 0) { g.DamageClaims = m.DamageHits * (rng.Chance(0.5f) ? CarStoneClaim : WindowStoneClaim); g.Note += "Stone damage claim. "; }

            if (c.Contract != ContractType.Seasonal)
            {
                float price = c.PricePerPush * (c.Contract == ContractType.PerPush ? Pricing.DepthSurcharge(depthCm) : 1f);
                float payFactor = coverage >= 0.9f ? 1f : coverage / 0.9f;
                if (c.Contract == ContractType.Commercial)
                {
                    if (m.MinutesLate > 0f) payFactor -= 0.25f;
                    if (coverage < 0.9f) payFactor -= 0.25f;
                }
                g.Pay = s < 1.5f ? 0f : Pricing.Round(price * M.Max(payFactor, 0f), 1f);
                if (s < 1.5f) g.Note += "Client refused to pay. ";
            }
            if (s >= 4.5f && rng.Chance(0.15f * c.ValueTier))
                g.Tip = Pricing.Round(M.Max(g.Pay, c.SeasonalPrice / Pricing.ExpectedPushesPerSeason) * rng.Range(0.1f, 0.25f), 1f);
            return g;
        }
    }
}
