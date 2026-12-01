Shader "SleepBug/SoftGlow"
{
    Properties
    {
        [MainTexture] _BaseMap ("Glow", 2D) = "black" {}
        _MainTex ("Glow (legacy)", 2D) = "black" {}
        [MainColor] _BaseColor ("Color", Color) = (0.75, 0.92, 1, 1)
        _Intensity ("Intensity", Float) = 1.35
        // 1=圆形光斑（水母光晕）；0=关闭径向，给长条光柱用
        _Radial ("Radial", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }
        Pass
        {
            Name "SoftGlowUnlit"
            // URP 自定义无光透明用 SRPDefaultUnlit，避免 Forward 采不到贴图变成实色方块
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend One One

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
                float _Intensity;
                float _Radial;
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
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                // 黑底亮点：亮度当遮罩；黑=0 不加光，不会铺成实色方块
                half luma = max(tex.r, max(tex.g, tex.b));
                half mask = saturate(luma * luma * 1.4h);

                float2 d = i.uv - 0.5;
                half radial = saturate(1.0h - dot(d, d) * 3.6h);
                radial = radial * radial;
                // _Radial=0 时不掐长条光柱
                mask *= lerp(1.0h, radial, saturate(_Radial));

                half3 rgb = _BaseColor.rgb * (_Intensity * mask);
                return half4(rgb, mask);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
