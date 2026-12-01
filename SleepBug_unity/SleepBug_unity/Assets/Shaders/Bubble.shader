Shader "SleepBug/Bubble"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Fade ("Fade", Range(0, 1)) = 1
        _Intensity ("Intensity", Float) = 1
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
            Name "BubbleUnlit"
            // 与 SoftGlow 相同：URP 自定义无光透明必须用 SRPDefaultUnlit，
            // 否则 Forward 采不到贴图，整片变成实色方块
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
                float _Fade;
                float _Intensity;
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
                // 黑底：亮度当遮罩，黑=0 不加法，角上不会铺成方块
                half luma = max(tex.r, max(tex.g, tex.b));
                half mask = saturate(luma * luma * 1.35h);
                float2 d = i.uv - 0.5;
                half radial = saturate(1.0h - dot(d, d) * 3.6h);
                radial *= radial;
                mask *= radial;
                mask *= _Fade * _BaseColor.a;

                half3 rgb = tex.rgb * _BaseColor.rgb * (_Intensity * mask);
                return half4(rgb, mask);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
