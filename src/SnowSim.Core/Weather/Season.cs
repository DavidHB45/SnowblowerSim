using System.Collections.Generic;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Weather
{
    /// <summary>A winter: Nov 15 (day 0) to Mar 31 (day 136), storms in order.</summary>
    public sealed class Season
    {
        public const int Days = 137;
        public int Year;
        public readonly List<Storm> Storms = new List<Storm>();

        /// <summary>Season month index for a day: 0 = Nov … 4 = Mar.</summary>
        public static int MonthOf(int day) => day < 16 ? 0 : day < 47 ? 1 : day < 78 ? 2 : day < 106 ? 3 : 4;

        /// <summary>Typical daytime high between storms (°C): cold midwinter, thaws at the ends.</summary>
        public static float BaselineHighC(int day)
        {
            float u = day / (float)Days;
            return 3f - 11f * M.Sin(M.Pi * u);
        }

        public float TotalSweMm
        {
            get { float s = 0f; foreach (var x in Storms) s += x.TotalSweMm; return s; }
        }

        public float TotalDepthCm
        {
            get { float s = 0f; foreach (var x in Storms) s += x.TotalDepthM * 100f; return s; }
        }

        /// <summary>Storms arrive with ~5.5-day mean spacing (exponential), at least one day apart.</summary>
        public static Season Generate(ulong seed, int year)
        {
            var rng = Rng.Derive(seed, (ulong)(1000 + year));
            var s = new Season { Year = year };
            float day = rng.Range(0f, 4f);
            int id = 1;
            while (day < Days - 1)
            {
                s.Storms.Add(StormGenerator.Generate(year * 100 + id++, MonthOf((int)day), (int)day, ref rng));
                day += 1f + -4.5f * (float)System.Math.Log(M.Max(rng.NextFloat(), 1e-4f));
            }
            return s;
        }
    }
}
