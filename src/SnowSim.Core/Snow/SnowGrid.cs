using SnowSim.Core.Maths;

namespace SnowSim.Core.Snow
{
    /// <summary>
    /// Reference snow heightfield (managed arrays). Unity mirrors the same layout in NativeArrays
    /// and runs the same per-cell kernels in Burst jobs. Cell (x, y): x along +X (east),
    /// y along +Z (north); index = y * Width + x. World position of cell center =
    /// Origin + ((x + 0.5) * CellSize, (y + 0.5) * CellSize).
    /// Conserved quantity is Swe (kg/m², water equivalent); Depth (m) carries density.
    /// </summary>
    public sealed partial class SnowGrid
    {
        public const float DefaultCellSize = 0.10f;
        /// <summary>A cell at or below this depth counts as cleared (two-stage residual is ~6 mm).</summary>
        public const float ClearDepth = 0.015f;
        /// <summary>A cell at or below this depth counts as bare pavement.</summary>
        public const float BareDepth = 0.004f;

        public readonly int Width;
        public readonly int Height;
        public readonly float CellSize;
        public readonly Float2 Origin;

        public readonly float[] Swe;
        public readonly float[] Depth;
        /// <summary>Solid ground height (m): terrain, curbs, driveway grade.</summary>
        public readonly float[] Ground;
        /// <summary>1 where an obstacle stands (house, car, tree trunk). Walls for slump and drift.</summary>
        public readonly byte[] Solid;
        /// <summary>World.SurfaceType per cell.</summary>
        public readonly byte[] Surface;
        /// <summary>World.FeatureKind per cell.</summary>
        public readonly byte[] Feature;
        /// <summary>Owning lot id per cell (0 = public: street, city sidewalk).</summary>
        public readonly ushort[] Lot;

        // Scratch buffers for two-pass kernels.
        internal readonly float[] ScratchA;
        internal readonly float[] ScratchB;
        internal readonly float[] ScratchC;
        internal readonly float[] ScratchD;

        public SnowGrid(int width, int height, float cellSize = DefaultCellSize, Float2 origin = default)
        {
            Width = width;
            Height = height;
            CellSize = cellSize;
            Origin = origin;
            int n = width * height;
            Swe = new float[n];
            Depth = new float[n];
            Ground = new float[n];
            Solid = new byte[n];
            Surface = new byte[n];
            Feature = new byte[n];
            Lot = new ushort[n];
            ScratchA = new float[n];
            ScratchB = new float[n];
            ScratchC = new float[n];
            ScratchD = new float[n];
        }

        public int Count => Width * Height;
        public int Index(int x, int y) => y * Width + x;
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public float Density(int i) => Depth[i] > 1e-6f ? Swe[i] / Depth[i] : 0f;
        public float SurfaceHeight(int i) => Ground[i] + Depth[i];

        public Float2 CellCenter(int x, int y) =>
            new Float2(Origin.x + (x + 0.5f) * CellSize, Origin.y + (y + 0.5f) * CellSize);

        /// <summary>World XZ to cell coordinates (floor). May be out of bounds.</summary>
        public void WorldToCell(Float2 p, out int x, out int y)
        {
            x = (int)System.Math.Floor((p.x - Origin.x) / CellSize);
            y = (int)System.Math.Floor((p.y - Origin.y) / CellSize);
        }

        /// <summary>Add snow mass (kg/m²) at a density, keeping mass and volume consistent.</summary>
        public void AddSnow(int i, float swe, float density)
        {
            if (swe <= 0f) return;
            Swe[i] += swe;
            Depth[i] += swe / M.Max(density, SnowFormulas.MinDensity);
        }

        /// <summary>Remove up to `swe` kg/m² from the top of a cell. Returns what was removed.</summary>
        public float RemoveSnow(int i, float swe)
        {
            float take = M.Min(swe, Swe[i]);
            if (take <= 0f) return 0f;
            float rho = Density(i);
            Swe[i] -= take;
            Depth[i] = Swe[i] <= 1e-6f ? 0f : M.Max(0f, Depth[i] - take / M.Max(rho, SnowFormulas.MinDensity));
            if (Swe[i] <= 1e-6f) Swe[i] = 0f;
            return take;
        }

        /// <summary>Fill every non-solid cell with uniform snow (tests, level setup).</summary>
        public void FillUniform(float depth, float density)
        {
            for (int i = 0; i < Count; i++)
            {
                if (Solid[i] != 0) continue;
                Depth[i] = depth;
                Swe[i] = depth * density;
            }
        }

        /// <summary>Total snow mass in kg.</summary>
        public double TotalMass()
        {
            double sum = 0;
            for (int i = 0; i < Count; i++) sum += Swe[i];
            return sum * CellSize * CellSize;
        }
    }
}
