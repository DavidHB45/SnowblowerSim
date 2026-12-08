#ifndef SNOWSIM_SURFACE_DEPTH_INCLUDED
#define SNOWSIM_SURFACE_DEPTH_INCLUDED

// ShadowCaster, DepthOnly and DepthNormals: the same displaced surface, no colour.

#include "SnowSurfaceCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

struct DepthAttributes
{
    float4 positionOS : POSITION;
    float2 cell : TEXCOORD0;
};

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
};

// Set by URP for the shadow pass (directional: direction; punctual: position).
float3 _LightDirection;
float3 _LightPosition;

DepthVaryings SnowShadowVertex(DepthAttributes input)
{
    SnowVertex v = DisplaceSnow(input.positionOS.xyz, input.cell);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDir = normalize(_LightPosition - v.positionWS);
#else
    float3 lightDir = _LightDirection;
#endif
    DepthVaryings o;
    o.positionWS = v.positionWS;
    o.normalWS = v.normalWS;
    o.positionCS = TransformWorldToHClip(ApplyShadowBias(v.positionWS, v.normalWS, lightDir));
    o.positionCS = ApplyShadowClamping(o.positionCS);
    return o;
}

DepthVaryings SnowDepthVertex(DepthAttributes input)
{
    SnowVertex v = DisplaceSnow(input.positionOS.xyz, input.cell);
    DepthVaryings o;
    o.positionWS = v.positionWS;
    o.normalWS = v.normalWS;
    o.positionCS = TransformWorldToHClip(v.positionWS);
    return o;
}

half4 SnowDepthFragment(DepthVaryings input) : SV_Target
{
    return 0;
}

half4 SnowDepthNormalsFragment(DepthVaryings input) : SV_Target
{
    float3 n = SnowPixelNormal(input.positionWS, input.normalWS);
#if defined(_GBUFFER_NORMALS_OCT)
    float2 oct = PackNormalOctQuadEncode(n);
    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
#else
    return half4(NormalizeNormalPerPixel(n), 0.0);
#endif
}

#endif
