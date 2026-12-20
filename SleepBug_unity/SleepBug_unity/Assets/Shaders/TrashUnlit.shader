Shader "SleepBug/TrashUnlit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _MidColor ("Mid Color", Color) = (0.55, 0.75, 0.9, 1)
        _FresnelColor ("Fresnel", Color) = (0.7, 0.92, 1, 1)
        _FresnelPower ("Fresnel Power", Float) = 2.6
        _FresnelIntensity ("Fresnel Intensity", Float) = 1.1
        _Wrap ("Soft Wrap", Range(0, 1)) = 0.55
        _Glow ("Inner Glow", Range(0, 1)) = 0.22
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.1
        [Toggle] _AlphaClip ("Alpha Clip", Float) = 0
        // ZWrite 可由材质覆盖；默认 0 = Off，与改动前一致。
        // 只用 ZWrite 一个字段：材质变体（M_DriftBottle_* 继承 Environment_M）解析不到的新属性会回落到 0，
        // 而 0 正好等于旧状态 Off，因此对既有材质零影响。
        [HideInInspector] _StateZWrite ("ZWrite", Float) = 0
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
            Name "TrashFresnel"
            Tags { "LightMode" = "UniversalForward" }
            // 塑料/玻璃半透明体积感；不透明物件把 _StateZWrite 设为 1 并在材质上覆盖渲染队列。
            // Blend 保持 One OneMinusSrcAlpha：不透明材质的 _Alpha 恒为 1，alpha=1 时等价于 Blend One Zero。
            ZWrite [_StateZWrite]
            Cull Back
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma shader_feature_local _ALPHACLIP_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _FresnelColor;
                float _FresnelPower;
                float _FresnelIntensity;
                float _Wrap;
                float _Glow;
                float _Alpha;
                float _Cutoff;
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
                float height01 : TEXCOORD3;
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
                o.height01 = saturate(v.positionOS.y * 0.45 + 0.5);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #if defined(_ALPHACLIP_ON)
                clip(tex.a * _BaseColor.a - _Cutoff);
                #endif

                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float ndv = saturate(abs(dot(n, v)));

                // 菲涅尔边缘厚度（同水母 JellyGel 思路，强度可按材质调）
                float rimSharp = pow(1.0 - ndv, max(0.5, _FresnelPower));
                float rimSoft = pow(1.0 - ndv, max(0.4, _FresnelPower * 0.4));

                // 假光照：朝上 + 朝镜头的 soft wrap，避免死单色
                float3 fakeL = normalize(float3(0.25, 0.85, 0.35));
                float wrap = saturate(dot(n, fakeL) * 0.5 + 0.5);
                wrap = lerp(1.0, wrap, _Wrap);
                float facing = lerp(0.72, 1.08, ndv);

                float3 albedo = lerp(_BaseColor.rgb, _MidColor.rgb, i.height01 * 0.45);
                albedo *= max(tex.rgb, half3(0.85, 0.85, 0.85));
                albedo *= wrap * facing;

                float3 rim = _FresnelColor.rgb * (rimSharp * _FresnelIntensity + rimSoft * _FresnelIntensity * 0.45);
                float3 glow = albedo * (_Glow * (0.55 + rimSoft * 0.45));

                float3 col = albedo + rim + glow;

                // 边缘略实、中心更透 → 塑料/玻璃体积感
                float a = saturate(_Alpha + rimSharp * 0.22 + rimSoft * 0.1);
                a = min(a, 1.0);
                // 接近不透明时仍带一点边缘叠光，但 alpha 顶满减少排序问题
                if (_Alpha >= 0.98)
                    a = 1.0;

                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Unlit"
}
