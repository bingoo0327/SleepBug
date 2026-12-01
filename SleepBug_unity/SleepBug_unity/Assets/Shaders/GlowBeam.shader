Shader "SleepBug/GlowBeam"
{
    Properties
    {
        [MainTexture] _BaseMap ("Beam", 2D) = "black" {}
        _MainTex ("Beam (legacy)", 2D) = "black" {}
        [MainColor] _BaseColor ("Color", Color) = (0.72, 0.9, 1, 1)
        _Intensity ("Intensity", Float) = 0.55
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
            Name "GlowBeamUnlit"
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
                // 黑底亮柱：亮度 / alpha 当遮罩；不做圆形径向（那会掐断长条光柱）
                half luma = max(tex.r, max(tex.g, tex.b));
                half mask = saturate(max(luma, tex.a));
                mask = mask * mask;

                half3 rgb = _BaseColor.rgb * (_Intensity * mask);
                return half4(rgb, mask);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
