Shader "ShaderGallery/Fire"
{
    Properties
    {
        [Header(Shape)]
        _BaseWidth ("火焰底部宽度", Range(0.2, 0.95)) = 0.68
        _FlameHeight ("火焰高度", Range(0.4, 1.05)) = 0.88
        _Sway ("火柱摆动幅度", Range(0, 0.35)) = 0.11

        [Header(Voronoi)]
        _NoiseScale ("Voronoi 缩放", Range(2, 20)) = 6.5
        _FlowSpeed ("向上流动速度", Range(0.2, 10)) = 2.8
        _VoronoiBlend ("双层 Voronoi 融合", Range(0, 1)) = 0.45
        _Erosion ("火舌侵蚀强度", Range(0, 1.5)) = 1.05
        _Softness ("火舌边缘柔和度", Range(0.02, 0.4)) = 0.12

        [Header(Core)]
        _CoreRadius ("内焰核心半径", Range(0.05, 0.5)) = 0.22

        [Header(Color)]
        _ColorOuter ("外焰颜色", Color) = (1, 0.14, 0.015, 1)
        _ColorMid ("中焰颜色", Color) = (1, 0.45, 0.04, 1)
        _ColorCore ("焰心颜色", Color) = (1, 0.92, 0.55, 1)
        _Intensity ("发光强度（配合 Bloom）", Range(0.5, 12)) = 1.4
        _Alpha ("整体透明度", Range(0, 1)) = 1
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
            Name "FireForward"
            Tags { "LightMode" = "UniversalForward" }

            // 加法混合：火焰彼此重叠、交叉面片重叠时叠加发光，不会露出黑色方形面片边缘
            Blend SrcAlpha One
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
                float4 _ColorOuter;
                float4 _ColorMid;
                float4 _ColorCore;
                float  _BaseWidth;
                float  _FlameHeight;
                float  _Sway;
                float  _NoiseScale;
                float  _FlowSpeed;
                float  _VoronoiBlend;
                float  _Erosion;
                float  _Softness;
                float  _CoreRadius;
                float  _Intensity;
                float  _Alpha;
            CBUFFER_END

            float2 hash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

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

            // 2D Voronoi：返回 F1 距离（离最近特征点的距离），特征点随时间轻微扭动，
            // 叠加向上滚动的 UV 后得到既上升又翻卷的火舌，而不是硬平移的斑点
            float VoronoiF1(float2 x, float time)
            {
                float2 n = floor(x);
                float2 f = frac(x);
                float minDistSq = 8.0;

                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2((float)i, (float)j);
                        float2 o = hash22(n + g);
                        o = 0.5 + 0.36 * sin(time + 6.2831853 * o);
                        float2 r = g + o - f;
                        minDistSq = min(minDistSq, dot(r, r));
                    }
                }
                return sqrt(minDistSq);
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
                float t = _Time.y;

                // ---- 1. 整体火柱摆动：越高处摆幅越大，底部根部固定 ----
                float sway = (valueNoise(float2(uv.y * 3.2 - t * 2.1, t * 0.85)) - 0.5) * 2.0 * _Sway * uv.y;
                sway += sin(t * 3.4 + uv.y * 5.2) * _Sway * 0.3 * uv.y;
                float cx = uv.x - sway;

                // ---- 2. 双层 Voronoi 融合（原文 #13 核心节点）----
                float2 vUV1 = float2(cx, uv.y) * _NoiseScale + float2(0.0, -t * _FlowSpeed);
                float2 vUV2 = float2(cx, uv.y) * (_NoiseScale * 1.73) + float2(5.7, -t * _FlowSpeed * 1.48);
                float v1 = VoronoiF1(vUV1, t * _FlowSpeed * 1.3);
                float v2 = VoronoiF1(vUV2, t * _FlowSpeed * 1.9 + 3.0);
                // VoronoiF1 在 0~1.2 间，映射成 0~1 的纹理感（细胞中心暗、边缘亮；这里反转成中心亮丝）
                float v = lerp(1.0 - saturate(v1), 1.0 - saturate(v2), _VoronoiBlend);

                // ---- 3. 外轮廓：到轴线的距离随高度收束（水滴形火形）----
                float baseY = 0.08;
                float topY = max(_FlameHeight, baseY + 0.1);
                float h = saturate((uv.y - baseY) / (topY - baseY));
                // 局部半宽：底部 _BaseWidth/2，向顶端线性收尖
                float halfWidth = (_BaseWidth * 0.5) * pow(1.0 - h, 0.85) + 0.012;
                float axisDist = abs(cx - 0.5) / halfWidth;

                // Voronoi 噪声侵蚀外轮廓：越往上侵蚀越强，把顶部切成一条条火舌
                float shapeVal = (1.0 - axisDist) + (v - 0.45) * _Erosion * (0.55 + 0.85 * h);
                float body = smoothstep(0.0, max(_Softness, 0.01), shapeVal);

                // 底部圆角收口、顶部高度截断
                body *= smoothstep(0.02, baseY + 0.06, uv.y) * (1.0 - smoothstep(topY - 0.08, topY + 0.05, uv.y));

                // ---- 4. 内焰核心：到核心圆心的距离（原文 Distance 节点），随噪声跳动 ----
                float coreCenterX = 0.5 + sway * 0.45;
                float2 coreP = float2((uv.x - coreCenterX) * 1.35, uv.y - 0.22);
                float coreDist = length(coreP);
                float coreField = 1.0 - coreDist / max(_CoreRadius, 0.02) + (v - 0.4) * 0.55;
                float coreMask = smoothstep(0.05, 0.55, coreField) * body;

                // ---- 5. 三段颜色：外焰红 -> 中焰橙 -> 焰心亮黄白 ----
                float heat = saturate(body * 0.72 + coreMask * 0.65 + (v - 0.5) * 0.22);
                float3 col = lerp(_ColorOuter.rgb, _ColorMid.rgb, smoothstep(0.08, 0.52, heat));
                col = lerp(col, _ColorCore.rgb, smoothstep(0.58, 0.96, heat));

                // 火焰闪烁
                float flicker = 0.9 + 0.1 * sin(t * 13.7) + 0.07 * sin(t * 23.1 + 1.7);
                col *= _Intensity * flicker * (0.75 + 0.5 * heat);

                // 面片左右与最外圈硬边界淡出，配合星形交叉面片任意角度观察都无缝
                float edgeFade = smoothstep(0.0, 0.06, uv.x) * (1.0 - smoothstep(0.94, 1.0, uv.x))
                                 * smoothstep(0.0, 0.03, uv.y);
                float alpha = saturate(body * 0.92) * _Alpha * edgeFade;

                return half4(col * alpha, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
