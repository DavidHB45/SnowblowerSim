using SnowSim.Core.Maths;
using SnowSim.Core.Snow;

namespace SnowSim.Core.Machine
{
    public struct SweepResult
    {
        public float TakenKg;
        public float AverageDensity;
        /// <summary>Mean snow depth just ahead of the cutting edge (m), before this tick's take.</summary>
        public float DepthAhead;
        public float DensityAhead;
        /// <summary>Cells of exposed gravel the intake scraped (stones get thrown if not gravel-safe).</summary>
        public int GravelCellsScraped;
        public int CellsCovered;
    }

    /// <summary>The intake: takes snow from cells under the housing footprint.</summary>
    public static class IntakeSweep
    {
        /// <summary>
        /// Snow (kg/m²) a cell gives up to the intake. Everything above the scraper residual, up to
        /// the collapse height. Packed snow only partly breaks (PackCut). augerFactor is 1 for a
        /// working auger half, ~0.3 with its shear pin broken.
        /// </summary>
        public static float CellTake(float depth, float swe, float residual, float collapseHeight,
            float packCut, float augerFactor)
        {
            if (depth <= residual || swe <= 0f) return 0f;
            float rho = swe / depth;
            float d = M.Min(depth - residual, collapseHeight);
            if (rho >= SnowFormulas.PackedDensity) d *= packCut;
            return d * rho * augerFactor;
        }

        /// <summary>
        /// Take snow under the housing at `pose` from the grid, at most maxKg in total (free
        /// housing space). Reference implementation; Unity runs the same CellTake per cell.
        /// </summary>
        public static SweepResult Sweep(SnowGrid g, in MachinePose pose, in MachineStats s,
            int brokenShearPins, float maxKg)
        {
            var r = new SweepResult();
            float halfW = 0.5f * s.ClearingWidth, depthH = s.HousingDepth;
            float cellArea = g.CellSize * g.CellSize;
            Bounds(g, pose, halfW, depthH + 0.2f, out int x0, out int y0, out int x1, out int y1);

            float want = 0f, aheadDepth = 0f, aheadMass = 0f, takenVolume = 0f;
            int aheadN = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                float scale = pass == 0 ? 1f : (want > maxKg && want > 0f ? maxKg / want : 1f);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = g.Index(x, y);
                    if (g.Solid[i] != 0) continue;
                    Float2 d = g.CellCenter(x, y) - pose.Position;
                    float lat = Float2.Dot(d, pose.Right), fwd = Float2.Dot(d, pose.Forward);
                    if (lat < -halfW || lat > halfW || fwd < 0f) continue;
                    if (fwd > depthH)
                    {
                        if (pass == 0 && fwd <= depthH + 0.2f) { aheadDepth += g.Depth[i]; aheadMass += g.Swe[i]; aheadN++; }
                        continue;
                    }
                    float auger = AugerFactor(brokenShearPins, lat);
                    float take = CellTake(g.Depth[i], g.Swe[i], s.ResidualDepth, s.CollapseHeight, s.PackCut, auger);
                    if (pass == 0)
                    {
                        want += take * cellArea;
                        r.CellsCovered++;
                        if (!s.GravelSafe && g.Surface[i] == 4 && g.Depth[i] < 0.05f) r.GravelCellsScraped++;
                        continue;
                    }
                    float rho = g.Density(i);
                    float got = g.RemoveSnow(i, take * scale) * cellArea;
                    r.TakenKg += got;
                    if (rho > 0f) takenVolume += got / rho;
                }
            }
            r.AverageDensity = takenVolume > 1e-9f ? r.TakenKg / takenVolume : 0f;
            r.DepthAhead = aheadN > 0 ? aheadDepth / aheadN : 0f;
            r.DensityAhead = aheadDepth > 1e-5f ? aheadMass / aheadDepth : 0f;
            return r;
        }

        /// <summary>Auger half on the broken side barely feeds (left half breaks first).</summary>
        public static float AugerFactor(int brokenShearPins, float lateral)
        {
            if (brokenShearPins <= 0) return 1f;
            if (brokenShearPins >= 2) return 0.3f;
            return lateral < 0f ? 0.3f : 1f;
        }

        public static void Bounds(SnowGrid g, in MachinePose pose, float halfW, float depth,
            out int x0, out int y0, out int x1, out int y1)
        {
            Float2 a = pose.ToWorld(-halfW, 0f), b = pose.ToWorld(halfW, 0f);
            Float2 c = pose.ToWorld(-halfW, depth), d = pose.ToWorld(halfW, depth);
            float minX = M.Min(M.Min(a.x, b.x), M.Min(c.x, d.x)), maxX = M.Max(M.Max(a.x, b.x), M.Max(c.x, d.x));
            float minY = M.Min(M.Min(a.y, b.y), M.Min(c.y, d.y)), maxY = M.Max(M.Max(a.y, b.y), M.Max(c.y, d.y));
            g.WorldToCell(new Float2(minX, minY), out x0, out y0);
            g.WorldToCell(new Float2(maxX, maxY), out x1, out y1);
            x0 = M.Clamp(x0, 0, g.Width - 1); y0 = M.Clamp(y0, 0, g.Height - 1);
            x1 = M.Clamp(x1, 0, g.Width - 1); y1 = M.Clamp(y1, 0, g.Height - 1);
        }
    }
}
