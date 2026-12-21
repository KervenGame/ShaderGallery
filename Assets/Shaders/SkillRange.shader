Shader "ShaderGallery/SkillRange"
{
    Properties
    {
        [Header(Shape)]
        _OuterRadius ("外圈半径", Range(0.3, 0.98)) = 0.94
        _InnerRing ("内圈半径", Range(0.1, 0.9)) = 0.42
        _Fill ("填充进度", Range(0, 1)) = 0.62
        _CastFlash ("施法闪光", Range(0, 1)) = 0

        [Header(Colors)]
        _BaseColor ("底色", Color) = (0.2, 0.72, 1, 1)
        _FillColor ("填充色", Color) = (1, 0.52, 0.12, 1)
        _EdgeColor ("边缘高亮", Color) = (1, 0.95, 0.78, 1)

        [Header(Animation)]
        _Speed ("旋转速度", Range(-5, 5)) = 0.8
        _DashCount ("外圈虚线数量", Range(4, 64)) = 24
        _DashRatio ("虚线占比", Range(0.1, 0.9)) = 0.55
        _GridScale ("内部纹理密度", Range(2, 40)) = 10
        _PulseSpeed ("脉冲速度", Range(0, 10)) = 2
        _Intensity ("整体亮度", Range(0.5, 8)) = 1.9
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

        // 贴地圆盘：全部图案用极坐标 SDF 在片元里画，不依赖贴图
        Pass
        {
            Name "SkillRange"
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

            CBUFFER_START(UnityPerMaterial)
                float  _OuterRadius;
                float  _InnerRing;
                float  _Fill;
                float  _CastFlash;
                float4 _BaseColor;
                float4 _FillColor;
                float4 _EdgeColor;
                float  _Speed;
                float  _DashCount;
                float  _DashRatio;
                float  _GridScale;
                float  _PulseSpeed;
                float  _Intensity;
            CBUFFER_END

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

                // 极坐标：p 范围 [-1, 1]，r 为归一化半径，ang 为方位角
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                float ang = atan2(p.y, p.x);

                float R = _OuterRadius;
                const float aa = 0.012;

                float outerMask = 1.0 - smoothstep(R - aa, R + aa, r);
                float3 col = 0;

                // ---- 底圈：淡色区域 + 极坐标网格 + 雷达扫描 ----
                float radarPhase = frac((ang - t * _Speed) / 6.2831853);
                float radar = pow(1.0 - radarPhase, 6.0) * outerMask;

                float N = max(round(_GridScale), 1.0);
                float ringLine = 1.0 - smoothstep(0.0, 0.05, abs(frac(r * N * 0.5) - 0.5));
                float spokePhase = ang / 6.2831853 * N + t * _Speed * 0.08;
                float spokeLine = 1.0 - smoothstep(0.0, 0.025, abs(frac(spokePhase) - 0.5));
                float gridMask = outerMask * smoothstep(0.06, 0.12, r);

                col += _BaseColor.rgb * outerMask * 0.07;
                col += _BaseColor.rgb * (ringLine * 0.5 + spokeLine * 0.5) * gridMask * 0.15;
                col += _BaseColor.rgb * radar * 0.35;

                // ---- 填充区域：径向从中心向外填充，带流动斜纹 ----
                float fillR = _Fill * R;
                float fillMask = (1.0 - smoothstep(fillR - aa, fillR + aa, r)) * outerMask;
                float fillWave = 0.5 + 0.5 * sin(r * 26.0 - t * 5.0);

                float hatchPhase = frac((p.x * 0.8 + p.y) * N * 0.5 - t * 0.35);
                float hatch = 1.0 - smoothstep(0.0, 0.10, abs(hatchPhase - 0.5));

                col += _FillColor.rgb * fillMask * (0.32 + 0.18 * fillWave);
                col += _FillColor.rgb * fillMask * hatch * 0.24;

                // 填充波前亮线（进度为 0 时隐藏）
                float frontLine = smoothstep(fillR - 0.035, fillR - 0.014, r) *
                                  (1.0 - smoothstep(fillR - 0.003, fillR + 0.010, r)) * outerMask;
                col += _EdgeColor.rgb * frontLine * 1.45 * step(0.001, _Fill);

                // ---- 内圈：细亮环 + 辉光 ----
                float innerRing = 1.0 - smoothstep(0.0, 0.014, abs(r - _InnerRing));
                float innerGlow = exp(-abs(r - _InnerRing) * 38.0);
                col += _BaseColor.rgb * innerGlow * 0.5;
                col += _EdgeColor.rgb * innerRing * 0.5;

                // ---- 外圈：亮边 + 旋转虚线环 ----
                float rim = smoothstep(R - 0.045, R - 0.02, r) * outerMask;
                float rimLine = smoothstep(R - 0.018, R - 0.006, r) * outerMask;
                col += _BaseColor.rgb * rim * 0.45;
                col += _EdgeColor.rgb * rimLine * 0.9;

                float dashN = max(round(_DashCount), 1.0);
                float dashPhase = frac(ang / 6.2831853 * dashN - t * _Speed * 0.12);
                float dash = smoothstep(0.0, 0.06, dashPhase) *
                             (1.0 - smoothstep(_DashRatio - 0.06, _DashRatio, dashPhase));
                float dashBand = smoothstep(R - 0.115, R - 0.10, r) *
                                 (1.0 - smoothstep(R - 0.075, R - 0.06, r));
                col += _EdgeColor.rgb * dash * dashBand * 1.1;

                // ---- 朝向标记：外圈内侧沿 +X 方向的一段亮条 ----
                float wedge = (1.0 - smoothstep(0.035, 0.065, abs(ang))) *
                              smoothstep(R - 0.20, R - 0.17, r) * (1.0 - smoothstep(R - 0.05, R - 0.03, r)) * outerMask;
                col += _EdgeColor.rgb * wedge * 1.1;

                // ---- 施法闪光 ----
                float flash = saturate(_CastFlash);
                col += _EdgeColor.rgb * flash * (rim * 1.5 + outerMask * 0.25);
                col += _FillColor.rgb * flash * fillMask * 0.6;

                // ---- 整体脉冲与亮度 ----
                float pulse = 0.88 + 0.12 * sin(t * _PulseSpeed);
                col *= _Intensity * pulse;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
