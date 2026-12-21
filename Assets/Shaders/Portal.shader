Shader "ShaderGallery/Portal"
{
    Properties
    {
        [Header(Shape)]
        _Radius ("传送门半径", Range(0.4, 1)) = 0.86
        _Swirl ("漩涡扭曲", Range(0, 4)) = 1.6
        _SwirlSpeed ("漩涡转速", Range(-4, 4)) = 1.1
        _SpiralArms ("螺旋臂数量", Range(1, 8)) = 3

        [Header(Noise)]
        _NoiseScale ("噪声缩放", Range(1, 20)) = 4
        _NoiseSpeed ("噪声流速", Range(-4, 4)) = 0.8
        _Detail ("细节层次", Range(0, 1)) = 0.7

        [Header(Colors)]
        _ColorDeep ("深处颜色", Color) = (0.16, 0.03, 0.42, 1)
        _ColorMain ("主色", Color) = (0.45, 0.2, 1, 1)
        _ColorHot ("高亮色", Color) = (0.55, 0.95, 1, 1)
        _RimColor ("边缘光环颜色", Color) = (0.75, 0.5, 1, 1)
        _Intensity ("发光强度", Range(0.5, 12)) = 3.2

        [Header(Rim)]
        _RimWidth ("边缘光环宽度", Range(0.01, 0.3)) = 0.09
        _RimPulse ("光环脉冲速度", Range(0, 8)) = 2.2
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

        // 传送门面片：极坐标漩涡噪声 + 螺旋臂 + 能量光环，加法混合叠在场景上
        Pass
        {
            Name "Portal"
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
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float  _Radius;
                float  _Swirl;
                float  _SwirlSpeed;
                float  _SpiralArms;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _Detail;
                float4 _ColorDeep;
                float4 _ColorMain;
                float4 _ColorHot;
                float4 _RimColor;
                float  _Intensity;
                float  _RimWidth;
                float  _RimPulse;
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

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);
                float R = _Radius;

                // ---- 边缘轻微起伏，模拟能量波动 ----
                float pulse = 0.82 + 0.18 * sin(t * _RimPulse);
                float Reff = R * (1.0 + 0.02 * sin(ang * 10.0 + t * 2.6) * pulse);

                const float aa = 0.018;
                float inside = 1.0 - smoothstep(Reff - aa, Reff + aa, r);

                // ---- 漩涡采样：角度随半径扭转，用 cos/sin 映射到噪声空间避免接缝 ----
                float swirlAng = ang + _Swirl * (1.0 - r / max(Reff, 0.001)) * 2.4 - t * _SwirlSpeed;
                float rad = 0.08 + r * _NoiseScale;
                float2 q = float2(cos(swirlAng), sin(swirlAng)) * rad + float2(0.0, -t * _NoiseSpeed);

                float n1 = valueNoise(q);
                float n2 = valueNoise(q * 2.13 + 17.3);
                float n = lerp(n1, n1 * 0.62 + n2 * 0.38, _Detail);

                // ---- 螺旋臂：数量取整，保证 atan2 接缝处连续 ----
                float armsN = max(round(_SpiralArms), 1.0);
                float arms = 0.5 + 0.5 * sin(ang * armsN + r * 10.0 - t * _SwirlSpeed * 2.2);
                arms = pow(arms, 3.0);

                float energy = n * 0.7 + arms * 0.45;
                float3 vortex = lerp(_ColorDeep.rgb, _ColorMain.rgb, smoothstep(0.22, 0.78, energy));
                vortex = lerp(vortex, _ColorHot.rgb, smoothstep(0.76, 1.02, energy));

                // 中心亮核
                float core = exp(-r * r * 16.0);
                vortex += _ColorHot.rgb * core * 0.65;

                // 贴近边缘压暗，让外圈光环更突出
                float innerShade = smoothstep(Reff - 0.16, Reff - 0.02, r);
                vortex = lerp(vortex, _ColorDeep.rgb * 0.5, innerShade * 0.55);

                // ---- 边缘光环：高斯环 + 内圈细亮线 + 外侧衰减光晕 ----
                float ringDist = abs(r - Reff);
                float ring = exp(-pow(ringDist / max(_RimWidth * 0.45, 0.001), 2.0));
                float innerLine = 1.0 - smoothstep(0.0, 0.012, ringDist);
                // 光晕在面片边界前衰减到 0，避免露出方形面片轮廓
                float halo = exp(-max(r - Reff, 0.0) * 7.0) * (1.0 - smoothstep(1.02, 1.28, r)) * step(Reff - 0.01, r);

                float3 col = vortex * inside;
                col += _RimColor.rgb * ring * 1.4;
                col += _ColorHot.rgb * innerLine * 1.1;
                col += _RimColor.rgb * halo * 0.22 * (1.0 - inside);

                col *= _Intensity * pulse;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
