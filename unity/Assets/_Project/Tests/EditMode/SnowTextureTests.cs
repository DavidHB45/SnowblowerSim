using NUnit.Framework;
using SnowSim.Core.Snow;
using SnowSim.Snow;
using Unity.Mathematics;
using UnityEngine;

namespace SnowSim.Tests.EditMode
{
    public class SnowTextureTests
    {
        [Test]
        public void PackedTexels_EqualTheGrid_AtHalfPrecision()
        {
            var g = TestYards.Seeded(21UL, 96, 64);
            var tex = SnowSurfaceTexture.CreateTexture(g.Width, g.Height);
            try
            {
                using (var p = new PinnedGrid(g)) SnowSurfaceTexture.Pack(p, tex);
                Assert.AreEqual(TextureFormat.RGBAHalf, tex.format);
                Assert.AreEqual(FilterMode.Bilinear, tex.filterMode);
                Assert.AreEqual(TextureWrapMode.Clamp, tex.wrapMode);
                var texels = tex.GetPixelData<half4>(0);
                Assert.AreEqual(g.Count, texels.Length);
                for (int i = 0; i < g.Count; i++)
                {
                    half4 t = texels[i];
                    Assert.AreEqual((float)(half)g.Ground[i], (float)t.x, $"ground[{i}]");
                    Assert.AreEqual((float)(half)g.Depth[i], (float)t.y, $"depth[{i}]");
                    Assert.AreEqual((float)(half)(g.Density(i) * 0.001f), (float)t.z, $"density[{i}]");
                    Assert.AreEqual(0f, (float)t.w, $"zones[{i}]");
                }
                // Texel (x, y) is cell (x, y): check one off-diagonal cell through GetPixel too.
                int x = 37, y = 11;
                Assert.AreEqual(g.Depth[g.Index(x, y)], tex.GetPixel(x, y).g, 2e-3f);
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void Globals_DescribeTheGrid()
        {
            var g = new SnowGrid(50, 30, 0.1f, new SnowSim.Core.Maths.Float2(-2.5f, 4f));
            var tex = SnowSurfaceTexture.CreateTexture(g.Width, g.Height);
            try
            {
                SnowSurfaceTexture.SetGlobals(g, tex);
                Assert.AreSame(tex, Shader.GetGlobalTexture(SnowSurfaceTexture.HeightId));
                Assert.AreEqual(new Vector4(-2.5f, 0f, 4f, 0f), Shader.GetGlobalVector(SnowSurfaceTexture.GridOriginId));
                Assert.AreEqual(0.1f, Shader.GetGlobalFloat(SnowSurfaceTexture.CellSizeId), 1e-6f);
                Assert.AreEqual(new Vector4(50f, 30f, 1f / 50f, 1f / 30f), Shader.GetGlobalVector(SnowSurfaceTexture.GridSizeId));
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }
    }
}
