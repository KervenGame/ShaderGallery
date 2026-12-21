Shader "ShaderGallery/ToonWater"
{
    Properties
    {
        [Header(Wave)]
        _WaveSpeed ("波浪速度", Range(0, 3)) = 0.6
        _WaveHeight ("波浪幅度", Range(0, 0.5)) = 0.08
        _WaveFrequency ("波浪频率", Range(0.1, 4)) = 0.7

        [Header(Flow)]
        _FlowScale ("水纹缩放", Range(0.1, 20)) = 1.6
        _FlowSpeed1 ("水纹流速A", Range(-2, 2)) = 0.15
        _FlowSpeed2 ("水纹流速B", Range(-2, 2)) = -0.11
        _RippleStrength ("细波强度", Range(0, 0.6)) = 0.18

        [Header(Color)]
        _WaterColor1 ("浅水颜色", Color) = (0.42, 0.86, 0.80, 1)
        _WaterColor2 ("深水颜色", Color) = (0.05, 0.36, 0.56, 1)
        _DepthFade ("深浅过渡距离", Range(0.2, 10)) = 2.4
        _Opacity ("整体不透明度", Range(0, 1)) = 0.86

        [Header(Toon)]
        _FresnelPower ("菲涅尔指数", Range(0.5, 8)) = 3
        _SpecColor ("高光颜色", Color) = (1, 1, 1, 1)
        _SpecSize ("高光大小", Range(0, 1)) = 0.5
        _SpecPower ("高光锐度", Range(8, 1024)) = 420

        [Header(Foam)]
        _FoamColor ("泡沫颜色", Color) = (1, 1, 1, 1)
        _FoamWidth ("泡沫宽度", Range(0, 1.5)) = 0.6
        _FoamNoiseScale ("泡沫纹理缩放", Range(0.5, 20)) = 5
        _FoamSpeed ("泡沫流动速度", Range(-2, 2)) = 0.25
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
            Name "ToonWaterForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  eyeDepth   : TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float  _WaveSpeed;
                float  _WaveHeight;
                float  _WaveFrequency;
                float  _FlowScale;
                float  _FlowSpeed1;
                float  _FlowSpeed2;
                float  _RippleStrength;
                float4 _WaterColor1;
                float4 _WaterColor2;
                float  _DepthFade;
                float  _Opacity;
                float  _FresnelPower;
                float4 _SpecColor;
                float  _SpecSize;
                float  _SpecPower;
                float4 _FoamColor;
                float  _FoamWidth;
                float  _FoamNoiseScale;
                float  _FoamSpeed;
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

            // ---- 顶点波浪：4 层方向正弦波叠加，同时解析求梯度 ----
            void AddWave(float2 p, float2 dir, float freqMul, float ampMul, float speedMul,
                         float t, inout float h, inout float2 grad)
            {
                float k = _WaveFrequency * freqMul;
                float phase = dot(dir, p) * k + t * _WaveSpeed * speedMul;
                h += ampMul * sin(phase);
                grad += dir * (ampMul * k * cos(phase));
            }

            void EvaluateWaves(float2 p, float t, out float height, out float2 grad)
            {
                float h = 0.0;
                float2 g = 0.0;
                AddWave(p, float2(0.949, 0.316),  1.0, 1.00, 1.00, t, h, g);
                AddWave(p, float2(-0.514, 0.857), 1.7, 0.55, 0.82, t, h, g);
                AddWave(p, float2(0.743, -0.669), 2.6, 0.30, 1.25, t, h, g);
                AddWave(p, float2(-0.970, -0.243), 3.9, 0.18, 1.60, t, h, g);

                const float ampSum = 2.03; // 1.0 + 0.55 + 0.30 + 0.18
                height = _WaveHeight * h / ampSum;
                grad = _WaveHeight * g / ampSum;
            }

            // ---- 两层滚动噪声：不同方向、不同速度混合 ----
            float FlowNoise(float2 p, float t)
            {
                float2 q = p * _FlowScale;
                float n1 = valueNoise(q + float2(0.75, 0.35) * (t * _FlowSpeed1));
                float n2 = valueNoise(q * 1.63 + float2(-0.4, 0.9) * (t * _FlowSpeed2) + 23.7);
                return n1 * 0.6 + n2 * 0.4;
            }

            float FoamNoise(float2 p, float t)
            {
                float2 q = p * _FoamNoiseScale;
                float n1 = valueNoise(q + float2(0.6, 0.25) * (t * _FoamSpeed));
                float n2 = valueNoise(q * 2.13 + float2(-0.35, 0.75) * (t * _FoamSpeed) + 11.7);
                return n1 * 0.65 + n2 * 0.35;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);

                // 顶点波浪（用世界 XZ 采样，多块水面也能无缝衔接）
                float height;
                float2 grad;
                EvaluateWaves(positionWS.xz, _Time.y, height, grad);
                positionWS.y += height;

                // 由波浪梯度直接得到法线，比差分更平滑
                float3 normalOS = normalize(float3(-grad.x, 1.0, -grad.y));

                output.positionWS = positionWS;
                output.normalWS = normalize(TransformObjectToWorldNormal(normalOS));
                output.positionCS = TransformWorldToHClip(positionWS);
                output.eyeDepth = -TransformWorldToView(positionWS).z;
                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float t = _Time.y;
                float2 p = input.positionWS.xz;
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 Nwave = normalize(input.normalWS);

                // ---- 细波：滚动噪声的梯度扰动法线，让菲涅尔亮边产生细微起伏 ----
                const float eps = 0.15;
                float r0 = FlowNoise(p, t);
                float rx = FlowNoise(p + float2(eps, 0.0), t);
                float rz = FlowNoise(p + float2(0.0, eps), t);
                float2 rgrad = float2(rx - r0, rz - r0) / eps;
                float3 N = normalize(Nwave + float3(-rgrad.x, 0.0, -rgrad.y) * _RippleStrength);

                // ---- 深度差：水面到场景（水底 / 岩石 / 桥桩）的距离 ----
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float thickness = max(sceneEye - input.eyeDepth, 0.0);

                // ---- 卡通色阶：深浅按 3 档量化 ----
                float depthT = saturate(thickness / max(_DepthFade, 0.01));
                float e = min(fwidth(depthT) * 0.75 + 0.002, 0.05);
                float stepped = (smoothstep(0.3333 - e, 0.3333 + e, depthT) +
                                 smoothstep(0.6667 - e, 0.6667 + e, depthT)) * 0.5;
                float3 waterCol = lerp(_WaterColor1.rgb, _WaterColor2.rgb, stepped);

                // ---- 卡通光照：主光方向做 3 档明暗（用波浪法线，色带干净利落）----
                float ndl = dot(Nwave, L);
                float lit = smoothstep(0.42, 0.46, ndl);
                float bright = smoothstep(0.48, 0.52, ndl);
                float3 col = waterCol * lerp(0.82, 1.00, lit);
                col += waterCol * 0.08 * bright;

                // ---- 流动水纹：两层滚动噪声混合后做硬边亮带 ----
                float streak = smoothstep(0.56, 0.60, r0);
                float3 streakCol = lerp(_WaterColor1.rgb, float3(1.0, 1.0, 1.0), 0.35);
                col = lerp(col, streakCol, streak * 0.45);

                // ---- 菲涅尔：掠射角出一圈亮边（远处水面）----
                float fres = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float rim = smoothstep(0.35, 0.40, fres);
                float3 rimCol = lerp(_WaterColor1.rgb, float3(0.86, 0.95, 1.0), 0.5);
                col = lerp(col, rimCol, rim * 0.55);

                // ---- 卡通高光：半程向量点乘量化成硬边光斑 ----
                float3 H = normalize(L + V);
                float specBase = pow(saturate(dot(Nwave, H)), _SpecPower);
                float cutoff = lerp(0.9, 0.05, saturate(_SpecSize));
                float spec = smoothstep(cutoff - 0.03, cutoff + 0.03, specBase);
                float3 specCol = _SpecColor.rgb * (0.4 + 0.6 * mainLight.color);
                col = lerp(col, specCol, spec);

                // ---- 岸边泡沫：深度差 + 噪声做锯齿状边缘 ----
                float foamF = thickness / max(_FoamWidth, 0.001);
                float fn = FoamNoise(p, t);
                float foamEdge = 0.25 + 0.70 * fn;
                float foam = 1.0 - smoothstep(-0.06, 0.06, foamF - foamEdge);
                col = lerp(col, _FoamColor.rgb, foam);

                // ---- 透明度：浅水更透、深水更实，泡沫与高光不透明 ----
                float alpha = lerp(_Opacity * 0.45, _Opacity, depthT);
                alpha = saturate(alpha + rim * 0.30 + streak * 0.05);
                alpha = lerp(alpha, 1.0, max(foam, spec));

                col = MixFog(col, input.fogCoord);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
