using SnowSim.Core.Snow;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace SnowSim.Snow
{
    /// <summary>
    /// The snow heightfield the surface shader reads: one RGBAHalf texel per grid cell,
    /// R = ground height (m), G = snow depth (m), B = density / 1000, A = reserved (zones, U4).
    /// Texel (x, y) = cell (x, y); bilinear, clamped. Packed by a Burst job straight into the
    /// texture's CPU memory in LateUpdate (after the frame's snow jobs complete), uploaded with
    /// Apply(false), and published as shader globals.
    /// </summary>
    [RequireComponent(typeof(SnowWorld))]
    public sealed class SnowSurfaceTexture : MonoBehaviour
    {
        public static readonly int HeightId = Shader.PropertyToID("_SnowSim_Height");
        public static readonly int GridOriginId = Shader.PropertyToID("_SnowSim_GridOrigin");
        public static readonly int CellSizeId = Shader.PropertyToID("_SnowSim_CellSize");
        public static readonly int GridSizeId = Shader.PropertyToID("_SnowSim_GridSize");

        public Texture2D Texture { get; private set; }
        private SnowWorld _world;

        public static SnowSurfaceTexture Attach(SnowWorld world)
        {
            var t = world.gameObject.AddComponent<SnowSurfaceTexture>();
            t.Init(world);
            return t;
        }

        private void Init(SnowWorld world)
        {
            _world = world;
            Texture = CreateTexture(world.Grid.Width, world.Grid.Height);
            Pack(world.Pinned, Texture);
            SetGlobals(world.Grid, Texture);
        }

        private void LateUpdate()
        {
            if (_world == null || _world.Pinned == null) return;
            _world.CompleteJobs();
            Pack(_world.Pinned, Texture);
            SetGlobals(_world.Grid, Texture);
        }

        private void OnDestroy()
        {
            if (Texture != null) Destroy(Texture);
            Texture = null;
        }

        public static Texture2D CreateTexture(int width, int height) =>
            new Texture2D(width, height, TextureFormat.RGBAHalf, mipChain: false, linear: true)
            {
                name = "SnowSim_Height",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };

        /// <summary>Pack the grid into the texture and upload it. No snow job may be running.</summary>
        public static void Pack(PinnedGrid p, Texture2D tex)
        {
            new PackHeightJob
            {
                Ground = p.Ground, Depth = p.Depth, Swe = p.Swe, Texels = tex.GetPixelData<half4>(0),
            }.Schedule(p.Count, 1024).Complete();
            tex.Apply(false);
        }

        /// <summary>_SnowSim_Height, _SnowSim_GridOrigin (x, 0, z, 0), _SnowSim_CellSize,
        /// _SnowSim_GridSize (W, H, 1/W, 1/H).</summary>
        public static void SetGlobals(SnowGrid g, Texture2D tex)
        {
            Shader.SetGlobalTexture(HeightId, tex);
            Shader.SetGlobalVector(GridOriginId, new Vector4(g.Origin.x, 0f, g.Origin.y, 0f));
            Shader.SetGlobalFloat(CellSizeId, g.CellSize);
            Shader.SetGlobalVector(GridSizeId, new Vector4(g.Width, g.Height, 1f / g.Width, 1f / g.Height));
        }

        [BurstCompile(CompileSynchronously = true)]
        private struct PackHeightJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> Ground, Depth, Swe;
            [WriteOnly] public NativeArray<half4> Texels;

            public void Execute(int i)
            {
                float rho = SnowCell.Density(Swe[i], Depth[i]);
                Texels[i] = new half4((half)Ground[i], (half)Depth[i], (half)(rho * 0.001f), half.zero);
            }
        }
    }
}
