Shader "SleepBug/MarineSnow"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (0.82, 0.95, 1, 1)
        _GlowColor ("Glow", Color) = (0.50, 0.88, 1, 1)
        _Intensity ("Intensity", Float) = 2.6
        // 1=海雪圆点（默认）；0=完全跟贴图外形（光柱）
        _Radial ("Radial", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        Pass
        {
            Name "Forward"
            // 与 SoftGlow/Bubble 一致：自定义透明用 SRPDefaultUnlit，避免采不到贴图
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha One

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
                float4 _GlowColor;
                float _Intensity;
                float _Radial;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                if (o.color.a < 0.001h && dot(o.color.rgb, o.color.rgb) < 0.001h)
                    o.color = half4(1, 1, 1, 1);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half luma = max(tex.r, max(tex.g, tex.b));
                // 黑底贴图：亮度当外形；没有贴图时 white 默认会整片亮 → 宁可用 a
                half spark = saturate(max(luma, tex.a));

                half useRadial = saturate(_Radial);

                // —— 海雪圆点（Radial=1）——
                float2 d = i.uv - 0.5;
                float r = length(d) * 2.0;
                half core = saturate(1.0h - r * 1.55h);
                core = core * core;
                half halo = saturate(1.0h - r * 0.92h) * 0.55h;

                // —— 光柱（Radial=0）：只跟贴图，绝不铺满方片 ——
                half beamMask = spark * spark;
                half shapeCore = lerp(beamMask, spark * core, useRadial);
                half shapeHalo = lerp(0.0h, halo, useRadial);

                half3 col = _BaseColor.rgb * shapeCore
                          + _GlowColor.rgb * (shapeHalo + beamMask * (1.0h - useRadial) * 0.4h);
                col *= _Intensity * i.color.rgb;
                half a = saturate(shapeCore + shapeHalo * 0.85h) * i.color.a * _BaseColor.a;
                // Additive：黑=0；a 也要跟外形走，避免整片半透明白矩形
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
