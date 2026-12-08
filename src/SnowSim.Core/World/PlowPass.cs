using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.World
{
    /// <summary>
    /// The city plow goes by: it scrapes the street and leaves a dense ridge along the curb —
    /// right across the mouth of every driveway you just cleared.
    /// </summary>
    public static class PlowPass
    {
        public const float ResidualDepth = 0.01f;
        public const float WindrowDensity = 450f;
        public const float BandWidth = 0.7f;
        public const float ApronReach = 1.4f;

        /// <summary>Plow every street cell in the grid. Returns the mass moved (kg).</summary>
        public static float Apply(SnowGrid g)
        {
            float moved = 0f, area = g.CellSize * g.CellSize;
            for (int x = 0; x < g.Width; x++)
            {
                // Find the street run in this column and its edges.
                int lo = -1, hi = -1;
                float sum = 0f;
                for (int y = 0; y < g.Height; y++)
                {
                    int i = g.Index(x, y);
                    if (g.Feature[i] != (byte)FeatureKind.Street) continue;
                    if (lo < 0) lo = y;
                    hi = y;
                    if (g.Depth[i] > ResidualDepth)
                        sum += g.RemoveSnow(i, (g.Depth[i] - ResidualDepth) * g.Density(i));
                }
                if (lo < 0 || sum <= 0f) continue;
                moved += sum * area;
                // A window that clips the street holds only one curb; put the ridge on the edges we have.
                bool lowEdge = lo > 0, highEdge = hi < g.Height - 1;
                if (!lowEdge && !highEdge) { highEdge = true; }
                float share = sum / ((lowEdge ? 1 : 0) + (highEdge ? 1 : 0));
                if (lowEdge) Ridge(g, x, lo, -1, share);
                if (highEdge) Ridge(g, x, hi, +1, share);
            }
            return moved;
        }

        /// <summary>Deposit a column's share (kg/m² × cell) at a street edge; into the apron if there's a curb cut.</summary>
        private static void Ridge(SnowGrid g, int x, int edgeY, int dir, float sweCellSum)
        {
            int beyond = edgeY + dir;
            bool apron = g.InBounds(x, beyond) && g.Feature[g.Index(x, beyond)] == (byte)FeatureKind.Apron;
            int band = M.Max(1, (int)(BandWidth / g.CellSize));
            int reach = apron ? (int)(ApronReach / g.CellSize) : 0;
            int n = band + reach;
            float per = sweCellSum / n;
            for (int k = 0; k < band; k++) Put(g, x, edgeY - dir * k, per);
            for (int k = 1; k <= reach; k++) Put(g, x, edgeY + dir * k, per);
        }

        private static void Put(SnowGrid g, int x, int y, float swe)
        {
            if (!g.InBounds(x, y)) return;
            g.AddSnow(g.Index(x, y), swe, WindrowDensity);
        }
    }
}
