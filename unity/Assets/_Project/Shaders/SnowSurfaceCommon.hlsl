#ifndef SNOWSIM_SURFACE_COMMON_INCLUDED
#define SNOWSIM_SURFACE_COMMON_INCLUDED

// Shared by every SnowSurface pass: the heightfield globals (SnowSurfaceTexture.cs), the
// material constants, and the vertex displacement. One texel per sim cell:
// R ground (m), G snow depth (m), B density / 1000, A reserved (zones, U4).

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_SnowSim_Height);
SAMPLER(sampler_SnowSim_Height);
float4 _SnowSim_GridOrigin; // (x, 0, z, 0) world position of the grid's (0, 0) corner
float _SnowSim_CellSize;    // m
float4 _SnowSim_GridSize;   // (W, H, 1/W, 1/H)

CBUFFER_START(UnityPerMaterial)
    half4 _SnowColor;
    half4 _PackedColor;
    half4 _ShadowTint;
    half _Wrap;
    half _CutStep;
CBUFFER_END

#define SNOW_BARE_DEPTH 0.004   // SnowGrid.BareDepth
#define SNOW_FULL_DEPTH 0.03    // full coverage
#define SNOW_PACKED 0.4         // SnowFormulas.PackedDensity / 1000

struct SnowCell
{
    float ground;
    float depth;
    float density; // kg/m³ / 1000
};

// Exact texel for cell c (sampled at its centre, so bilinear filtering returns the texel itself).
SnowCell LoadSnowCell(int2 c)
{
    c = clamp(c, int2(0, 0), int2(_SnowSim_GridSize.xy) - 1);
    float2 uv = (float2(c) + 0.5) * _SnowSim_GridSize.zw;
    float4 t = SAMPLE_TEXTURE2D_LOD(_SnowSim_Height, sampler_SnowSim_Height, uv, 0);
    SnowCell s;
    s.ground = t.r;
    s.depth = max(t.g, 0.0);
    s.density = t.b;
    return s;
}

float SnowSurfaceHeight(int2 c)
{
    SnowCell s = LoadSnowCell(c);
    return s.ground + s.depth;
}

// One-sided across a step: a cell beside a cut edge (> _CutStep) takes its slope from the side
// that isn't the cut, so the plateau and the cleared floor stay flat and the wall stays sharp.
float SnowSlope(float hMinus, float h0, float hPlus, float cs)
{
    float dm = h0 - hMinus, dp = hPlus - h0;
    bool cutM = abs(dm) > _CutStep, cutP = abs(dp) > _CutStep;
    if (cutM && !cutP) return dp / cs;
    if (cutP && !cutM) return dm / cs;
    return (dm + dp) / (2.0 * cs);
}

struct SnowVertex
{
    float3 positionWS;
    float3 normalWS;
    SnowCell cell;
};

// positionOS: the flat chunk vertex (y = 0); cellXY: uv0, the vertex's cell.
SnowVertex DisplaceSnow(float3 positionOS, float2 cellXY)
{
    int2 c = int2(cellXY + 0.5);
    SnowVertex v;
    v.cell = LoadSnowCell(c);
    float h0 = v.cell.ground + v.cell.depth;
    v.positionWS = TransformObjectToWorld(positionOS);
    v.positionWS.y += h0;
    float cs = _SnowSim_CellSize;
    float sx = SnowSlope(SnowSurfaceHeight(c - int2(1, 0)), h0, SnowSurfaceHeight(c + int2(1, 0)), cs);
    float sz = SnowSlope(SnowSurfaceHeight(c - int2(0, 1)), h0, SnowSurfaceHeight(c + int2(0, 1)), cs);
    v.normalWS = normalize(float3(-sx, 1.0, -sz));
    return v;
}

// Per-pixel normal: the smooth vertex normal, except on steep facets (cut walls, curb faces),
// which use their own facet normal so a fresh cut reads as a crisp wall of snow.
float3 SnowPixelNormal(float3 positionWS, float3 smoothNormalWS)
{
    float3 n = normalize(smoothNormalWS);
    float3 facet = cross(ddy(positionWS), ddx(positionWS));
    float len = length(facet);
    if (len < 1e-10) return n;
    facet /= len;
    if (dot(facet, n) < 0.0) facet = -facet;
    float steep = smoothstep(0.35, 0.65, 1.0 - facet.y);
    return normalize(lerp(n, facet, steep));
}

#endif
