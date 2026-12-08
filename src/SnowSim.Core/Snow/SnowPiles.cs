using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>Drop a pile of snow on the grid (debug and test setups: watch it slump).</summary>
    public static class SnowPiles
    {
        /// <summary>
        /// Add a flat-topped column `height` m deep over a disc of `radius` m centred on world XZ,
        /// at `density` kg/m³, skipping solid cells. Returns the mass added (kg).
        /// </summary>
        public static double DropColumn(SnowGrid g, Float2 centre, float height, float radius, float density)
        {
            g.WorldToCell(centre, out int cx, out int cy);
            int r = (int)System.Math.Ceiling(radius / g.CellSize);
            double added = 0;
            for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (!g.InBounds(x, y)) continue;
                int i = g.Index(x, y);
                if (g.Solid[i] != 0) continue;
                var c = g.CellCenter(x, y);
                float dx = c.x - centre.x, dy = c.y - centre.y;
                if (dx * dx + dy * dy > radius * radius) continue;
                float swe = height * density;
                g.AddSnow(i, swe, density);
                added += swe;
            }
            return added * g.CellSize * g.CellSize;
        }
    }
}
