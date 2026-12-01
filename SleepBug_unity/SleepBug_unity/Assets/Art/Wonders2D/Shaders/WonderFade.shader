Shader "SleepBug/WonderFade"
{
    Properties
    {
        [MainTexture] _BaseMap ("Shape Mask", 2D) = "white" {}
        _RampTex ("Ramp", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.145098, 0.164706, 0.227451, 1)
        _FadeStart ("Fade Start", Range(0, 1)) = 0
        _FadeEnd ("Fade End", Range(0, 1)) = 1
        _FadePower ("Fade Power", Range(0.2, 4)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 1
        _AlphaCut ("残值裁切", Range(0, 0.2)) = 0.025

        // 渲染状态：脚本显式写入，材质上可见（不参与着色计算）
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 5
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 10
        [HideInInspector] _ZWrite ("Z Write", Float) = 0
        [HideInInspector] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WonderFade"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RampTex);
            SAMPLER(sampler_RampTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _FadeStart;
                float _FadeEnd;
                float _FadePower;
                float _Opacity;
                float _AlphaCut;
                float _SrcBlend;
                float _DstBlend;
                float _ZWrite;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half mask = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                half t = saturate((i.uv.y - _FadeStart) / max(1e-4, _FadeEnd - _FadeStart));
                half ramp = SAMPLE_TEXTURE2D(_RampTex, sampler_RampTex, float2(0.5, t)).r;
                half fade = pow(max(ramp, 0.0), _FadePower);
                half alpha = mask * fade * _Opacity * _BaseColor.a;
                alpha = alpha * smoothstep(0.0, _AlphaCut, alpha);
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
