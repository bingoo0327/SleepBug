Shader "SleepBug/DeepBackdrop"
{
    Properties
    {
        _EdgeColor ("Edge", Color) = (0.01, 0.03, 0.06, 1)
        _CenterColor ("Center", Color) = (0.10, 0.28, 0.42, 1)
        _Center ("Center UV", Vector) = (0.5, 0.55, 0, 0)
        _Falloff ("Falloff", Float) = 5
        _StretchY ("Stretch Y", Float) = 1.5
        _NoiseStrength ("Grain Strength", Float) = 0.01
        _NoiseScale ("Grain Scale", Float) = 500
        _NoiseSpeed ("Grain Drift Speed", Float) = 0.1
        _FlickerSpeed ("Grain Flicker", Float) = 2.2
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
            "RenderType" = "Opaque"
        }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _EdgeColor;
                float4 _CenterColor;
                float4 _Center;
                float _Falloff;
                float _StretchY;
                float _NoiseStrength;
                float _NoiseScale;
                float _NoiseSpeed;
                float _FlickerSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // 用屏幕 UV 画径向光，不受面片大小影响
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            // --- 程序化颗粒：hash -> value noise -> fbm（固定循环，WebGL1 兼容）---
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }
            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += amp * vnoise(p);
                    p *= 2.0;
                    amp *= 0.5;
                }
                return v;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.screenPos.xy / max(i.screenPos.w, 1e-5);
                float2 d = uv - _Center.xy;
                // 竖屏：横向收一点，亮斑更圆
                d.x *= _StretchY;
                float r = length(d);
                float glow = saturate(exp(-r * r * _Falloff));
                float3 col = lerp(_EdgeColor.rgb, _CenterColor.rgb, glow);

                // --- 程序化颗粒感（按屏幕像素等比，避免竖屏被纵向拉长）---
                float t = _Time.y * _NoiseSpeed;
                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1e-5);
                float2 np = float2(uv.x * aspect, uv.y) * _NoiseScale;
                float fine = vnoise(np + float2(t * 0.11, t * 0.07));
                float coarse = fbm(np * 0.27 + float2(-t * 0.05, t * 0.09));
                float grain = fine * 0.6 + coarse * 0.4;

                // 轻闪：每颗相位不同，慢速明暗呼吸（不是整屏一起闪）
                float cell = hash21(floor(np));
                float flick = 0.72 + 0.28 * sin(_Time.y * _FlickerSpeed * (1.1 + cell * 2.4) + cell * 6.2831853);
                flick *= 0.88 + 0.12 * vnoise(float2(cell * 9.0, _Time.y * _FlickerSpeed * 0.4));

                // 跟黑边走：中心强、边缘弱，但边缘仍保留一点颗粒（不要压到 0）
                float grainMask = lerp(0.35, 1.0, glow);
                col += (grain - 0.5) * _NoiseStrength * flick * grainMask;
                // 深渊色接近 0，噪点减半后可能为负；Bloom/半精度下会闪或色带
                col = saturate(col);

                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
