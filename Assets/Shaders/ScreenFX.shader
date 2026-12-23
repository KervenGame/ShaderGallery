Shader "ShaderGallery/ScreenFX"
{
    Properties
    {
        [Header(Blur)]
        _BlurRadius ("模糊半径（像素）", Range(0, 24)) = 2

        [Header(Distortion)]
        _DistortStrength ("扭曲强度", Range(0, 0.2)) = 0.006
        _DistortScale ("扭曲缩放", Range(0.5, 30)) = 8
        _DistortSpeed ("扭曲流速", Range(-5, 5)) = 1.0

        [Header(HeatHaze)]
        _HeatStrength ("热浪强度", Range(0, 0.08)) = 0.016
        _HeatScale ("热浪缩放", Range(1, 60)) = 18
        _HeatSpeed ("热浪上升速度", Range(-5, 5)) = 2.2
        _HeatHeight ("热浪影响高度", Range(0.05, 1)) = 0.45

        [Header(Mosaic)]
        _PixelSize ("马赛克块大小（0 = 关闭）", Range(0, 64)) = 0
        _PosterizeSteps ("色调分离色阶（0 = 关闭）", Range(0, 32)) = 0

        [Header(Ripple)]
        _RippleStrength ("水波纹强度（0 = 关闭）", Range(0, 0.08)) = 0
        _RippleFrequency ("水波纹频率", Range(10, 120)) = 55
        _RippleSpeed ("水波纹扩散速度", Range(-20, 20)) = 6
        _RippleDecay ("水波纹距离衰减", Range(0.5, 12)) = 3.5
        _RippleCenter ("水波纹中心（UV，脚本驱动）", Vector) = (0.5, 0.5, 0, 0)

        [Header(Color)]
        _Tint ("画面色调", Color) = (1, 1, 1, 1)
        _Vignette ("暗角强度", Range(0, 1)) = 0.32
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+1000"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        // 全屏后处理：挂在相机前的 Quad 上，采样 URP 的不透明纹理做二次处理
        Pass
        {
            Name "ScreenFX"
            Tags { "LightMode" = "UniversalForward" }

            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _RippleCenter;
                float4 _Tint;
                float  _BlurRadius;
                float  _DistortStrength;
                float  _DistortScale;
                float  _DistortSpeed;
                float  _HeatStrength;
                float  _HeatScale;
                float  _HeatSpeed;
                float  _HeatHeight;
                float  _PixelSize;
                float  _PosterizeSteps;
                float  _RippleStrength;
                float  _RippleFrequency;
                float  _RippleSpeed;
                float  _RippleDecay;
                float  _Vignette;
            CBUFFER_END

            // ---- 2D 值噪声 ----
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
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 9 抽头高斯模糊：中心 0.25 + 十字 0.125 + 对角 0.0625，权重和正好为 1
            float3 SampleBlurred(float2 uv, float2 texel, float radius)
            {
                float2 stepUV = texel * radius;
                float3 col = SampleSceneColor(uv) * 0.25;

                col += SampleSceneColor(uv + float2(stepUV.x, 0.0)) * 0.125;
                col += SampleSceneColor(uv - float2(stepUV.x, 0.0)) * 0.125;
                col += SampleSceneColor(uv + float2(0.0, stepUV.y)) * 0.125;
                col += SampleSceneColor(uv - float2(0.0, stepUV.y)) * 0.125;

                col += SampleSceneColor(uv + stepUV) * 0.0625;
                col += SampleSceneColor(uv - stepUV) * 0.0625;
                col += SampleSceneColor(uv + float2(stepUV.x, -stepUV.y)) * 0.0625;
                col += SampleSceneColor(uv + float2(-stepUV.x, stepUV.y)) * 0.0625;
                return col;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                // 忽略物体变换，直接把 Quad 的本地坐标铺满整个裁剪空间
                output.positionCS = float4(input.positionOS.xy * 2.0, 0.0, 1.0);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;

                // 全屏 Quad 直接写裁剪空间坐标，绕过了投影矩阵的翻转，
                // 渲染到 RenderTexture 时（_ProjectionParams.x < 0）需要手动翻转 UV
                float2 uv = input.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0.0)
                {
                    uv.y = 1.0 - uv.y;
                }
                #endif

                // ---- 扭曲：两层滚动噪声对 UV 做偏移 ----
                float2 nUV = uv * _DistortScale;
                float2 dn = float2(
                    valueNoise(nUV + float2(t * _DistortSpeed, 0.0)),
                    valueNoise(nUV + float2(3.7, -t * _DistortSpeed * 0.8) + 19.3));
                uv += (dn - 0.5) * _DistortStrength;

                // ---- 热浪：向上滚动的噪声让画面抖动，越靠近底部越强 ----
                float2 hn = uv * float2(_HeatScale, _HeatScale * 0.55) + float2(0.0, -t * _HeatSpeed);
                float heat = valueNoise(hn) * 0.6 + valueNoise(hn * 2.1 + 7.3) * 0.4 - 0.5;
                float heatMask = saturate(1.0 - uv.y / max(_HeatHeight, 0.001));
                uv.x += heat * _HeatStrength * heatMask;
                uv.y += heat * _HeatStrength * 0.35 * heatMask;

                // ---- 水波纹：以中心为圆心的正弦扩散环沿径向推拉 UV（原文 #17 思路）----
                if (_RippleStrength > 0.0001)
                {
                    float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                    float2 delta = uv - _RippleCenter.xy;
                    delta.x *= aspect;
                    float dist = length(delta);
                    // 回到 UV 空间的单位方向向量
                    float2 dirUV = float2(delta.x / aspect, delta.y) / max(dist, 0.0001);
                    float wave = sin(dist * _RippleFrequency - t * _RippleSpeed);
                    float envelope = exp(-dist * _RippleDecay);
                    uv += dirUV * wave * envelope * _RippleStrength;
                }

                // ---- 马赛克：把采样 UV 吸附到像素块的中心（块大小 0/1 时关闭）----
                float2 sampleUV = uv;
                if (_PixelSize > 0.5)
                {
                    float2 texel = _CameraOpaqueTexture_TexelSize.xy;
                    float block = max(floor(_PixelSize + 0.5), 2.0);
                    float2 pixelCoord = sampleUV / texel;
                    sampleUV = (floor(pixelCoord / block) + 0.5) * block * texel;
                    sampleUV = saturate(sampleUV);
                }

                // ---- 模糊：按像素半径做 9 抽头高斯（与马赛克叠加时先块采样再高斯，块内颜色柔和）----
                float3 col;
                if (_BlurRadius > 0.01)
                {
                    col = SampleBlurred(sampleUV, _CameraOpaqueTexture_TexelSize.xy, _BlurRadius);
                }
                else
                {
                    col = SampleSceneColor(sampleUV);
                }

                // ---- 色调与暗角 ----
                col *= _Tint.rgb;

                // ---- 色调分离（Posterize 节点同款公式：floor(col / step) * step，0 = 关闭）----
                if (_PosterizeSteps > 0.5)
                {
                    float stepSize = 1.0 / max(floor(_PosterizeSteps + 0.5), 1.0);
                    col = floor(col / stepSize) * stepSize;
                }
                float2 vc = input.uv - 0.5;
                float vig = smoothstep(0.30, 1.0, dot(vc, vc) * 2.0);
                col *= 1.0 - _Vignette * vig;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
