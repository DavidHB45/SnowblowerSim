using System.Collections.Generic;
using SnowSim.Core.Snow;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowSim.Snow
{
    /// <summary>
    /// The one surface that shows ground and snow: 64 × 64-cell chunk meshes built in code, flat
    /// at y = 0 and displaced by SnowSurface.shader from _SnowSim_Height. Vertices sit on cell
    /// centres (the outer ring is pulled out to the grid edge), one vertex per sim cell, so every
    /// vertex reads exactly one texel and a fresh cut edge is never blurred across. uv0 carries the
    /// cell (x, y); the vertex colour carries the cell's bare-ground colour (SurfaceType is static).
    /// 16-bit indices; bounds padded for the deepest snow. Layer Environment.
    /// </summary>
    public static class SnowSurfaceMesh
    {
        public const int ChunkCells = 64;
        /// <summary>Deepest snow (m) the bounds allow for above the highest ground.</summary>
        public const float MaxSnowDepth = 3f;
        public const string ShaderName = "SnowSim/SnowSurface";

        public static GameObject Build(Transform parent, SnowGrid g, int layer, Material material = null)
        {
            var root = new GameObject("SnowSurface");
            root.transform.SetParent(parent, false);
            root.layer = layer;
            if (material == null) material = CreateMaterial();
            for (int cy = 0; cy * ChunkCells < g.Height - 1; cy++)
            for (int cx = 0; cx * ChunkCells < g.Width - 1; cx++)
            {
                var go = new GameObject($"Chunk_{cx}_{cy}");
                go.layer = layer;
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = BuildChunk(g, cx * ChunkCells, cy * ChunkCells);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return root;
        }

        public static Material CreateMaterial()
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError($"[SnowSurfaceMesh] Shader '{ShaderName}' not found (player builds: run SnowSim/Apply Project Settings).");
                return null;
            }
            return new Material(shader) { name = "SnowSurface (code)", hideFlags = HideFlags.DontSave };
        }

        /// <summary>Chunk mesh: vertices for cells [x0, x0+64] × [y0, y0+64] (clipped to the grid).</summary>
        public static Mesh BuildChunk(SnowGrid g, int x0, int y0)
        {
            int x1 = Mathf.Min(x0 + ChunkCells, g.Width - 1), y1 = Mathf.Min(y0 + ChunkCells, g.Height - 1);
            int nx = x1 - x0 + 1, ny = y1 - y0 + 1;
            var pos = new Vector3[nx * ny];
            var uv = new Vector2[nx * ny];
            var col = new Color32[nx * ny];
            float gMin = float.MaxValue, gMax = float.MinValue;
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int x = x0 + i, y = y0 + j, v = j * nx + i, c = g.Index(x, y);
                pos[v] = new Vector3(EdgeOrCentre(x, g.Width, g.CellSize) + g.Origin.x, 0f,
                                     EdgeOrCentre(y, g.Height, g.CellSize) + g.Origin.y);
                uv[v] = new Vector2(x, y);
                col[v] = SurfaceColors.Bare(g.Surface[c]);
                gMin = Mathf.Min(gMin, g.Ground[c]);
                gMax = Mathf.Max(gMax, g.Ground[c]);
            }
            var tris = new List<ushort>((nx - 1) * (ny - 1) * 6);
            for (int j = 0; j < ny - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                ushort a = (ushort)(j * nx + i), b = (ushort)(a + 1), c = (ushort)(a + nx), d = (ushort)(c + 1);
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh = new Mesh { name = $"SnowChunk_{x0}_{y0}", indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetIndices(tris, MeshTopology.Triangles, 0, calculateBounds: false);
            mesh.SetNormals(Up(pos.Length));
            var min = new Vector3(pos[0].x, gMin - 0.1f, pos[0].z);
            var max = new Vector3(pos[pos.Length - 1].x, gMax + MaxSnowDepth, pos[pos.Length - 1].z);
            mesh.bounds = new Bounds((min + max) * 0.5f, max - min);
            mesh.UploadMeshData(markNoLongerReadable: false);
            return mesh;
        }

        /// <summary>Cell centre, except the first and last cells, which reach the grid edge.</summary>
        private static float EdgeOrCentre(int i, int n, float cs) =>
            i == 0 ? 0f : i == n - 1 ? n * cs : (i + 0.5f) * cs;

        private static Vector3[] Up(int n)
        {
            var a = new Vector3[n];
            for (int k = 0; k < n; k++) a[k] = Vector3.up;
            return a;
        }
    }
}
