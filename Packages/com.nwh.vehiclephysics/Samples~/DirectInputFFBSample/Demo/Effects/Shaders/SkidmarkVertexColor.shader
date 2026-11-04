Shader "NWH/Skidmark"
{
    Properties
    {
        [MainTexture] _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0,4)) = 1
        [MainColor] _Color ("Tint", Color) = (0.05,0.05,0.05,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.1

        _Sheen ("Sheen (wet specular)", Range(0,1)) = 0.05
        _Fresnel ("Fresnel", Range(0,1)) = 0.05

        _RibAmount ("Tread Rib Amount", Range(0,1)) = 0
        _RibCount ("Tread Rib Count", Range(1,32)) = 8
        _RibDepth ("Tread Rib Depth", Range(0,1)) = 0.5

        _GranularAmount ("Granular Amount", Range(0,1)) = 0
        _GranularScale ("Granular Scale", Range(1,64)) = 24

        _BreakupAmount ("Length Breakup", Range(0,1)) = 0.3
        _BreakupScale ("Breakup Scale", Range(0.1,16)) = 3

        _EdgeOffset ("Edge Feather", Range(0.001,0.5)) = 0.15
        _EdgeFalloffExp ("Edge Falloff Exp", Range(0.5,8)) = 2
        _EdgeBerm ("Edge Berm", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+1"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_local __ _SKIDMARK_SIMPLE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
            };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float  _BumpScale, _Smoothness, _Sheen, _Fresnel;
                float  _RibAmount, _RibCount, _RibDepth;
                float  _GranularAmount, _GranularScale;
                float  _BreakupAmount, _BreakupScale;
                float  _EdgeOffset, _EdgeFalloffExp, _EdgeBerm;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs   nrmInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv         = TRANSFORM_TEX(input.uv, _MainTex);
                output.color      = input.color;
                output.normalWS   = nrmInputs.normalWS;
                output.tangentWS  = float4(nrmInputs.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                half4 albedoTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                // feather across width
                float e = max(_EdgeOffset, 1e-4);
                float edge = saturate(uv.x / e) * saturate((1.0 - uv.x) / e);
                edge = pow(edge, _EdgeFalloffExp);

                // opacity is mesh/slip/feather driven, NOT gated by the (often faint) decal alpha
                half3 albedo = albedoTex.rgb * _Color.rgb * input.color.rgb;
                half  alpha  = _Color.a * input.color.a * edge;

            #ifdef _SKIDMARK_SIMPLE
                Light sl = GetMainLight();
                half sN = saturate(dot(normalize(input.normalWS), sl.direction));
                half3 sCol = albedo * (sl.color * sN + SampleSH(normalize(input.normalWS)));
                sCol = MixFog(sCol, input.fogFactor);
                return half4(sCol, alpha);
            #else
                float3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);

                // tread ribs (deposit)
                float ribPhase  = frac(uv.x * _RibCount);
                float ribGroove = abs(ribPhase - 0.5) * 2.0;
                nTS.x += (0.5 - ribPhase) * _RibDepth * _RibAmount;
                albedo *= lerp(1.0, lerp(1.0, 0.7, ribGroove), _RibAmount);
                float ribSmooth = (1.0 - ribGroove) * _RibAmount;

                // granular scatter (displacement)
                float g1 = valueNoise(uv * _GranularScale);
                float g2 = valueNoise(uv * _GranularScale * 2.13 + 7.1);
                nTS.xy += (float2(g1, g2) - 0.5) * _GranularAmount;
                albedo *= lerp(1.0, lerp(0.75, 1.15, g1), _GranularAmount);

                // raised rut edge (berm)
                float bermDir = (uv.x < 0.5) ? 1.0 : -1.0;
                nTS.x += bermDir * (1.0 - edge) * _EdgeBerm;

                // length breakup
                float breakup = valueNoise(float2(uv.x * 0.5, uv.y * _BreakupScale));
                alpha  *= lerp(1.0, breakup, _BreakupAmount);
                albedo *= lerp(1.0, lerp(0.8, 1.1, breakup), _BreakupAmount * 0.5);

                nTS = normalize(nTS);

                float3 N = normalize(input.normalWS);
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = cross(N, T) * input.tangentWS.w;
                float3 normalWS = normalize(T * nTS.x + B * nTS.y + N * nTS.z);

                float3 positionWS = input.positionWS;
                float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 viewDir = normalize(GetWorldSpaceViewDir(positionWS));

                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 radiance = mainLight.color * (mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                half3 color = albedo * (radiance * NdotL + SampleSH(normalWS));

                if (_Sheen > 0.0)
                {
                    float sm = saturate(_Smoothness + ribSmooth * 0.5);
                    float3 h = normalize(mainLight.direction + viewDir);
                    float NdotH = saturate(dot(normalWS, h));
                    float spec = pow(NdotH, exp2(sm * 11.0 + 1.0)) * sm;
                    half3 specular = radiance * NdotL * spec;

                    float3 refl = reflect(-viewDir, normalWS);
                    half3 env = GlossyEnvironmentReflection(refl, positionWS, 1.0 - sm, 1.0h,
                                    GetNormalizedScreenSpaceUV(input.positionCS));
                    float fres = pow(1.0 - saturate(dot(normalWS, viewDir)), 5.0) * _Fresnel;

                    color += (specular + env * sm + fres) * _Sheen;
                }

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
