using System.Collections.Generic;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Weather
{
    public enum StormType : byte { Flurries, Light, Moderate, Heavy, Blizzard, WetHeavy }

    /// <summary>
    /// One snow event. Precipitation follows a triangle (fast build, slower taper) that
    /// integrates to TotalSweMm. Times are hours from the storm's start; StartDay/StartClock
    /// place it in the season (day index, local hour 0–24).
    /// </summary>
    public sealed class Storm
    {
        public int Id;
        public StormType Type;
        public int StartDay;
        public float StartClock;
        public float DurationH;
        /// <summary>Total water equivalent (mm = kg/m²).</summary>
        public float TotalSweMm;
        public float TempStartC;
        public float TempEndC;
        public float WindSpeed;
        /// <summary>Direction the wind blows toward, radians (0 = +Z/north, +π/2 = +X/east).</summary>
        public float WindToward;
        /// <summary>Fraction of the duration at which precipitation peaks.</summary>
        public float PeakAt = 0.35f;

        public float PeakRateMmH => 2f * TotalSweMm / M.Max(DurationH, 0.1f);

        /// <summary>Precipitation rate (mm/h water) t hours after the start.</summary>
        public float PrecipRate(float t)
        {
            if (t < 0f || t > DurationH) return 0f;
            float u = t / DurationH;
            return PeakRateMmH * (u < PeakAt ? u / PeakAt : (1f - u) / (1f - PeakAt));
        }

        /// <summary>Water equivalent fallen by t hours (mm).</summary>
        public float SweBy(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= DurationH) return TotalSweMm;
            float u = t / DurationH;
            float frac = u < PeakAt ? u * u / PeakAt : 1f - (1f - u) * (1f - u) / (1f - PeakAt);
            return TotalSweMm * frac;
        }

        public float TempAt(float t) => M.Lerp(TempStartC, TempEndC, M.Clamp01(t / M.Max(DurationH, 0.1f)));

        /// <summary>Wind vector (world XZ, m/s), with a slow deterministic gust cycle.</summary>
        public Float2 WindAt(float t)
        {
            float gust = 1f + 0.25f * M.Sin(t * 2.7f + Id);
            float u = t > DurationH + 3f ? WindSpeed * 0.4f : WindSpeed * gust;
            return new Float2(M.Sin(WindToward) * u, M.Cos(WindToward) * u);
        }

        /// <summary>Fresh snow depth (m) at the end, before settling (for headlines and forecasts).</summary>
        public float TotalDepthM => TotalSweMm / SnowFormulas.NewSnowDensity(0.5f * (TempStartC + TempEndC), WindSpeed);

        /// <summary>
        /// When the city plow passes the street (hours from start): once 5 cm is down, then every
        /// 3.5 h while it snows, plus a cleanup pass 1.5 h after it stops.
        /// </summary>
        public List<float> PlowTimes()
        {
            var list = new List<float>();
            float rho = SnowFormulas.NewSnowDensity(TempAt(0.5f * DurationH), WindSpeed);
            float first = -1f;
            for (float t = 0f; t <= DurationH; t += 0.25f)
                if (SweBy(t) / rho >= 0.05f) { first = t; break; }
            if (first < 0f) return list;
            for (float t = first; t < DurationH; t += 3.5f) list.Add(t);
            list.Add(DurationH + 1.5f);
            return list;
        }

        public string Headline =>
            $"{Type}: {TotalDepthM * 100f:F0} cm over {DurationH:F0} h, {TempStartC:F0}→{TempEndC:F0} °C, wind {WindSpeed:F0} m/s";
    }
}
