Shader "ShaderGallery/ParticleDissolve"
{
    Properties
    {
        [Header(Dissolve)]
        _DissolveProgress ("溶解进度（0 = 完整，1 = 全消散）", Range(0, 1)) = 0.4
        _NoiseScale ("裁剪噪声缩放", Range(1, 40)) = 9
        _SeedSpread ("粒子错峰幅度", Range(0, 0.8)) = 0.35

        [Header(BurnEdge)]
        _EdgeColor ("烧灼边缘颜色", Color) = (1, 0.62, 0.12, 1)
        _EdgeWidth ("烧灼边宽度", Range(0.005, 0.4)) = 0.08
        _EdgeIntensity ("烧灼边亮度", Range(0, 20)) = 7

        [Header(Particle)]
        _ColorMain ("粒子主色", Color) = (0.15, 0.8, 1, 1)
        _ColorCore ("粒子核心颜色", Color) = (0.5, 0.92, 1, 1)
        _Intensity ("粒子发光强度", Range(0.2, 8)) = 1.35
        _Opacity ("整体不透明度", Range(0, 2)) = 1
        _SizeScale ("粒子尺寸倍率", Range(0.3, 2.5)) = 1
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
            Name "ParticleDissolveForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR; // alpha 通道存放每颗粒子的稳定随机种子
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  seed       : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _EdgeColor;
                float4 _ColorMain;
                float4 _ColorCore;
                float  _DissolveProgress;
                float  _NoiseScale;
                float  _SeedSpread;
                float  _EdgeWidth;
                float  _EdgeIntensity;
                float  _Intensity;
                float  _Opacity;
                float  _SizeScale;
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

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 posOS = input.positionOS.xyz;
                // 粒子公告板顶点偏移直接放大，实现材质级尺寸倍率
                posOS.xy *= _SizeScale;
                o.positionCS = TransformObjectToHClip(posOS);
                o.uv = input.uv;
                o.seed = input.color.a;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float seed = input.seed;
                float t = _Time.y;

                float2 center = uv - 0.5;
                float rad = length(center) * 2.0;

                // 用随机种子偏移每颗粒子的噪声空间，保证不同粒子的洞洞图案各不相同
                float2 noiseUV = uv * _NoiseScale + float2(seed * 73.1, seed * 41.7) + float2(0.0, -t * 0.25);
                float n = valueNoise(noiseUV) * 0.65 + valueNoise(noiseUV * 2.13 + 7.7) * 0.35;

                // 场值严格落在 (0,1) 内，保证进度 0 一个像素都不裁、进度 1 全部裁干净
                float field = n * 0.62 + saturate(1.0 - rad) * 0.38;
                float p = saturate((_DissolveProgress - seed * _SeedSpread) / max(1.0 - _SeedSpread, 0.05));
                float remain = (field * 0.9 + 0.05) - p * 1.1;

                clip(remain);
                float gate = smoothstep(0.0, 0.04, _DissolveProgress);
                float edge = (1.0 - saturate(remain / max(_EdgeWidth, 0.002))) * gate;

                float glow = pow(saturate(1.0 - rad), 1.6) * (0.45 + 0.85 * n);
                float3 body = lerp(_ColorMain.rgb, _ColorCore.rgb, saturate(glow * 1.2)) * _Intensity * glow;
                float3 burn = _EdgeColor.rgb * _EdgeIntensity * edge * edge;

                return half4((body + burn) * _Opacity, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
