Shader "ShaderGallery/FlowMap"
{
    Properties
    {
        [Header(Flow)]
        _FlowMap ("流向图（RG 编码方向）", 2D) = "gray" {}
        _FlowSpeed ("流动速度", Range(0, 3)) = 0.55
        _FlowStrength ("流动强度", Range(0, 1)) = 0.32
        _FlowPhaseOffset ("双相位间隔", Range(0.1, 0.5)) = 0.5

        [Header(Pattern)]
        _PatternScale ("纹理缩放", Range(0.5, 12)) = 5.0
        _Detail ("细节层次", Range(0, 1)) = 0.7
        _Sparkle ("闪烁强度", Range(0, 2)) = 0.5

        [Header(Color)]
        _ColorDark ("暗部颜色", Color) = (0.015, 0.04, 0.14, 1)
        _ColorMain ("主色", Color) = (0.05, 0.55, 1, 1)
        _ColorHot ("高亮色", Color) = (0.75, 0.97, 1, 1)
        _Intensity ("发光强度", Range(0.5, 12)) = 2.4

        [Header(Mask)]
        _EdgeFade ("边缘淡出", Range(0.01, 0.5)) = 0.14
        _EdgeGlow ("边缘辉光", Range(0, 2)) = 0.5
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

        // 流光平面：流向图决定每个像素的流动方向，双相位采样保证循环无缝
        Pass
        {
            Name "FlowMap"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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

            TEXTURE2D(_FlowMap);
            SAMPLER(sampler_FlowMap);

            CBUFFER_START(UnityPerMaterial)
                float  _FlowSpeed;
                float  _FlowStrength;
                float  _FlowPhaseOffset;
                float  _PatternScale;
                float  _Detail;
                float  _Sparkle;
                float4 _ColorDark;
                float4 _ColorMain;
                float4 _ColorHot;
                float  _Intensity;
                float  _EdgeFade;
                float  _EdgeGlow;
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
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 流动纹理：两层噪声混合后折成细亮丝（ridged），高次幂让亮丝更细、暗部更通透
            float FlowPattern(float2 p)
            {
                float2 q = p * _PatternScale;
                float n1 = valueNoise(q);
                float n2 = valueNoise(q * 2.13 + 17.3);
                float n = lerp(n1, n1 * 0.62 + n2 * 0.38, _Detail);
                return pow(1.0 - abs(n * 2.0 - 1.0), 3.0);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float t = _Time.y * _FlowSpeed;

                // ---- 读取流向图：RG 解码为方向，长度表示流速 ----
                float2 flow = SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, uv).rg * 2.0 - 1.0;
                float flowLen = saturate(length(flow));
                float2 flowDir = flowLen > 0.001 ? flow / flowLen : float2(1.0, 0.0);

                // ---- 双相位采样：相位 0 与相位 0.5 各自循环，权重在交界处归零 ----
                float phase0 = frac(t);
                float phase1 = frac(t + _FlowPhaseOffset);
                float weight0 = 1.0 - abs(phase0 * 2.0 - 1.0);
                float weight1 = 1.0 - abs(phase1 * 2.0 - 1.0);

                float2 offset = flowDir * (flowLen * _FlowStrength);
                float p0 = FlowPattern(uv - offset * phase0);
                float p1 = FlowPattern(uv - offset * phase1);
                float pattern = (p0 * weight0 + p1 * weight1) / max(weight0 + weight1, 0.0001);

                // 细碎闪烁点
                float sparkle = pow(valueNoise(uv * _PatternScale * 6.0 + float2(t * 1.3, -t * 0.9)), 10.0);

                // ---- 颜色渐变：暗部 → 主色 → 高亮 ----
                float3 col = lerp(_ColorDark.rgb, _ColorMain.rgb, smoothstep(0.02, 0.55, pattern));
                col = lerp(col, _ColorHot.rgb, smoothstep(0.62, 0.95, pattern));
                col += _ColorHot.rgb * sparkle * _Sparkle * 0.8;

                // ---- 边缘淡出 + 边框辉光 ----
                float2 e = min(uv, 1.0 - uv);
                float fade = smoothstep(0.0, _EdgeFade, e.x) * smoothstep(0.0, _EdgeFade, e.y);
                float border = 1.0 - smoothstep(0.0, 0.025, min(e.x, e.y));

                col *= _Intensity;
                col *= fade;
                col += _ColorMain.rgb * border * _EdgeGlow * _Intensity * 0.5;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
