using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Ray vs the snow surface (ground + depth), for picking a point on the grid (debug pile drop,
    /// later aim tools). Marches in quarter-cell steps, then bisects the crossing. World axes:
    /// grid x → +X, grid y → +Z, heights along +Y.
    /// </summary>
    public static class GridRaycast
    {
        /// <summary>First hit of the ray (origin, unit dir) within maxDistance. False if it misses.</summary>
        public static bool Raycast(SnowGrid g, Float3 origin, Float3 dir, float maxDistance, out Float3 hit)
        {
            hit = default;
            float step = g.CellSize * 0.25f;
            float prevT = 0f;
            bool prevAbove = Above(g, origin, out bool prevIn);
            for (float t = step; t <= maxDistance; t += step)
            {
                var p = origin + dir * t;
                bool above = Above(g, p, out bool inside);
                if (inside && prevIn && prevAbove && !above)
                {
                    float lo = prevT, hi = t;
                    for (int k = 0; k < 12; k++)
                    {
                        float mid = 0.5f * (lo + hi);
                        if (Above(g, origin + dir * mid, out _)) lo = mid; else hi = mid;
                    }
                    hit = origin + dir * hi;
                    return true;
                }
                prevT = t;
                prevAbove = above;
                prevIn = inside;
            }
            return false;
        }

        /// <summary>Snow surface height (m) under world XZ, or false off the grid.</summary>
        public static bool SurfaceAt(SnowGrid g, float worldX, float worldZ, out float height)
        {
            g.WorldToCell(new Float2(worldX, worldZ), out int x, out int y);
            height = 0f;
            if (!g.InBounds(x, y)) return false;
            height = g.SurfaceHeight(g.Index(x, y));
            return true;
        }

        private static bool Above(SnowGrid g, Float3 p, out bool inside)
        {
            inside = SurfaceAt(g, p.x, p.z, out float h);
            return !inside || p.y > h;
        }
    }
}
