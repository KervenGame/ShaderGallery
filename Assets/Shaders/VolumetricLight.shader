Shader "ShaderGallery/VolumetricLight"
{
    Properties
    {
        [Header(Raymarch)]
        _RaySteps ("步进次数", Range(8, 256)) = 160
        _MaxDistance ("最大步进距离", Range(5, 120)) = 60
        _Density ("介质密度", Range(0, 3)) = 0.35

        [Header(Scattering)]
        _ScatterIntensity ("散射强度", Range(0, 8)) = 1.5
        _ScatterColor ("散射颜色", Color) = (1, 0.86, 0.62, 1)
        _Anisotropy ("前向散射强度", Range(-0.9, 0.9)) = 0.62

        [Header(Noise)]
        _NoiseScale ("噪声缩放", Range(0.01, 1.5)) = 0.16
        _NoiseSpeed ("噪声流动速度", Range(-2, 2)) = 0.22
        _NoiseStrength ("噪声强度", Range(0, 1)) = 0.55

        [Header(Falloff)]
        _HeightFalloff ("高度衰减", Range(0, 1)) = 0.18
        _HeightBase ("衰减基准高度", Range(-5, 10)) = 0
        _DistanceFade ("距离衰减", Range(0, 1)) = 0.85

        [Header(Dither)]
        _Jitter ("抖动强度", Range(0, 1)) = 1
        _VolShadowBias ("体积阴影偏置", Range(0, 0.5)) = 0.08
        _Floor ("雾基线（高通阈值）", Range(0, 0.3)) = 0.05
        _Contrast ("光柱增益", Range(1, 60)) = 14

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

        // 全屏后处理：挂在相机前的 Quad 上，采样场景深度与主光阴影贴图做体积散射
        Pass
        {
            Name "VolumetricLight"
            Tags { "LightMode" = "UniversalForward" }

            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHT_LAYERS
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float  _RaySteps;
                float  _MaxDistance;
                float  _Density;
                float  _ScatterIntensity;
                float4 _ScatterColor;
                float  _Anisotropy;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _NoiseStrength;
                float  _HeightFalloff;
                float  _HeightBase;
                float  _DistanceFade;
                float  _Jitter;
                float  _VolShadowBias;
                float  _Floor;
                float  _Contrast;
            CBUFFER_END

            #define VOL_PI 3.14159265

            // ---- 散列与 3D 值噪声 ----
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float hash31(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);

                float4 a = float4(hash31(i + float3(0, 0, 0)),
                                  hash31(i + float3(1, 0, 0)),
                                  hash31(i + float3(0, 1, 0)),
                                  hash31(i + float3(1, 1, 0)));
                float4 b = float4(hash31(i + float3(0, 0, 1)),
                                  hash31(i + float3(1, 0, 1)),
                                  hash31(i + float3(0, 1, 1)),
                                  hash31(i + float3(1, 1, 1)));

                float ab = lerp(lerp(a.x, a.y, f.x), lerp(a.z, a.w, f.x), f.y);
                float bb = lerp(lerp(b.x, b.y, f.x), lerp(b.z, b.w, f.x), f.y);
                return lerp(ab, bb, f.z);
            }

            // Henyey-Greenstein 相位函数（4π 归一化，各向同性时返回 1）
            float PhaseHG(float cosTheta, float g)
            {
                float g2 = g * g;
                float denom = 1.0 + g2 - 2.0 * g * cosTheta;
                denom = max(denom, 1e-4);
                return (1.0 - g2) / pow(denom, 1.5);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv;

                // 场景颜色（已渲染的不透明画面）
                half3 sceneColor = SampleSceneColor(uv);

                // 深度 → 世界坐标
                float rawDepth = SampleSceneDepth(uv);
                float3 worldPos = ComputeWorldSpacePosition(uv, rawDepth, unity_MatrixInvVP);

                float3 camPos = _WorldSpaceCameraPos;
                float3 toPoint = worldPos - camPos;
                float sceneDist = length(toPoint);
                float3 rayDir = sceneDist > 1e-4 ? toPoint / sceneDist : float3(0, 0, 1);

                // 天空（深度接近远平面）时也用最大距离内的介质
                float rayLen = min(sceneDist, _MaxDistance);

                Light mainLight = GetMainLight();
                float3 lightDir = normalize(mainLight.direction);
                float3 lightColor = mainLight.color;

                // 前向散射：视线与光线的夹角
                float cosTheta = saturate(dot(rayDir, lightDir));
                float phase = min(PhaseHG(cosTheta, _Anisotropy), 6.0);

                // 抖动：用屏幕坐标做随机偏移，打散步进条带
                // 注意：先算 [-1,1] 的随机数，再乘强度；写成 (_Jitter*2-1) 会在 _Jitter=0 时仍产生 -1 偏移
                float jitter = _Jitter * (hash21(uv * _ScreenParams.xy) * 2.0 - 1.0);

                int steps = (int)max(_RaySteps, 1.0);
                float stepSize = rayLen / (float)steps;

                float extinction = 0.0;

                [loop]
                for (int i = 0; i < steps; i++)
                {
                    float t = ((float)i + 0.5 + jitter) * stepSize;
                    t = clamp(t, 0.0, rayLen);

                    float3 samplePos = camPos + rayDir * t;

                    // 高度衰减：越靠近基准高度越浓
                    float heightFalloff = exp(-max(samplePos.y - _HeightBase, 0.0) * _HeightFalloff);

                    // 距离衰减：远处变稀
                    float distFade = saturate(1.0 - (t / max(_MaxDistance, 1e-3)) * _DistanceFade);

                    // 3D 噪声：让体积有流动的絮状结构
                    float n = noise3D(samplePos * _NoiseScale + float3(0.0, _Time.y * _NoiseSpeed, _Time.y * _NoiseSpeed * 0.6));
                    float density = _Density * heightFalloff * distFade * lerp(1.0, n * 1.6, _NoiseStrength);

                    // 主光阴影：只有被照亮的位置才产生散射
                    // 体积采样发生在空气里，没有表面可做 normal bias，
                    // 直接把采样点沿光线方向推一点，并用两次采样平均来压掉痤疮噪点
                    float3 biasedPos = samplePos - lightDir * _VolShadowBias;
                    float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(biasedPos));
                    shadow += MainLightRealtimeShadow(TransformWorldToShadowCoord(biasedPos - lightDir * _VolShadowBias * 2.0));
                    shadow *= 0.5;

                    extinction += shadow * density * stepSize;
                }

                // 高通：减掉全域基线，只保留超过阈值的部分（即真正的光柱）
                // 消光在"阴影区"和"光柱区"可能只差几倍，不减去基线会让整屏糊成一片雾
                float t = saturate((extinction - _Floor) * _Contrast);
                float shaped = t * t * (3.0 - 2.0 * t); // smoothstep，柔化光柱边缘

                // 单次散射近似：整形后的消光 × 相位 × 强度
                float scatterAmount = shaped * phase * _ScatterIntensity;

                // 软上限，避免直视光源时数值爆炸
                scatterAmount = scatterAmount / (1.0 + scatterAmount);

                half3 scatter = _ScatterColor.rgb * lightColor * scatterAmount;


                return half4(sceneColor + scatter, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}












