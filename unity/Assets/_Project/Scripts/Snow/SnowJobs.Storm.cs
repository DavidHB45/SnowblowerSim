using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace SnowSim.Snow
{
    // Drift (two passes + CommitJob), snowfall and settle/melt. Each job calls only Core kernels.

    /// <summary>Drift pass 1: each cell's limited outflow fluxes along X and Y.</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct DriftOutflowJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> Swe, Depth, Ground;
        [ReadOnly] public NativeArray<byte> Solid;
        [WriteOnly] public NativeArray<float> Qx, Qy;
        public int Width, Height;
        public float CellSize, SnowTempC, Dt;
        public Float2 Wind;

        public void Execute(int i)
        {
            DriftKernel.Outflow(Swe.AsReadOnlySpan(), Depth.AsReadOnlySpan(), Ground.AsReadOnlySpan(),
                Solid.AsReadOnlySpan(), Width, Height, i % Width, i / Width, CellSize, Wind, SnowTempC, Dt,
                out float qx, out float qy);
            Qx[i] = qx;
            Qy[i] = qy;
        }
    }

    /// <summary>Drift pass 2: each cell's net swe and depth change.</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct DriftApplyJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> Swe, Depth, Qx, Qy;
        [ReadOnly] public NativeArray<byte> Solid;
        [WriteOnly] public NativeArray<float> DSwe, DDepth;
        public int Width, Height;
        public float CellSize, Dt;
        public Float2 Wind;

        public void Execute(int i)
        {
            DriftKernel.Apply(Swe.AsReadOnlySpan(), Depth.AsReadOnlySpan(), Solid.AsReadOnlySpan(),
                Qx.AsReadOnlySpan(), Qy.AsReadOnlySpan(), Width, Height, i % Width, i / Width, CellSize,
                Wind, Dt, out float ds, out float dd);
            DSwe[i] = ds;
            DDepth[i] = dd;
        }
    }

    /// <summary>Snowfall: this step's snow and rain at every cell (SnowfallKernel).</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct SnowfallJob : IJobParallelFor
    {
        public NativeArray<float> Swe, Depth;
        public float Snow, Rain, Density;

        public void Execute(int i) => SnowfallKernel.Apply(Swe.AsSpan(), Depth.AsSpan(), i, Snow, Rain, Density);
    }

    /// <summary>Settlement and melt at every cell (SettleKernel).</summary>
    [BurstCompile(CompileSynchronously = true)]
    public struct SettleMeltJob : IJobParallelFor
    {
        public NativeArray<float> Swe, Depth;
        [ReadOnly] public NativeArray<byte> Surface;
        public float AirTempC, Dt;

        public void Execute(int i) =>
            SettleKernel.Apply(Swe.AsSpan(), Depth.AsSpan(), Surface.AsReadOnlySpan(), i, AirTempC, Dt);
    }
}
