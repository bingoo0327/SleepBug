Shader "SleepBug/CharacterGlow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _EmissionColor ("Emission", Color) = (1, 0.45, 0.28, 1)
        _EmissionIntensity ("Emission Intensity", Float) = 0.55
        _FresnelColor ("Fresnel", Color) = (1, 0.72, 0.48, 1)
        // Power 过低（≈0）时整面 rim≈1，侧视会被 Bloom 打成白点；默认 5、下限 2
        _FresnelPower ("Fresnel Power", Float) = 5
        _FresnelIntensity ("Fresnel Intensity", Float) = 0.45
        _BloomCarry ("Bloom Carry (HDR)", Range(0, 3)) = 0.85
        _Saturation ("Saturation", Range(0.5, 2.0)) = 1.4
        _BlackPoint ("Black Point", Range(0.0, 0.2)) = 0.045
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Name "CharacterGlow"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            // 临时双面兜底：螃蟹镜像负缩放致法线朝内被剔除，待 Maya 镜像负缩放修复后可改回 Cull Back
            Cull Off
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _EmissionColor;
                float _EmissionIntensity;
                float4 _FresnelColor;
                float _FresnelPower;
                float _FresnelIntensity;
                float _BloomCarry;
                float _Saturation;
                float _BlackPoint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                float3 nOS = v.normalOS;
                if (dot(nOS, nOS) < 0.01)
                    nOS = normalize(v.positionOS.xyz + float3(0, 0.001, 0));

                VertexPositionInputs vin = GetVertexPositionInputs(v.positionOS.xyz);
                Varyings o;
                o.positionCS = vin.positionCS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(nOS);
                o.viewWS = GetWorldSpaceViewDir(vin.positionWS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                // 饱和度：围绕亮度把色差拉开，色块更鲜艳
                float al = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                albedo = saturate(al + (albedo - al) * _Saturation);

                // 压黑：黑点以下归零，其余线性重映射到 0-1，暗部更沉
                albedo = saturate((albedo - _BlackPoint) / max(0.001, 1.0 - _BlackPoint));

                // 亮度遮罩：暗块基本不参与自发光/菲涅尔/泛光，避免再把黑抬成灰
                float litLuma = dot(albedo, half3(0.2126, 0.7152, 0.0722));
                float litMask = 0.08 + 0.92 * saturate(litLuma * 6.0);

                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float ndv = saturate(dot(n, v));
                // Power≤0 时 pow 会整面≈1 → 白点；强制下限
                float power = max(2.0, _FresnelPower);
                float rim = pow(saturate(1.0 - ndv), power);

                float breath = 0.94 + 0.06 * sin(_Time.y * 0.5);
                half3 glow = _EmissionColor.rgb * (max(0.0, _EmissionIntensity) * breath);
                half3 fres = _FresnelColor.rgb * (rim * max(0.0, _FresnelIntensity));
                // 边缘只做薄亮，避免大面积抬亮度过 Bloom 阈值
                fres = min(fres, half3(0.45, 0.45, 0.45));

                half3 rgb = albedo + (glow * 0.5 + fres * 0.22) * litMask;

                // Bloom 只吃自发光（Emission=0 时不应再出白团）
                float emitLuma = dot(max(glow, 0.0), float3(0.2126, 0.7152, 0.0722));
                float lumaFix = min(1.6, 0.48 / max(0.18, emitLuma));
                half3 bloomAdd = glow * max(0.0, _BloomCarry) * lumaFix;
                float addLuma = dot(bloomAdd, float3(0.2126, 0.7152, 0.0722));
                bloomAdd *= min(1.0, 1.15 / max(0.2, addLuma));
                rgb += bloomAdd * litMask;

                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
