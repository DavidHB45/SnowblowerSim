#ifndef SNOWSIM_SURFACE_FORWARD_INCLUDED
#define SNOWSIM_SURFACE_FORWARD_INCLUDED

// ForwardLit: main light with shadows, additional lights (point/spot, with shadows), SH ambient,
// fog. Snow is bright with soft wrap lighting and blue-tinted shade; packed snow is greyer and
// smoother; bare cells show their SurfaceType colour (vertex colour).

#include "SnowSurfaceCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float2 cell : TEXCOORD0;
    half4 color : COLOR;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 snow : TEXCOORD2; // depth (m), density / 1000, unused
    half3 bare : TEXCOORD3;
    half fogFactor : TEXCOORD4;
};

Varyings SnowForwardVertex(Attributes input)
{
    SnowVertex v = DisplaceSnow(input.positionOS.xyz, input.cell);
    Varyings o;
    o.positionWS = v.positionWS;
    o.normalWS = v.normalWS;
    o.positionCS = TransformWorldToHClip(v.positionWS);
    o.snow = float3(v.cell.depth, v.cell.density, 0.0);
    o.bare = SRGBToLinear(input.color.rgb);
    o.fogFactor = ComputeFogFactor(o.positionCS.z);
    return o;
}

struct SnowLook
{
    half3 albedo;
    half wrap;
    half specular;
    half specPower;
    half coverage;
};

SnowLook EvaluateLook(float depth, float density, half3 bare)
{
    SnowLook s;
    s.coverage = smoothstep(SNOW_BARE_DEPTH, SNOW_FULL_DEPTH, depth);
    half packed = smoothstep(SNOW_PACKED - 0.04, SNOW_PACKED + 0.02, density);
    half3 snow = lerp(_SnowColor.rgb, _PackedColor.rgb, packed);
    s.albedo = lerp(bare, snow, s.coverage);
    s.wrap = _Wrap * s.coverage * (1.0 - 0.6 * packed);
    s.specular = lerp(0.02, lerp(0.05, 0.14, packed), s.coverage);
    s.specPower = lerp(24.0, lerp(40.0, 140.0, packed), s.coverage);
    return s;
}

half3 ShadeLight(Light light, SnowLook s, half3 n, half3 viewDir)
{
    half ndl = dot(n, light.direction);
    half diffuse = saturate((ndl + s.wrap) / (1.0 + s.wrap));
    half3 h = SafeNormalize(light.direction + viewDir);
    half spec = s.specular * pow(saturate(dot(n, h)), s.specPower) * step(0.0, ndl);
    half atten = light.distanceAttenuation * light.shadowAttenuation;
    // Light that reaches snow only through wrap (terminator, shade) picks up the blue tint.
    half3 tint = lerp(_ShadowTint.rgb, half3(1, 1, 1), saturate(ndl * 2.0 + 0.2 + (1.0 - s.coverage)));
    return light.color * atten * (s.albedo * diffuse * tint + spec);
}

half4 SnowForwardFragment(Varyings input) : SV_Target
{
    float3 n = SnowPixelNormal(input.positionWS, input.normalWS);
    half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
    SnowLook s = EvaluateLook(input.snow.x, input.snow.y, input.bare);

    InputData inputData = (InputData)0;
    inputData.positionWS = input.positionWS;
    inputData.normalWS = n;
    inputData.viewDirectionWS = viewDir;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    half4 shadowMask = half4(1, 1, 1, 1);

    half3 ambient = SampleSH(n) * s.albedo * lerp(half3(1, 1, 1), _ShadowTint.rgb, s.coverage);
    half3 color = ambient + ShadeLight(GetMainLight(inputData.shadowCoord, input.positionWS, shadowMask), s, n, viewDir);

#if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();
    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        color += ShadeLight(GetAdditionalLight(lightIndex, input.positionWS, shadowMask), s, n, viewDir);
    }
    #endif
    LIGHT_LOOP_BEGIN(pixelLightCount)
        color += ShadeLight(GetAdditionalLight(lightIndex, input.positionWS, shadowMask), s, n, viewDir);
    LIGHT_LOOP_END
#endif

    color = MixFog(color, input.fogFactor);
    return half4(color, 1.0);
}

#endif
