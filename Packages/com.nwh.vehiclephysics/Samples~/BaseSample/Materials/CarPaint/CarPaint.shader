Shader "NWH/Vehicle/CarPaint"
{
    Properties
    {
        [Header(Base Paint)]
        _BaseMap("Albedo", 2D) = "white" {}
        _BaseColor("Base Color", Color) = (0.8, 0.1, 0.1, 1.0)
        _ShiftColor("Shift Color", Color) = (0.9, 0.4, 0.2, 1.0)
        _Metallic("Metallic", Range(0, 1)) = 0.9
        _Smoothness("Smoothness", Range(0, 1)) = 0.95

        [Header(Metallic Flakes)]
        _FlakeScale("Flake Scale", Range(10, 2000)) = 500
        _FlakeDensity("Flake Density", Range(0, 1)) = 0.7
        _FlakeIntensity("Flake Intensity", Range(0, 2)) = 0.5

        [Header(Color Shift)]
        _ColorShiftAmount("Color Shift Amount", Range(0, 1)) = 0.3
        _ColorShiftPower("Color Shift Power", Range(1, 10)) = 3

        [Header(Clear Coat)]
        _ClearCoat("Clear Coat", Range(0, 1)) = 1.0
        _ClearCoatRoughness("Clear Coat Roughness", Range(0, 1)) = 0.05
        _OrangePeelScale("Orange Peel Scale", Range(50, 2000)) = 320
        _OrangePeelStrength("Orange Peel Strength", Range(0, 1)) = 0.35
        [Normal] _ClearCoatNormalMap("Clear Coat Normal Map", 2D) = "bump" {}
        _ClearCoatNormalStrength("Clear Coat Normal Strength", Range(0, 1)) = 0.1

        [Header(Surface Maps)]
        [Normal] _NormalMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength", Range(0, 2)) = 1.0
        _MetallicGlossMap("Metallic (R) Smoothness (A)", 2D) = "white" {}
        _OcclusionMap("Occlusion (G)", 2D) = "white" {}
        _OcclusionStrength("Occlusion Strength", Range(0, 1)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex CarPaintPassVertex
            #pragma fragment CarPaintPassFragment

            // -------------------------------------
            // Universal Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _FORWARD_PLUS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintInput.hlsl"
            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintForwardPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #pragma multi_compile_instancing

            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE

            #pragma multi_compile_instancing

            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex CarPaintDepthNormalsVertex
            #pragma fragment CarPaintDepthNormalsFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile_instancing

            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintInput.hlsl"
            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintDepthNormalsPass.hlsl"
            ENDHLSL
        }

        // Without this the bodywork ghosts under TAA and motion blur, since the vehicle moves every frame.
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }

            ColorMask RG
            Cull Back

            HLSLPROGRAM
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature_local_vertex _ADD_PRECOMPUTED_VELOCITY

            #include "Packages/com.nwh.vehiclephysics/Shaders/CarPaint/CarPaintInput.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
