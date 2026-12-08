// SnowSim surface: ground and snow in one mesh, displaced by the sim's heightfield texture
// (_SnowSim_Height, see SnowSurfaceTexture.cs and SnowSurfaceMesh.cs). Hand-written URP.
Shader "SnowSim/SnowSurface"
{
    Properties
    {
        _SnowColor ("Fresh snow", Color) = (0.93, 0.95, 0.98, 1)
        _PackedColor ("Packed snow", Color) = (0.70, 0.71, 0.74, 1)
        _ShadowTint ("Shade tint", Color) = (0.78, 0.86, 1.0, 1)
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.35
        _CutStep ("Cut edge step (m)", Range(0.01, 0.2)) = 0.05
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SnowForwardVertex
            #pragma fragment SnowForwardFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog

            #include "SnowSurfaceForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SnowShadowVertex
            #pragma fragment SnowDepthFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "SnowSurfaceDepth.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SnowDepthVertex
            #pragma fragment SnowDepthFragment

            #include "SnowSurfaceDepth.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SnowDepthVertex
            #pragma fragment SnowDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            #include "SnowSurfaceDepth.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
