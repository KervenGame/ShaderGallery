Shader "ShaderGallery/Dissolve"
{
    Properties
    {
        [Header(Base)]
        _BaseMap ("基础贴图", 2D) = "white" {}
        _BaseColor ("基础颜色", Color) = (0.55, 0.62, 0.72, 1)
        _Metallic ("金属度", Range(0, 1)) = 0.1
        _Smoothness ("光滑度", Range(0, 1)) = 0.35

        [Header(Dissolve)]
        _DissolveThreshold ("溶解进度", Range(0, 1)) = 0
        _HeightWeight ("高度权重", Range(0, 1)) = 0.55
        _HeightMin ("溶解起始高度（世界Y）", Float) = -0.5
        _HeightMax ("溶解结束高度（世界Y）", Float) = 0.5
        _NoiseScale ("噪声缩放", Range(0.5, 30)) = 6
        _NoiseDetail ("噪声细节", Range(0, 1)) = 1
        _ScrollSpeed ("噪声翻滚速度", Range(-2, 2)) = 0.15

        [Header(Edge)]
        _EdgeColor ("边缘光颜色", Color) = (1, 0.55, 0.15, 1)
        _EdgeWidth ("边缘宽度", Range(0.001, 0.3)) = 0.06
        _EdgeIntensity ("边缘亮度", Range(0, 20)) = 6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        // ---------------- 正面：标准 PBR 光照 ----------------
        Pass
        {
            Name "DissolveForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                float  fogCoord   : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Metallic;
                float  _Smoothness;
                float  _DissolveThreshold;
                float  _HeightWeight;
                float  _HeightMin;
                float  _HeightMax;
                float  _NoiseScale;
                float  _NoiseDetail;
                float  _ScrollSpeed;
                float4 _EdgeColor;
                float  _EdgeWidth;
                float  _EdgeIntensity;
            CBUFFER_END

            // ---- 3D 值噪声：哈希 + 三线性插值 ----
            float hash31(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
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

            // 计算溶解值与边缘强度；被裁掉的部分直接 clip
            void ComputeDissolve(float3 positionOS, float3 positionWS, out float edge)
            {
                float3 p = positionOS * _NoiseScale + _Time.y * _ScrollSpeed;

                float detail = saturate(_NoiseDetail);
                float n1 = noise3(p);
                float n2 = noise3(p * 2.17 + 13.1);
                float n3 = noise3(p * 4.43 + 27.7);
                float n = lerp(n1, n1 * 0.6 + n2 * 0.28 + n3 * 0.12, detail);

                // 高度渐变：按世界 Y 从包围盒底部到顶部映射到 0~1，确保"从下往上"
                float range = max(_HeightMax - _HeightMin, 0.0001);
                float heightGrad = saturate((positionWS.y - _HeightMin) / range);
                float value = lerp(n, heightGrad, _HeightWeight);

                clip(value - _DissolveThreshold);

                float d = value - _DissolveThreshold;
                edge = 1.0 - saturate(d / max(_EdgeWidth, 0.0001));
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrmInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = nrmInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionOS = input.positionOS.xyz;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float edge;
                ComputeDissolve(input.positionOS, input.positionWS, edge);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = baseSample.rgb * _BaseColor.rgb;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                // 边缘发光：靠 Bloom 出辉光
                surfaceData.emission = _EdgeColor.rgb * _EdgeIntensity * edge * edge;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogCoord;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        // ---------------- 背面：让溶解后能看到内壁 ----------------
        Pass
        {
            Name "DissolveBack"
            // URP 对同一 ShaderTagId 只绘制一次；第二个前向 Pass 须用 SRPDefaultUnlit 才会被执行
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragBack
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD2;
                float  fogCoord   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Metallic;
                float  _Smoothness;
                float  _DissolveThreshold;
                float  _HeightWeight;
                float  _HeightMin;
                float  _HeightMax;
                float  _NoiseScale;
                float  _NoiseDetail;
                float  _ScrollSpeed;
                float4 _EdgeColor;
                float  _EdgeWidth;
                float  _EdgeIntensity;
            CBUFFER_END

            float hash31(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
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

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = posInputs.positionWS;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 fragBack(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 p = input.positionOS * _NoiseScale + _Time.y * _ScrollSpeed;
                float detail = saturate(_NoiseDetail);
                float n = lerp(noise3(p),
                               noise3(p) * 0.6 + noise3(p * 2.17 + 13.1) * 0.28 + noise3(p * 4.43 + 27.7) * 0.12,
                               detail);

                float range = max(_HeightMax - _HeightMin, 0.0001);
                float heightGrad = saturate((input.positionWS.y - _HeightMin) / range);
                float value = lerp(n, heightGrad, _HeightWeight);

                clip(value - _DissolveThreshold);

                float d = value - _DissolveThreshold;
                float edge = 1.0 - saturate(d / max(_EdgeWidth, 0.0001));

                // 内壁：压暗的基础色 + 更亮的边缘，形成"烧穿"的层次
                float3 inner = _BaseColor.rgb * 0.16;
                inner += _EdgeColor.rgb * _EdgeIntensity * edge * edge * 0.75;

                return half4(MixFog(inner, input.fogCoord), 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}



