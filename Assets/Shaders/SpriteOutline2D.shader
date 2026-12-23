Shader "ShaderGallery/SpriteOutline2D"
{
    Properties
    {
        [Header(Sprite)]
        _MainTex ("精灵贴图（含Alpha）", 2D) = "white" {}

        [Header(Outline)]
        _OutlineColor ("描边颜色", Color) = (0.15, 0.95, 1, 1)
        _OutlineWidth ("描边宽度（像素）", Range(0, 32)) = 8
        _GlowRadius ("外发光半径（像素）", Range(0, 60)) = 20
        _GlowIntensity ("外发光强度", Range(0, 3)) = 0.6

        [Header(Style)]
        _RainbowStrength ("彩虹流光描边强度", Range(0, 1)) = 0
        _RainbowSpeed ("彩虹流动速度", Range(-3, 3)) = 0.6
        _NoiseStrength ("不规则描边强度", Range(0, 1)) = 0
        _NoiseFreq ("不规则频率", Range(1, 30)) = 8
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
            Name "SpriteOutline2DForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _OutlineColor;
                float  _OutlineWidth;
                float  _GlowRadius;
                float  _GlowIntensity;
                float  _RainbowStrength;
                float  _RainbowSpeed;
                float  _NoiseStrength;
                float  _NoiseFreq;
            CBUFFER_END

            // HSV 转 RGB：彩虹流光颜色
            float3 Hsv2Rgb(float3 c)
            {
                float3 p = abs(frac(c.xxx + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
                return c.z * lerp(float3(1, 1, 1), saturate(p - 1.0), c.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 texel = _MainTex_TexelSize.xy;
                half4 center = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float ca = center.a;

                // 角度与不规则宽度调制：_NoiseStrength = 0 时等宽规则描边，>0 时粗细波动的不规则描边
                float2 rel = uv - 0.5;
                float angle = atan2(rel.y, rel.x);
                float wobble = sin(angle * _NoiseFreq + _Time.y * 1.5) * 0.65
                             + sin(angle * (_NoiseFreq * 1.7) - _Time.y * 2.1) * 0.35;
                float widthMod = max(1.0 + wobble * _NoiseStrength, 0.15);

                float2 off1 = texel * _OutlineWidth * widthMod;
                float a0 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(off1.x, 0)).a;
                float a1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(off1.x, 0)).a;
                float a2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, off1.y)).a;
                float a3 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, off1.y)).a;
                float a4 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + off1).a;
                float a5 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - off1).a;
                float a6 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(off1.x, -off1.y)).a;
                float a7 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-off1.x, off1.y)).a;
                float maxNeighborA = max(max(max(a0, a1), max(a2, a3)), max(max(a4, a5), max(a6, a7)));

                // 外发光：较大半径上的 8 邻域均值产生柔和外晕（当 _GlowRadius 为 0 时自动为 0）
                float glowA = 0.0;
                if (_GlowRadius > 0.01)
                {
                    float2 off2 = texel * _GlowRadius * widthMod;
                    float sumA =
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(off2.x, 0)).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(off2.x, 0)).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0, off2.y)).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0, off2.y)).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + off2).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - off2).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(off2.x, -off2.y)).a +
                        SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-off2.x, off2.y)).a;
                    glowA = saturate((sumA / 8.0) * _GlowIntensity);
                }

                // 彩虹描边颜色：沿精灵角度渐变 + 随时间流转
                float hue = frac(angle / 6.2831853 + 0.5 + _Time.y * _RainbowSpeed);
                float3 rainbow = Hsv2Rgb(float3(hue, 0.85, 1.0));
                float3 outlineRGB = lerp(_OutlineColor.rgb, rainbow, _RainbowStrength);

                float outlineA = saturate(maxNeighborA * (1.0 - ca) * smoothstep(0.0, 0.5, _OutlineWidth));

                // 后往前标准 alpha-over 合成：外发光层 -> 描边层 -> 精灵本体
                float midA = outlineA + glowA * (1.0 - outlineA);
                float3 midRGB = (outlineRGB * outlineA + outlineRGB * glowA * (1.0 - outlineA)) / max(midA, 1e-5);

                float outA = ca + midA * (1.0 - ca);
                if (outA <= 0.001)
                {
                    return half4(0, 0, 0, 0);
                }

                float3 bodyRGB = center.rgb;
                float3 outRGB = (bodyRGB * ca + midRGB * midA * (1.0 - ca)) / max(outA, 1e-5);

                return half4(outRGB * input.color.rgb, saturate(outA * input.color.a));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
