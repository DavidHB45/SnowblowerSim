namespace SnowSim.Core.Maths
{
    /// <summary>
    /// Deterministic PCG32 generator. Blittable and identical on every platform, so a seed
    /// always builds the same city, storms and outcomes (dotnet tests, Unity, Burst).
    /// </summary>
    public struct Rng
    {
        private ulong _state;
        private const ulong Mult = 6364136223846793005UL;
        private const ulong Inc = 1442695040888963407UL;

        public Rng(ulong seed)
        {
            _state = 0UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        /// <summary>Derive an independent stream, e.g. per lot or per storm.</summary>
        public static Rng Derive(ulong seed, ulong stream) => new Rng(seed * 0x9E3779B97F4A7C15UL ^ (stream + 0x632BE59BD9B4E019UL));

        public uint NextUInt()
        {
            ulong old = _state;
            _state = old * Mult + Inc;
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        /// <summary>Uniform in [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public float Range(float lo, float hi) => lo + (hi - lo) * NextFloat();

        /// <summary>Uniform integer in [lo, hiExclusive).</summary>
        public int Range(int lo, int hiExclusive) => hiExclusive <= lo ? lo : lo + (int)(NextUInt() % (uint)(hiExclusive - lo));

        public bool Chance(float p) => NextFloat() < p;

        /// <summary>Standard normal via Box-Muller.</summary>
        public float Gaussian()
        {
            float u1 = M.Max(NextFloat(), 1e-7f), u2 = NextFloat();
            return M.Sqrt(-2f * (float)System.Math.Log(u1)) * M.Cos(2f * M.Pi * u2);
        }
    }
}
