using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Single-cell snow math, shared by <see cref="SnowGrid"/>'s instance methods and the per-cell
    /// kernels (one copy, so Core and the Burst jobs can never drift apart). Burst-compatible:
    /// static, blittable refs, no allocations, no exceptions.
    /// </summary>
    public static class SnowCell
    {
        /// <summary>Bulk density (kg/m³), 0 for an empty cell.</summary>
        public static float Density(float swe, float depth) => depth > 1e-6f ? swe / depth : 0f;

        /// <summary>Add snow mass (kg/m²) at a density, keeping mass and volume consistent.</summary>
        public static void Add(ref float swe, ref float depth, float addSwe, float density)
        {
            if (addSwe <= 0f) return;
            swe += addSwe;
            depth += addSwe / M.Max(density, SnowFormulas.MinDensity);
        }

        /// <summary>Remove up to `amount` kg/m² from the top of a cell. Returns what was removed.</summary>
        public static float Remove(ref float swe, ref float depth, float amount)
        {
            float take = M.Min(amount, swe);
            if (take <= 0f) return 0f;
            float rho = Density(swe, depth);
            swe -= take;
            depth = swe <= 1e-6f ? 0f : M.Max(0f, depth - take / M.Max(rho, SnowFormulas.MinDensity));
            if (swe <= 1e-6f) swe = 0f;
            return take;
        }
    }
}
