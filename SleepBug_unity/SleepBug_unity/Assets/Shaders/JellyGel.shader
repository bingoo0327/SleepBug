Shader "SleepBug/JellyGel"
{
    Properties
    {
        _BaseMap ("Albedo (optional)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.08, 0.28, 0.62, 1)
        _MidColor ("Mid Color", Color) = (0.22, 0.58, 0.78, 1)
        _TopColor ("Top Color", Color) = (0.55, 0.82, 0.92, 1)
        _RimTint ("Rim Tint", Color) = (0.62, 0.38, 0.92, 1)
        _EmissionColor ("Emission", Color) = (0.22, 0.55, 0.72, 1)
        _BaseIntensity ("Emission Intensity", Float) = 0.55
        _FresnelColor ("Fresnel", Color) = (0.55, 0.82, 0.95, 1)
        _FresnelPower ("Fresnel Power", Float) = 2.4
        _FresnelIntensity ("Fresnel Intensity", Float) = 1.35
        _FresnelPulseMin ("Fresnel Pulse Min", Float) = 0.1
        _FresnelPulseMax ("Fresnel Pulse Max", Float) = 1
        _FresnelPulseSpeed ("Fresnel Pulse Speed", Float) = 0
        _SweepColor ("Sweep Color", Color) = (0.55, 0.85, 0.95, 1)
        _SweepIntensity ("Sweep Intensity", Float) = 0.55
        _SweepSpeed ("Sweep Speed", Float) = 0.28
        _SweepWidth ("Sweep Width", Float) = 0.18
        _PulseTrigger ("Pulse", Range(0, 1)) = 0
        _PhaseOffset ("Tentacle Phase", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 0.32
        _BloomCarry ("Bloom Carry (HDR)", Range(0, 2)) = 0.7
        _NormalSmooth ("Normal Smooth", Range(0, 1)) = 0
        [Enum(Off,0,Front,1,Back,2)] _Cull ("Cull", Float) = 0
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
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull [_Cull]
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _MidColor;
                float4 _TopColor;
                float4 _RimTint;
                float4 _EmissionColor;
                float _BaseIntensity;
                float4 _FresnelColor;
                float _FresnelPower;
                float _FresnelIntensity;
                float _FresnelPulseMin;
                float _FresnelPulseMax;
                float _FresnelPulseSpeed;
                float4 _SweepColor;
                float _SweepIntensity;
                float _SweepSpeed;
                float _SweepWidth;
                float _PulseTrigger;
                float _PhaseOffset;
                float _Alpha;
                float _BloomCarry;
                float _NormalSmooth;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float height01 : TEXCOORD3;
                float radial : TEXCOORD4;
                float sweepAxis : TEXCOORD5;
            };

            Varyings vert(Attributes v)
            {
                float3 nOS = v.normalOS;
                if (dot(nOS, nOS) < 0.01)
                    nOS = normalize(v.positionOS.xyz + float3(0, 0.001, 0));

                float sm = saturate(_NormalSmooth);
                if (sm > 0.001)
                {
                    float3 p = v.positionOS.xyz;
                    float3 nRound = length(p.xz) > 1e-4
                        ? normalize(float3(p.x, p.y * 0.35, p.z))
                        : normalize(p + float3(0, 0.001, 0));
                    nOS = normalize(lerp(normalize(nOS), nRound, sm));
                }

                VertexPositionInputs vin = GetVertexPositionInputs(v.positionOS.xyz);
                float3 nWS = TransformObjectToWorldNormal(nOS);

                float3 p = v.positionOS.xyz;
                float height01 = saturate(p.y * 0.35 + 0.5);
                float radial = saturate(length(p.xz) * 1.05);
                float sweepAxis = saturate(height01 * 0.5 + (1.0 - radial) * 0.5 + p.x * 0.06);

                Varyings o;
                o.positionCS = vin.positionCS;
                o.normalWS = nWS;
                o.viewWS = GetWorldSpaceViewDir(vin.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.height01 = height01;
                o.radial = radial;
                o.sweepAxis = sweepAxis;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                float ndv = saturate(abs(dot(n, v)));
                float rimSharp = pow(1.0 - ndv, _FresnelPower);
                float rimSoft = pow(1.0 - ndv, max(0.55, _FresnelPower * 0.38));
                float core = saturate(1.0 - i.radial);
                core = core * core * (1.15 - i.radial * 0.3);

                // 三色：深海蓝 → 青 → 浅青（不再冲到近白）
                float h = saturate(i.height01);
                float3 albedo = h < 0.5
                    ? lerp(_BaseColor.rgb, _MidColor.rgb, h * 2.0)
                    : lerp(_MidColor.rgb, _TopColor.rgb, (h - 0.5) * 2.0);
                // 边缘淡紫轻混，保留本体色
                float rimMix = saturate(rimSoft * 0.55 + rimSharp * 0.25 + i.radial * 0.35);
                albedo = lerp(albedo, _RimTint.rgb, rimMix * 0.35);

                // 颜色贴图直接乘进本体（保留暗斑）；无贴图时默认白图不影响渐变
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                albedo *= tex;

                // 呼吸很轻，避免整体发白
                float breath = 0.94 + 0.06 * sin(_Time.y * 0.5 + _PhaseOffset);

                float w = max(0.06, _SweepWidth);
                float head = frac(_Time.y * _SweepSpeed);
                float d = abs(i.sweepAxis - head);
                d = min(d, 1.0 - d);
                float band = saturate(1.0 - d / w);
                band = band * band * (3.0 - 2.0 * band);
                band *= (0.55 + core * 0.35 + h * 0.15);

                // Fresnel 强度：Speed>0 时在 Min~Max 间来回；Speed=0 用静态 Intensity
                float fresI = _FresnelIntensity;
                if (_FresnelPulseSpeed > 0.0001)
                {
                    float t = 0.5 + 0.5 * sin(_Time.y * _FresnelPulseSpeed + _PhaseOffset);
                    fresI = lerp(_FresnelPulseMin, _FresnelPulseMax, t);
                }

                // 凝胶感：本体色为主，自发光克制；菲涅尔做边缘厚度
                float3 glow = _EmissionColor.rgb * (_BaseIntensity + core * 0.45) * breath;
                float3 fresCol = lerp(_FresnelColor.rgb, _RimTint.rgb, 0.35);
                float3 rim = fresCol * (rimSharp * fresI + rimSoft * fresI * 0.4);
                float3 sweep = _SweepColor.rgb * (band * _SweepIntensity);
                float body = 0.42 + core * 0.28 + saturate(h * 0.15);

                float3 col = albedo * body + glow + rim + sweep;
                // 中心更透、边缘略实 → 凝胶体积感
                float alpha = saturate(_Alpha + rimSharp * 0.28 + rimSoft * 0.12 + core * 0.08 + band * 0.04);
                float3 outRgb = col * alpha;
                // Bloom 看预乘后亮度：蓝凝胶易过阈值，橙/紫/低 Alpha 会被压掉。
                // 发光单独进 HDR，并用 luma 补偿，让各形态都能出辉光。
                float emitLuma = dot(max(glow, 0.0), float3(0.2126, 0.7152, 0.0722));
                float lumaFix = min(1.85, 0.52 / max(0.20, emitLuma));
                outRgb += glow * max(0.0, _BloomCarry) * lumaFix;
                return half4(outRgb, alpha);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
