using NUnit.Framework;
using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Snow;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowSim.Tests.EditMode
{
    public class SnowSurfaceMeshTests
    {
        [Test]
        public void Chunks_CoverTheGrid_With16BitMeshes()
        {
            var g = new SnowGrid(150, 70, 0.1f, new Float2(-7.5f, -3.5f));
            var root = SnowSurfaceMesh.Build(null, g, 8, material: null);
            try
            {
                var filters = root.GetComponentsInChildren<MeshFilter>();
                Assert.AreEqual(3 * 2, filters.Length, "150 x 70 cells -> 3 x 2 chunks");
                int vertices = 0;
                var all = new Bounds();
                foreach (var f in filters)
                {
                    var m = f.sharedMesh;
                    Assert.AreEqual(IndexFormat.UInt16, m.indexFormat);
                    Assert.LessOrEqual(m.vertexCount, 65 * 65);
                    Assert.AreEqual(8, f.gameObject.layer);
                    Assert.GreaterOrEqual(m.bounds.max.y, SnowSurfaceMesh.MaxSnowDepth);
                    vertices += m.vertexCount;
                    if (all.size == Vector3.zero) all = m.bounds; else all.Encapsulate(m.bounds);
                }
                // Shared seams: 150 + 1 seam column ×  (70 + 1 seam row) vertices in total.
                Assert.AreEqual((150 + 2) * (70 + 1), vertices);
                Assert.AreEqual(-7.5f, all.min.x, 1e-4f);
                Assert.AreEqual(7.5f, all.max.x, 1e-4f);
                Assert.AreEqual(-3.5f, all.min.z, 1e-4f);
                Assert.AreEqual(3.5f, all.max.z, 1e-4f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Vertex_CarriesItsCell_AndSitsOnTheCellCentre()
        {
            var g = new SnowGrid(10, 10);
            g.Surface[g.Index(3, 4)] = 1; // asphalt
            var mesh = SnowSurfaceMesh.BuildChunk(g, 0, 0);
            int v = 4 * 10 + 3;
            Assert.AreEqual(new Vector2(3, 4), mesh.uv[v]);
            Assert.AreEqual(0.35f, mesh.vertices[v].x, 1e-5f);
            Assert.AreEqual(0.45f, mesh.vertices[v].z, 1e-5f);
            Assert.AreEqual((Color)SurfaceColors.Bare(1), (Color)mesh.colors32[v]);
            Assert.AreEqual(0f, mesh.vertices[0].x, 1e-6f, "first vertex at the grid edge");
            Assert.AreEqual(1f, mesh.vertices[9].x, 1e-6f, "last vertex at the grid edge");
            Object.DestroyImmediate(mesh);
        }
    }
}
