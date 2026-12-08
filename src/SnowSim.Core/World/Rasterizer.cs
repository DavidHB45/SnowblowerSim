using System.Collections.Generic;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.World
{
    /// <summary>Burns district features into a snow grid: ground height, surface, feature, lot, solids.</summary>
    public static class Rasterizer
    {
        /// <summary>Rasterize `window` (axis-aligned, district-local meters) of a district.</summary>
        public static SnowGrid Rasterize(District d, OrientedRect window, float cellSize = SnowGrid.DefaultCellSize)
        {
            int w = (int)System.Math.Ceiling(2f * window.Half.x / cellSize);
            int h = (int)System.Math.Ceiling(2f * window.Half.y / cellSize);
            var g = new SnowGrid(w, h, cellSize, new Float2(window.MinX, window.MinY));
            for (int i = 0; i < g.Count; i++) g.Surface[i] = (byte)SurfaceType.Soil;

            var ordered = new List<Feature>(d.Features);
            ordered.Sort((a, b) => a.Layer.CompareTo(b.Layer));
            foreach (var f in ordered)
            {
                g.WorldToCell(new Float2(f.Rect.MinX, f.Rect.MinY), out int x0, out int y0);
                g.WorldToCell(new Float2(f.Rect.MaxX, f.Rect.MaxY), out int x1, out int y1);
                x0 = M.Clamp(x0, 0, w - 1); y0 = M.Clamp(y0, 0, h - 1);
                x1 = M.Clamp(x1, 0, w - 1); y1 = M.Clamp(y1, 0, h - 1);
                if (f.Rect.MaxX < window.MinX || f.Rect.MinX > window.MaxX || f.Rect.MaxY < window.MinY || f.Rect.MinY > window.MaxY) continue;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Float2 p = g.CellCenter(x, y);
                    if (!f.Rect.Contains(p)) continue;
                    int i = g.Index(x, y);
                    g.Feature[i] = (byte)f.Kind;
                    g.Surface[i] = (byte)f.Surface;
                    g.Lot[i] = f.LotId;
                    g.Ground[i] = f.HeightAt(p);
                    g.Solid[i] = (byte)(f.Solid ? 1 : 0);
                }
            }
            return g;
        }

        /// <summary>
        /// Window for working one lot: the lot, a strip of each neighbor, and the street out to
        /// its centerline (where the plow windrow and the "don't throw in the road" rule live).
        /// </summary>
        public static OrientedRect JobWindow(District d, Lot lot, float sideMargin = 4f)
        {
            float x0 = lot.Bounds.MinX - sideMargin, x1 = lot.Bounds.MaxX + sideMargin;
            float y0 = lot.Bounds.MinY, y1 = lot.Bounds.MaxY;
            if (d.Streets.Count > 0)
            {
                var s = d.Streets[0];
                if (lot.StreetSide > 0) y0 = M.Min(y0, s.Center.y - 1f);
                else y1 = M.Max(y1, s.Center.y + 1f);
            }
            return OrientedRect.FromMinMax(x0, y0, x1, y1);
        }

        /// <summary>Area (m²) covered by cells of a feature kind belonging to a lot.</summary>
        public static float Area(SnowGrid g, ushort lotId, FeatureKind kind)
        {
            int n = 0;
            for (int i = 0; i < g.Count; i++) if (g.Lot[i] == lotId && g.Feature[i] == (byte)kind) n++;
            return n * g.CellSize * g.CellSize;
        }
    }
}
