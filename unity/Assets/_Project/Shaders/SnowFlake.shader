// Falling snow flakes (Snowfall.cs): soft round billboards, lit per vertex by the main light,
// the ambient probe and additional lights, so a street or pole light catches the snow at night.
Shader "SnowSim/SnowFlake"
{
    Properties
    {
        _Color ("Flake", Color) = (0.95, 0.97, 1.0, 0.85)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FlakeVertex
            #pragma fragment FlakeFragment
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings FlakeVertex(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                Light main = GetMainLight();
                half3 light = SampleSH(half3(0, 1, 0)) + main.color * 0.6;
            #if (defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)) && !USE_CLUSTER_LIGHT_LOOP
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; ++i)
                {
                    Light l = GetAdditionalLight(i, positionWS);
                    light += l.color * l.distanceAttenuation;
                }
            #endif
                o.color = half4(_Color.rgb * input.color.rgb * light, _Color.a * input.color.a);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 FlakeFragment(Varyings input) : SV_Target
            {
                half r = length(input.uv - 0.5) * 2.0;
                half alpha = input.color.a * saturate(1.0 - r * r);
                return half4(MixFog(input.color.rgb, input.fogFactor), alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
