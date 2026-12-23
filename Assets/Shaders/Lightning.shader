Shader "ShaderGallery/Lightning"
{
    Properties
    {
        [Header(Bolt)]
        _Intensity ("闪电亮度", Range(0, 30)) = 4
        _Strike ("闪击强度（0 = 熄灭）", Range(0, 1)) = 1
        _CoreWidth ("主干宽度（UV）", Range(0.0008, 0.03)) = 0.0045
        _GlowWidth ("辉光宽度（UV）", Range(0.005, 0.2)) = 0.05

        [Header(Shape)]
        _JaggedAmp ("折线扭曲幅度", Range(0, 0.35)) = 0.18
        _JaggedFreq ("细节摆动频率（备用倍率）", Range(0.5, 4)) = 1
        _Branches ("分叉强度", Range(0, 1)) = 0.85
        _Seed ("随机种子（每次闪击更新）", Float) = 3.7

        [Header(Color)]
        _BoltColor ("主干颜色", Color) = (0.85, 0.94, 1, 1)
        _GlowColor ("辉光颜色", Color) = (0.22, 0.42, 1, 1)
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
            Name "LightningForward"
            Tags { "LightMode" = "UniversalForward" }

            // 纯加法混合（HDR）：所有遮罩与强度都直接乘进 RGB，Alpha 不二次衰减
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define TRUNK_SEGMENTS 32
            #define BRANCH_SEGMENTS 10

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
                float4 _BoltColor;
                float4 _GlowColor;
                float  _Intensity;
                float  _Strike;
                float  _CoreWidth;
                float  _GlowWidth;
                float  _JaggedAmp;
                float  _JaggedFreq;
                float  _Branches;
                float  _Seed;
            CBUFFER_END

            // 确定性哈希：种子变化即得到一条全新的折线骨架
            float Hash11(float x)
            {
                return frac(sin(x * 12.9898 + _Seed * 78.233) * 43758.5453);
            }

            // 主干折线的第 k 个顶点（k = 0..32）。两端包络为 0，锚定在 x = 0.5（云心与落雷点），
            // 顶点直接取随机偏移形成真正的多段折线，而不是对 y 求连续函数（避免高频曲线横向抖动）
            float2 TrunkVertex(int k)
            {
                float y = (float)k / (float)TRUNK_SEGMENTS;
                float env = sin(saturate(y) * 3.14159265);
                float r = Hash11((float)k * 1.37 + 11.3);
                float x = 0.5 + (r - 0.5) * _JaggedAmp * 2.4 * env * saturate(_JaggedFreq);
                return float2(x, y);
            }

            // 主干折线上任意高度 y 处的精确插值点（供分支起点精确落在主干上）
            float2 TrunkPointAtY(float y)
            {
                float fy = saturate(y) * (float)TRUNK_SEGMENTS;
                int k = min((int)floor(fy), TRUNK_SEGMENTS - 1);
                float f = saturate(fy - (float)k);
                float2 a = TrunkVertex(k);
                float2 b = TrunkVertex(k + 1);
                return lerp(a, b, f);
            }

            float2 BranchVertex(int j, float2 origin, float endY, float slope, float seedOffset)
            {
                float u = (float)j / (float)BRANCH_SEGMENTS;
                float y = lerp(origin.y, endY, u);
                float x = lerp(origin.x, origin.x + slope, u);
                // 横向抖动随 u 增大而增强：分叉点处为 0（紧贴主干），末端自然偏移
                float r = Hash11(((float)j + seedOffset) * 2.13 + 57.1);
                x += (r - 0.5) * _JaggedAmp * 1.5 * u;
                return float2(x, y);
            }

            // 亮核 + 双层外晕截面亮度：dist 是真正的垂直欧氏距离，光晕宽度严格一致
            void EvalCrossSection(float dist, float widthScale, out float core, out float halo)
            {
                float cw = max(_CoreWidth * widthScale, 0.0004);
                float gw = max(_GlowWidth * max(widthScale, 0.2), 0.001);
                core = (1.0 - smoothstep(cw * 0.5, cw * 1.8, dist)) + exp(-dist / cw) * 0.5;
                halo = exp(-dist / gw) * 0.5 + exp(-dist / (gw * 0.3)) * 0.4;
            }

            // 一条完整分支（起点在主干的 startY 高度，斜向延伸到 endY 高度）
            void EvalBranchPolyline(float2 p, float startY, float endY, float slope, float seedOffset,
                                    out float core, out float halo)
            {
                core = 0.0;
                halo = 0.0;
                if (_Branches <= 0.001)
                {
                    return;
                }

                float2 origin = TrunkPointAtY(startY);
                float minD = 1e6;
                float bestU = 0.0;
                float2 a = origin;

                [loop]
                for (int j = 0; j < BRANCH_SEGMENTS; j++)
                {
                    float2 b = BranchVertex(j + 1, origin, endY, slope, seedOffset);
                    float2 ab = b - a;
                    float t = saturate(dot(p - a, ab) / max(dot(ab, ab), 1e-6));
                    float d = length(p - (a + ab * t));
                    if (d < minD)
                    {
                        minD = d;
                        bestU = ((float)j + t) / (float)BRANCH_SEGMENTS;
                    }
                    a = b;
                }

                float widthScale = lerp(0.85f, 0.18f, bestU);
                EvalCrossSection(minD, widthScale, core, halo);
                core *= lerp(1.0f, 0.3f, bestU);
                halo *= lerp(1.0f, 0.25f, bestU);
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
                if (_Strike <= 0.001)
                {
                    return half4(0, 0, 0, 1);
                }

                // 主干：逐段求点到线段的精确距离，记录最近点弧长参数用于宽度变化
                float minTrunkD = 1e6;
                float trunkT = 0.0;
                float2 a = TrunkVertex(0);

                [loop]
                for (int i = 0; i < TRUNK_SEGMENTS; i++)
                {
                    float2 b = TrunkVertex(i + 1);
                    float2 ab = b - a;
                    float t = saturate(dot(uv - a, ab) / max(dot(ab, ab), 1e-6));
                    float d = length(uv - (a + ab * t));
                    if (d < minTrunkD)
                    {
                        minTrunkD = d;
                        trunkT = ((float)i + t) / (float)TRUNK_SEGMENTS;
                    }
                    a = b;
                }

                float trunkCore, trunkHalo;
                EvalCrossSection(minTrunkD, lerp(1.2, 0.8, trunkT), trunkCore, trunkHalo);

                // 三条不同高度、不同倾角的分叉（同样走精确折线段距离）
                float c1, h1, c2, h2, c3, h3;
                EvalBranchPolyline(uv, 0.74, 0.36, -0.25, 11.3, c1, h1);
                EvalBranchPolyline(uv, 0.60, 0.22, 0.28, 47.9, c2, h2);
                EvalBranchPolyline(uv, 0.44, 0.15, -0.19, 83.1, c3, h3);

                float coreAll = trunkCore + (c1 + c2 + c3) * _Branches;
                float haloAll = trunkHalo + (h1 + h2 + h3) * _Branches;

                // 落雷点地面辉光（围绕 uv ≈ (0.5, 0.02) 的扁圆光斑）
                float2 groundDelta = (uv - float2(0.5, 0.02)) * float2(1.0, 4.0);
                float groundGlow = exp(-length(groundDelta) / 0.07) * 0.8;

                // 整道电弧同步高频闪烁（纯时间项）
                float sizzle = 0.9 + 0.1 * sin(_Time.y * 95.0);
                float gain = _Intensity * _Strike * sizzle;

                float3 col = _BoltColor.rgb * (coreAll * 1.6 + coreAll * coreAll * 0.15)
                             + _GlowColor.rgb * (haloAll * 1.25 + groundGlow);

                return half4(col * gain, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
