using SnowSim.Core.Maths;

namespace SnowSim.Core.Weather
{
    /// <summary>Rolls storms by month. Tuning data for a snowbelt climate (~180 cm/season).</summary>
    public static class StormGenerator
    {
        /// <summary>Type weights per month (Nov, Dec, Jan, Feb, Mar): Flurries..WetHeavy.</summary>
        private static readonly float[][] MonthWeights =
        {
            new[] { 0.30f, 0.30f, 0.18f, 0.06f, 0.01f, 0.15f },
            new[] { 0.22f, 0.30f, 0.26f, 0.12f, 0.04f, 0.06f },
            new[] { 0.18f, 0.28f, 0.28f, 0.14f, 0.09f, 0.03f },
            new[] { 0.18f, 0.28f, 0.27f, 0.14f, 0.08f, 0.05f },
            new[] { 0.25f, 0.27f, 0.20f, 0.08f, 0.02f, 0.18f },
        };

        /// <summary>month: 0 = Nov … 4 = Mar.</summary>
        public static Storm Generate(int id, int month, int startDay, ref Rng rng)
        {
            var w = MonthWeights[M.Clamp(month, 0, 4)];
            float roll = rng.NextFloat(), acc = 0f;
            var type = StormType.Light;
            for (int i = 0; i < w.Length; i++) { acc += w[i]; if (roll < acc) { type = (StormType)i; break; } }
            return Make(id, type, startDay, ref rng);
        }

        public static Storm Make(int id, StormType type, int startDay, ref Rng rng)
        {
            var s = new Storm { Id = id, Type = type, StartDay = startDay, StartClock = rng.Range(14f, 26f) % 24f, WindToward = rng.Range(0f, 2f * M.Pi) };
            switch (type)
            {
                case StormType.Flurries: Set(s, ref rng, 1f, 3f, 3f, 8f, -10f, -2f, 2f, 6f); break;
                case StormType.Light: Set(s, ref rng, 3f, 6f, 4f, 10f, -12f, -1f, 2f, 8f); break;
                case StormType.Moderate: Set(s, ref rng, 7f, 16f, 6f, 14f, -10f, -1f, 3f, 10f); break;
                case StormType.Heavy: Set(s, ref rng, 18f, 35f, 10f, 20f, -8f, -2f, 4f, 12f); break;
                case StormType.Blizzard: Set(s, ref rng, 22f, 40f, 12f, 24f, -18f, -6f, 12f, 20f); break;
                default: Set(s, ref rng, 15f, 35f, 8f, 16f, -1.5f, 1f, 2f, 8f); break;
            }
            return s;
        }

        private static void Set(Storm s, ref Rng rng, float sweLo, float sweHi, float durLo, float durHi,
            float tLo, float tHi, float windLo, float windHi)
        {
            s.TotalSweMm = rng.Range(sweLo, sweHi);
            s.DurationH = rng.Range(durLo, durHi);
            s.TempStartC = rng.Range(tLo, tHi);
            s.TempEndC = M.Clamp(s.TempStartC + rng.Range(-3f, 2f), tLo - 2f, tHi + 0.5f);
            s.WindSpeed = rng.Range(windLo, windHi);
            s.PeakAt = rng.Range(0.25f, 0.5f);
        }
    }
}
