Shader "ShaderGallery/LiquidLoading"
{
    Properties
    {
        [Header(Level)]
        _Fill ("水位进度（0~1）", Range(0, 1)) = 0.62
        _Radius ("球体半径（UV）", Range(0.2, 0.49)) = 0.44

        [Header(Wave)]
        _WaveAmplitude ("波浪幅度", Range(0, 0.1)) = 0.022
        _WaveFrequency ("波浪频率", Range(2, 40)) = 16
        _WaveSpeed ("波浪速度", Range(-8, 8)) = 2.6
        _WaveTilt ("液面摇晃幅度", Range(-0.2, 0.2)) = 0.05

        [Header(Liquid)]
        _LiquidColorDeep ("深水颜色", Color) = (0.03, 0.28, 0.85, 1)
        _LiquidColorTop ("浅水颜色", Color) = (0.2, 0.82, 1, 1)
        _FoamColor ("浪尖泡沫颜色", Color) = (0.85, 0.97, 1, 1)
        _FoamWidth ("浪尖泡沫宽度", Range(0.002, 0.05)) = 0.011
        _BubbleStrength ("气泡强度", Range(0, 1)) = 0.7

        [Header(Shell)]
        _RimColor ("外圈光环颜色", Color) = (0.45, 0.85, 1, 1)
        _RimWidth ("外圈光环宽度", Range(0.004, 0.06)) = 0.014
        _GlassColor ("空腔玻璃颜色", Color) = (0.08, 0.18, 0.34, 1)
        _GlassAlpha ("空腔玻璃不透明度", Range(0, 0.8)) = 0.32
        _Intensity ("整体发光强度", Range(0.3, 4)) = 1.15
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
            Name "LiquidLoadingForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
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

            CBUFFER_START(UnityPerMaterial)
                float4 _LiquidColorDeep;
                float4 _LiquidColorTop;
                float4 _FoamColor;
                float4 _RimColor;
                float4 _GlassColor;
                float  _Fill;
                float  _Radius;
                float  _WaveAmplitude;
                float  _WaveFrequency;
                float  _WaveSpeed;
                float  _WaveTilt;
                float  _FoamWidth;
                float  _BubbleStrength;
                float  _RimWidth;
                float  _GlassAlpha;
                float  _Intensity;
            CBUFFER_END

            #define TWO_PI 6.2831853

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            // 上升的小气泡：每格一颗随机大小/速度的气泡环，在格子上下边缘渐隐以避免跳变
            float Bubbles(float2 p, float scale, float speed, float time, float seedOffset)
            {
                float2 gp = p * scale + float2(seedOffset, -time * speed);
                float2 id = floor(gp);
                float2 f = frac(gp) - 0.5;

                float rnd = hash21(id + seedOffset);
                float rnd2 = hash21(id + 19.3 + seedOffset);
                float ox = (rnd - 0.5) * 0.5;
                float radius = 0.09 + rnd2 * 0.1;
                float d = length(f - float2(ox, 0.0));

                float ring = (1.0 - smoothstep(radius * 0.65, radius, d)) * smoothstep(radius * 0.2, radius * 0.55, d);
                float wrapFade = 1.0 - smoothstep(0.32, 0.48, abs(f.y));
                float keep = step(0.45, rnd2);
                return ring * wrapFade * keep;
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
                float2 p = uv - 0.5;
                float r = length(p);
                float t = _Time.y;
                float aa = max(fwidth(r) * 1.2, 0.0015);
                float radius = _Radius;

                // 外圆遮罩（对应 Ellipse + Step 思路，用 fwidth 做平滑边缘抗锯齿）
                float circle = 1.0 - smoothstep(radius - aa, radius + aa, r);
                if (circle <= 0.0001)
                {
                    return half4(0, 0, 0, 0);
                }

                // 液面高度：_Fill=0 在球底，_Fill=1 在球顶
                float levelY = lerp(-radius * 0.94, radius * 0.94, saturate(_Fill));
                float phase1 = (p.x / (radius * 2.0)) * TWO_PI * (_WaveFrequency * 0.12);
                float wave = (sin(phase1 - t * _WaveSpeed) * 0.72
                              + sin(phase1 * 1.63 + t * _WaveSpeed * 1.31) * 0.28) * _WaveAmplitude;
                float tilt = p.x * _WaveTilt * sin(t * 1.2);
                float surfaceY = levelY + wave + tilt;

                float liquid = (1.0 - smoothstep(surfaceY - aa, surfaceY + aa, p.y)) * circle;

                // 液体内纵向渐变 + 中心体积光感
                float hNorm = saturate((p.y + radius) / max(radius * 2.0, 0.01));
                float3 waterCol = lerp(_LiquidColorDeep.rgb, _LiquidColorTop.rgb, pow(hNorm, 0.9));
                waterCol *= 0.9 + 0.25 * saturate(1.0 - r / radius);

                // 气泡只在水中升起
                float bubbles = (Bubbles(p, 11.0, 0.55, t, 0.0) + Bubbles(p, 17.0, 0.8, t, 5.2) * 0.7)
                                * liquid * _BubbleStrength;

                // 浪尖泡沫：主亮带 + 下方一条较弱的余沫
                float surfaceDist = abs(p.y - surfaceY);
                float foamMain = 1.0 - smoothstep(_FoamWidth * 0.35, _FoamWidth, surfaceDist);
                float foamSecond = 1.0 - smoothstep(_FoamWidth * 0.2, _FoamWidth * 0.6, abs(p.y - (surfaceY - _FoamWidth * 2.6)));
                float foam = (foamMain + foamSecond * 0.4) * circle * step(0.01, _Fill) * step(_Fill, 0.995);

                // 空腔玻璃底色（水未填满部分）
                float glassA = _GlassAlpha * circle;
                float3 color = _GlassColor.rgb * glassA;
                float alpha = glassA;

                // 水体覆盖到玻璃上（标准 alpha over）
                float waterA = liquid * 0.96;
                color = waterCol * _Intensity * waterA + color * (1.0 - waterA);
                alpha = waterA + alpha * (1.0 - waterA);

                // 泡沫与气泡（自发光提亮，配合 Bloom 微光）
                float3 glowAdd = _FoamColor.rgb * _Intensity * (foam * 0.85 + bubbles * 0.9);
                color += glowAdd;
                alpha = saturate(alpha + foam * 0.7 + bubbles * 0.6);

                // 玻璃球面高光：左上方一道椭圆形柔光，叠加在水面之上模拟玻璃壳反光
                float2 hp = (p - float2(-0.15, 0.18)) * float2(1.0, 2.3);
                float spec = exp(-dot(hp, hp) / 0.0035) * 0.32 * circle;
                color += _RimColor.rgb * spec;

                // 外圈光环（外主环 + 内细环，HUD 加载球质感）
                float ringOuter = 1.0 - smoothstep(_RimWidth * 0.4, _RimWidth, abs(r - (radius - _RimWidth * 0.5)));
                float ringInner = 1.0 - smoothstep(0.0015, 0.0045, abs(r - (radius - _RimWidth * 2.5)));
                float3 rimCol = _RimColor.rgb * _Intensity;
                color += rimCol * (ringOuter * 1.25 + ringInner * 0.45);
                alpha = saturate(alpha + ringOuter * 0.95 + ringInner * 0.6);

                // 裁剪外轮廓抗锯齿外沿
                color *= circle;
                alpha *= circle;

                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
