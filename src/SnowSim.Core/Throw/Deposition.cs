using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Throw
{
    /// <summary>Where thrown snow ended up, by World.FeatureKind (kg).</summary>
    public sealed class LandingTally
    {
        public const int Kinds = 32;
        public readonly float[] ByFeature = new float[Kinds];
        /// <summary>Per-cell World.ZoneClass of the job being graded (optional). When set, ByZone is filled.</summary>
        public byte[]? Zones;
        public readonly float[] ByZone = new float[8];
        /// <summary>Snow that landed on solid obstacles (car, house wall, mailbox).</summary>
        public float OnSolidKg;
        /// <summary>Snow that left the simulated area.</summary>
        public float OffGridKg;
        public float TotalKg;

        public void Clear()
        {
            System.Array.Clear(ByFeature, 0, Kinds);
            System.Array.Clear(ByZone, 0, ByZone.Length);
            OnSolidKg = OffGridKg = TotalKg = 0f;
        }
    }

    /// <summary>Spreads a landed throw over grid cells with an elliptical Gaussian footprint.</summary>
    public static class Deposition
    {
        /// <summary>
        /// Deposit massKg centered at `center` (world XZ), sigma.x along `direction`, sigma.y across.
        /// Mass is conserved: weights are renormalized over the cells inside 2.5σ; whatever falls
        /// outside the grid is tallied as off-grid.
        /// </summary>
        public static void Splat(SnowGrid g, Float2 center, Float2 direction, Float2 sigma, float massKg,
            float density, LandingTally? tally)
        {
            if (massKg <= 0f) return;
            if (tally != null) tally.TotalKg += massKg;
            float len = Float2.Length(direction);
            Float2 along = len > 1e-5f ? direction * (1f / len) : new Float2(0f, 1f);
            Float2 across = new Float2(along.y, -along.x);
            float r = 2.5f * M.Max(sigma.x, sigma.y);
            g.WorldToCell(center - new Float2(r, r), out int x0, out int y0);
            g.WorldToCell(center + new Float2(r, r), out int x1, out int y1);
            int cx0 = M.Clamp(x0, 0, g.Width - 1), cy0 = M.Clamp(y0, 0, g.Height - 1);
            int cx1 = M.Clamp(x1, 0, g.Width - 1), cy1 = M.Clamp(y1, 0, g.Height - 1);

            // Total weight over the full (unclipped) footprint, to measure what leaves the grid.
            float wAll = 0f, wIn = 0f;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float w = Weight(g, x, y, center, along, across, sigma);
                wAll += w;
                if (x >= cx0 && x <= cx1 && y >= cy0 && y <= cy1 && g.InBounds(x, y)) wIn += w;
            }
            if (wAll <= 0f)
            {
                // Footprint smaller than a cell: drop it all in the center cell.
                g.WorldToCell(center, out int x, out int y);
                if (!g.InBounds(x, y)) { if (tally != null) tally.OffGridKg += massKg; return; }
                Place(g, g.Index(x, y), massKg, density, tally);
                return;
            }
            float inside = massKg * wIn / wAll;
            if (tally != null) tally.OffGridKg += massKg - inside;
            if (wIn <= 0f) return;
            for (int y = cy0; y <= cy1; y++)
            for (int x = cx0; x <= cx1; x++)
            {
                float w = Weight(g, x, y, center, along, across, sigma);
                if (w > 0f) Place(g, g.Index(x, y), inside * w / wIn, density, tally);
            }
        }

        private static float Weight(SnowGrid g, int x, int y, Float2 c, Float2 along, Float2 across, Float2 sigma)
        {
            Float2 d = g.CellCenter(x, y) - c;
            float a = Float2.Dot(d, along) / M.Max(sigma.x, 1e-3f);
            float b = Float2.Dot(d, across) / M.Max(sigma.y, 1e-3f);
            float q = a * a + b * b;
            return q > 6.25f ? 0f : M.Exp(-0.5f * q);
        }

        private static void Place(SnowGrid g, int i, float kg, float density, LandingTally? tally)
        {
            float area = g.CellSize * g.CellSize;
            g.AddSnow(i, kg / area, density);
            if (tally == null) return;
            if (g.Solid[i] != 0) tally.OnSolidKg += kg;
            byte f = g.Feature[i];
            if (f < LandingTally.Kinds) tally.ByFeature[f] += kg;
            if (tally.Zones != null && tally.Zones[i] < tally.ByZone.Length) tally.ByZone[tally.Zones[i]] += kg;
        }
    }
}
