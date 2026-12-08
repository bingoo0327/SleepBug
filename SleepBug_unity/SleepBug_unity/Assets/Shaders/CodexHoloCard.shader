// 图鉴生物图标幻彩闪卡：白线稿作 alpha 遮罩，颜色/流光/扫光/外发光/投影全部由材质参数驱动。
// URP Unlit + UGUI 顶点色/UV，支持 RectMask2D 裁剪；面向 GLES2/3，无纹理数组、无非恒定循环。
Shader "SleepBug/CodexHoloCard"
{
    Properties
    {
        [MainTexture] _MaskTex ("Mask (White Ink)", 2D) = "white" {}
        _ColorA ("Flow Color A", Color) = (0.55, 0.75, 1, 1)
        _ColorB ("Flow Color B", Color) = (0.45, 0.35, 1, 1)
        _ColorC ("Flow Color C", Color) = (0.85, 0.60, 1, 1)
        _FlowAngle ("Flow Angle", Range(-180, 180)) = 135
        _FlowScale ("Flow Scale", Range(0.2, 8)) = 2.2
        _FlowSpeed ("Flow Speed", Range(0, 3)) = 0.35
        _Phase ("Phase", Range(0, 1)) = 0
        _HueShift ("Hue Shift", Range(-180, 180)) = 0
        _HueSpeed ("Hue Speed", Range(0, 1)) = 0.06
        _Saturation ("Saturation", Range(0, 2)) = 1
        _SheenAngle ("Sheen Angle", Range(-180, 180)) = 45
        _SheenWidth ("Sheen Width", Range(0.02, 0.6)) = 0.22
        _SheenIntensity ("Sheen Intensity", Range(0, 2)) = 0.55
        _SheenSpeed ("Sheen Speed", Range(0, 2)) = 0.55
        _GlowColor ("Glow Color", Color) = (0.6, 0.85, 1, 1)
        _GlowRadius ("Glow Radius", Range(0, 0.08)) = 0.02
        _GlowIntensity ("Glow Intensity", Range(0, 1)) = 0.35
        _ShadowColor ("Shadow Color", Color) = (0, 0, 0, 0.55)
        _ShadowOffset ("Shadow Offset", Vector) = (0.02, -0.03, 0, 0)
        _ShadowSoftness ("Shadow Softness", Range(0, 0.15)) = 0.03
        _Alpha ("Alpha", Range(0, 1)) = 1
        [HideInInspector] _ClipRect ("Clip Rect", Vector) = (0, 0, 0, 0)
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
            Name "CodexHoloCard"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            // RectMask2D 用的是全局关键字，必须用 multi_compile（local 变体不会被 UGUI 启用）。
            #pragma multi_compile __ UNITY_UI_CLIP_RECT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // UnityUI.cginc 在 URP 下因 fixed4 未定义而编译失败，按任务文档备选方案内联 RectMask2D 裁剪。
            inline float UnityGet2DClipping(float2 position, float4 clipRect)
            {
                float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
                return inside.x * inside.y;
            }

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MaskTex_ST;
                float4 _ColorA;
                float4 _ColorB;
                float4 _ColorC;
                float _FlowAngle;
                float _FlowScale;
                float _FlowSpeed;
                float _Phase;
                float _HueShift;
                float _HueSpeed;
                float _Saturation;
                float _SheenAngle;
                float _SheenWidth;
                float _SheenIntensity;
                float _SheenSpeed;
                float4 _GlowColor;
                float _GlowRadius;
                float _GlowIntensity;
                float4 _ShadowColor;
                float4 _ShadowOffset;
                float _ShadowSoftness;
                float _Alpha;
                float4 _ClipRect;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 worldPosition : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // UGUI 网格顶点在 canvas 局部空间，RectMask2D 的 _ClipRect 也按该空间比较。
                o.worldPosition = v.positionOS.xyz;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;

                // 1) 线稿遮罩：白=有墨、黑=镂空；顶点色 alpha 一并参与。
                half4 maskSample = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv);
                half maskA = saturate(maskSample.r);
                half vertexA = i.color.a;

                // 2) 沿 _FlowAngle 的三段流光 A→B→C→A。
                float flowAng = radians(_FlowAngle);
                float2 flowDir = float2(cos(flowAng), sin(flowAng));
                float t = frac(dot(uv - 0.5, flowDir) * _FlowScale + _Time.y * _FlowSpeed + _Phase);
                half3 col;
                if (t < 0.333333)
                    col = lerp(_ColorA.rgb, _ColorB.rgb, half(t * 3.0));
                else if (t < 0.666667)
                    col = lerp(_ColorB.rgb, _ColorC.rgb, half((t - 0.333333) * 3.0));
                else
                    col = lerp(_ColorC.rgb, _ColorA.rgb, half((t - 0.666667) * 3.0));

                // 3) YIQ 近似色相旋转 + 饱和度。
                float hue = radians(_HueShift + _HueSpeed * _Time.y);
                float hueCos = cos(hue);
                float hueSin = sin(hue);
                half yC = dot(col, half3(0.299, 0.587, 0.114));
                half iC = dot(col, half3(0.596, -0.274, -0.322));
                half qC = dot(col, half3(0.211, -0.523, 0.312));
                half iR = iC * hueCos - qC * hueSin;
                half qR = iC * hueSin + qC * hueCos;
                half3 rotated;
                rotated.r = yC + 0.956 * iR + 0.621 * qR;
                rotated.g = yC - 0.272 * iR - 0.647 * qR;
                rotated.b = yC - 1.106 * iR + 1.703 * qR;
                half gray = dot(rotated, half3(0.299, 0.587, 0.114));
                col = saturate(lerp(gray.xxx, rotated, half(_Saturation)));

                // 4) 扫光：与 _FlowAngle 同向，单条高光带越过卡片。
                float sheenAng = radians(_SheenAngle);
                float2 sheenDir = float2(cos(sheenAng), sin(sheenAng));
                float p = frac(_Time.y * _SheenSpeed) * 1.6 - 0.8;
                half band = saturate(1.0 - abs(dot(uv - 0.5, sheenDir) - p) / max(_SheenWidth, 1e-3));
                col += _SheenIntensity * band * maskA;

                // 5) 外发光：8 方向固定偏移取最大，再减去本像素墨迹得边缘光。
                half haloMask = maskA;
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2( _GlowRadius, 0.0)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2(-_GlowRadius, 0.0)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2(0.0,  _GlowRadius)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2(0.0, -_GlowRadius)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + _GlowRadius * float2( 0.7071,  0.7071)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + _GlowRadius * float2(-0.7071,  0.7071)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + _GlowRadius * float2( 0.7071, -0.7071)).r);
                haloMask = max(haloMask, SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + _GlowRadius * float2(-0.7071, -0.7071)).r);
                half halo = saturate(haloMask - maskA);

                // 6) 投影：字形向右下偏移，再按 _ShadowSoftness 做 4 向均值柔化。
                float2 soff = _ShadowOffset.xy;
                float2 sx = float2(_ShadowSoftness, 0.0);
                float2 sy = float2(0.0, _ShadowSoftness);
                half shadowMask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + soff).r;
                shadowMask += SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + soff + sx).r;
                shadowMask += SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + soff - sx).r;
                shadowMask += SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + soff + sy).r;
                shadowMask += SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + soff - sy).r;
                shadowMask *= 0.2;

                // 7) 字形与投影合成。
                half a = maskA * _Alpha * vertexA;
                half sa = shadowMask * _ShadowColor.a * _Alpha * vertexA;
                half outA = a + sa * (1.0 - a);
                half3 outC = (col * a + _ShadowColor.rgb * sa * (1.0 - a)) / max(outA, 1e-4);

                // 外发光不乘遮罩（镂空处 a=0 会被吃掉），单独加色并计入 alpha。
                outC += _GlowColor.rgb * halo * _GlowIntensity;
                outA = saturate(outA + halo * _GlowIntensity * 0.5);

                // 8) RectMask2D 裁剪；完全透明的像素不写入。
                #if defined(UNITY_UI_CLIP_RECT)
                    outA *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                clip(outA - 0.001);
                return half4(outC, outA);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
