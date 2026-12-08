using SnowSim.Core.Snow;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace SnowSim.Snow
{
    // Slump as three parallel passes + commit. Each job writes only its own cell and calls only
    // Core's SlumpKernel, so it matches SnowGrid.StepSlump (≤ 1e-5: Burst's double tan vs .NET's).

    /// <summary>Slump pass 0: tan of each cell's repose angle into the scratch array (R3).</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct SlumpTanJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> Swe, Depth;
        [WriteOnly] public NativeArray<float> Tan;
        public float SnowTempC;

        public void Execute(int i) =>
            Tan[i] = SlumpKernel.TanRepose(Swe.AsReadOnlySpan(), Depth.AsReadOnlySpan(), i, SnowTempC);
    }

    /// <summary>Slump pass 1: each cell's outflow supply scale.</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct SlumpOutflowJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> Depth, Ground, Tan;
        [ReadOnly] public NativeArray<byte> Solid;
        [WriteOnly] public NativeArray<float> Scale;
        public int Width, Height;
        public float CellSize;

        public void Execute(int i) =>
            Scale[i] = SlumpKernel.OutflowScale(Depth.AsReadOnlySpan(), Ground.AsReadOnlySpan(),
                Solid.AsReadOnlySpan(), Tan.AsReadOnlySpan(), Width, Height, i % Width, i / Width, CellSize);
    }

    /// <summary>Slump pass 2: each cell's net swe and depth change.</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct SlumpApplyJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> Swe, Depth, Ground, Tan, Scale;
        [ReadOnly] public NativeArray<byte> Solid;
        [WriteOnly] public NativeArray<float> DSwe, DDepth;
        public int Width, Height;
        public float CellSize;

        public void Execute(int i)
        {
            SlumpKernel.Apply(Swe.AsReadOnlySpan(), Depth.AsReadOnlySpan(), Ground.AsReadOnlySpan(),
                Solid.AsReadOnlySpan(), Tan.AsReadOnlySpan(), Scale.AsReadOnlySpan(),
                Width, Height, i % Width, i / Width, CellSize, out float ds, out float dd);
            DSwe[i] = ds;
            DDepth[i] = dd;
        }
    }

    /// <summary>Commit for slump and drift: add each cell's net change (CommitKernel).</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct CommitJob : IJobParallelFor
    {
        public NativeArray<float> Swe, Depth;
        [ReadOnly] public NativeArray<float> DSwe, DDepth;

        public void Execute(int i) =>
            CommitKernel.Apply(Swe.AsSpan(), Depth.AsSpan(), DSwe.AsReadOnlySpan(), DDepth.AsReadOnlySpan(), i);
    }
}
