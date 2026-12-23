Shader "ShaderGallery/UITransition"
{
    Properties
    {
        [Header(Pages)]
        _PageATex ("页面 A 贴图", 2D) = "white" {}
        _PageBTex ("页面 B 贴图", 2D) = "white" {}

        [Header(Transition)]
        _Progress ("过场进度（0 = A，1 = B）", Range(0, 1)) = 0.4
        _Mode ("模式：0噪声 1斜切 2圆扩 3百叶", Range(0, 3)) = 0
        _NoiseScale ("噪声缩放", Range(2, 40)) = 14
        _Angle ("扫场方向角（度）", Range(0, 360)) = 35
        _Aspect ("画幅宽高比", Range(0.5, 2.5)) = 1.6

        [Header(Edge)]
        _EdgeColor ("过渡边缘颜色", Color) = (0.2, 0.85, 1, 1)
        _EdgeWidth ("过渡亮边宽度", Range(0.004, 0.15)) = 0.04
        _EdgeIntensity ("过渡亮边亮度", Range(0, 12)) = 3.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UITransitionForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_PageATex); SAMPLER(sampler_PageATex);
            TEXTURE2D(_PageBTex); SAMPLER(sampler_PageBTex);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _PageATex_ST;
                float4 _PageBTex_ST;
                float4 _EdgeColor;
                float  _Progress;
                float  _Mode;
                float  _NoiseScale;
                float  _Angle;
                float  _Aspect;
                float  _EdgeWidth;
                float  _EdgeIntensity;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 返回该像素被页面 B 覆盖的阈值场 field（field < _Progress 时显示 B），严格在 [0,1] 内
            float EvalField(float2 uv, int mode)
            {
                if (mode == 1)
                {
                    // 1. 斜切扫场：按方向角投影到单位方格并精确归一化到 [0,1]
                    float rad = radians(_Angle);
                    float2 dir = float2(cos(rad), sin(rad));
                    float minV = min(0.0, dir.x) + min(0.0, dir.y);
                    float maxV = max(0.0, dir.x) + max(0.0, dir.y);
                    return saturate((dot(uv, dir) - minV) / max(maxV - minV, 0.001));
                }

                if (mode == 2)
                {
                    // 2. 圆形扩散：从画面中心向外扩展的正圆，四角在进度 1 时被覆盖
                    float2 p = (uv - 0.5) * float2(_Aspect, 1.0);
                    float maxR = length(float2(_Aspect, 1.0) * 0.5);
                    return saturate(length(p) / maxR);
                }

                if (mode == 3)
                {
                    // 3. 百叶窗格：12 个竖向条纹错峰展开
                    float stripes = 12.0;
                    float col = floor(uv.x * stripes);
                    float lx = frac(uv.x * stripes);
                    return saturate((col / stripes) * 0.42 + lx * 0.55);
                }

                // 0. 噪声溶解：2 层值噪声归一化到 [0,1]
                float n = valueNoise(uv * _NoiseScale) * 0.65 + valueNoise(uv * _NoiseScale * 2.3 + 9.7) * 0.35;
                return saturate((n - 0.15) / 0.7);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                int mode = (int)floor(_Mode + 0.5);

                float field = EvalField(uv, mode);
                float reveal = _Progress - field;
                float mask = smoothstep(-0.006, 0.006, reveal);

                float4 a = SAMPLE_TEXTURE2D(_PageATex, sampler_PageATex, input.uv);
                float4 b = SAMPLE_TEXTURE2D(_PageBTex, sampler_PageBTex, input.uv);
                float3 col = lerp(a.rgb, b.rgb, mask);

                // 边缘亮线：进度在两端时淡出，避免满屏残留一圈亮框
                float gate = smoothstep(0.0, 0.04, _Progress) * (1.0 - smoothstep(0.96, 1.0, _Progress));
                float edge = (1.0 - saturate(abs(reveal) / max(_EdgeWidth, 0.001))) * gate;
                col += _EdgeColor.rgb * edge * edge * _EdgeIntensity;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
