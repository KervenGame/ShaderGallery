Shader "ShaderGallery/Freeze"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("基础颜色", Color) = (0.55, 0.58, 0.66, 1)
        _Metallic ("金属度", Range(0, 1)) = 0.05
        _Smoothness ("光滑度", Range(0, 1)) = 0.3

        [Header(Freeze)]
        _Progress ("渐变进度", Range(0, 1)) = 0.5
        _HeightWeight ("高度权重", Range(0, 1)) = 0.55
        _HeightMin ("起始高度（世界Y）", Float) = -0.5
        _HeightMax ("结束高度（世界Y）", Float) = 0.5
        _NoiseScale ("噪声缩放", Range(0.5, 30)) = 4.5
        _NoiseDetail ("噪声细节", Range(0, 1)) = 0.7
        _ScrollSpeed ("噪声翻滚速度", Range(-2, 2)) = 0.08

        [Header(FrozenLook)]
        _FrozenColor ("冻结颜色", Color) = (0.62, 0.86, 1, 1)
        _FrozenSmoothness ("冻结光滑度", Range(0, 1)) = 0.88
        _FrozenMetallic ("冻结金属度", Range(0, 1)) = 0.1
        _PatternScale ("结晶裂纹缩放", Range(1, 40)) = 9
        _PatternStrength ("结晶面强度", Range(0, 1)) = 0.55
        _CrackStrength ("裂纹强度", Range(0, 1)) = 0.2
        _CrackColor ("裂纹颜色", Color) = (0.12, 0.2, 0.3, 1)
        _RimColor ("边缘光颜色", Color) = (0.65, 0.9, 1, 1)
        _RimPower ("边缘光指数", Range(0.5, 8)) = 2.5
        _RimIntensity ("边缘光强度", Range(0, 6)) = 1.6

        [Header(Front)]
        _EdgeColor ("前沿颜色", Color) = (0.7, 0.95, 1, 1)
        _EdgeWidth ("前沿宽度", Range(0.005, 0.25)) = 0.07
        _EdgeIntensity ("前沿亮度", Range(0, 20)) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "FreezeForward"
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float  _Metallic;
                float  _Smoothness;
                float  _Progress;
                float  _HeightWeight;
                float  _HeightMin;
                float  _HeightMax;
                float  _NoiseScale;
                float  _NoiseDetail;
                float  _ScrollSpeed;
                float4 _FrozenColor;
                float  _FrozenSmoothness;
                float  _FrozenMetallic;
                float  _PatternScale;
                float  _PatternStrength;
                float  _CrackStrength;
                float4 _CrackColor;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float4 _EdgeColor;
                float  _EdgeWidth;
                float  _EdgeIntensity;
            CBUFFER_END

            // ---- 3D 值噪声 ----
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

            // ---- 3D Voronoi：edgeDist 是到最近细胞边界的距离（画裂纹），cellId 是细胞随机值（画结晶面）----
            float3 hash33(float3 p)
            {
                p = float3(dot(p, float3(127.1, 311.7, 74.7)),
                           dot(p, float3(269.5, 183.3, 246.1)),
                           dot(p, float3(113.5, 271.9, 124.6)));
                return frac(sin(p) * 43758.5453);
            }

            void Voronoi(float3 p, out float edgeDist, out float cellId)
            {
                float3 ip = floor(p);
                float3 fp = frac(p);
                float f1 = 10.0;
                float f2 = 10.0;
                float id = 0.0;

                for (int z = -1; z <= 1; z++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 g = float3(x, y, z);
                            float3 o = hash33(ip + g);
                            float3 r = g + o - fp;
                            float d = dot(r, r);

                            if (d < f1)
                            {
                                f2 = f1;
                                f1 = d;
                                id = hash31(ip + g + 7.1);
                            }
                            else if (d < f2)
                            {
                                f2 = d;
                            }
                        }
                    }
                }

                edgeDist = sqrt(f2) - sqrt(f1);
                cellId = id;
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
                output.positionOS = input.positionOS.xyz;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // ---- 冻结前沿：3D 噪声 + 世界高度渐变，从下往上推进 ----
                float3 np = input.positionOS * _NoiseScale + _Time.y * _ScrollSpeed;
                float n1 = noise3(np);
                float n2 = noise3(np * 2.17 + 13.1);
                float n = lerp(n1, n1 * 0.62 + n2 * 0.38, _NoiseDetail);

                float range = max(_HeightMax - _HeightMin, 0.0001);
                float heightGrad = saturate((input.positionWS.y - _HeightMin) / range);
                float value = lerp(n, heightGrad, _HeightWeight);

                // progress=0 时阈值低于 0（完全未冻结），progress=1 时阈值高于 1（完全冻结）
                float threshold = _Progress * 1.12 - 0.06;
                float soft = 0.035;
                float frozen = 1.0 - smoothstep(threshold - soft, threshold + soft, value);

                float dFront = threshold - value;
                float edge = saturate(1.0 - abs(dFront) / max(_EdgeWidth, 0.0001));
                // 进度在两端时不显示前沿光，避免 0% 底部 / 100% 顶部残留一圈亮线
                float frontGate = smoothstep(0.0, 0.06, _Progress) * (1.0 - smoothstep(0.94, 1.0, _Progress));
                edge *= frontGate;

                // ---- 冻结外观：Voronoi 结晶面 + 裂纹 ----
                float edgeDist, cellId;
                Voronoi(input.positionWS * _PatternScale, edgeDist, cellId);
                float crack = 1.0 - smoothstep(0.0, 0.14, edgeDist);

                float3 frozenAlbedo = _FrozenColor.rgb * lerp(1.0, 0.72 + 0.55 * cellId, _PatternStrength);
                frozenAlbedo = lerp(frozenAlbedo, _CrackColor.rgb, crack * _CrackStrength);
                frozenAlbedo *= 0.9 + 0.2 * n;

                float3 albedo = lerp(_BaseColor.rgb, frozenAlbedo, frozen);
                float smoothness = lerp(_Smoothness, _FrozenSmoothness * (0.85 + 0.3 * cellId), frozen);
                smoothness *= 1.0 - crack * _CrackStrength * 0.85 * frozen;
                float metallic = lerp(_Metallic, _FrozenMetallic, frozen);

                // ---- 菲涅尔边缘光（只作用在冻结区域）+ 前沿发光 ----
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fres = pow(1.0 - saturate(dot(N, V)), _RimPower);

                float3 emission = _RimColor.rgb * _RimIntensity * fres * frozen;
                emission += _EdgeColor.rgb * _EdgeIntensity * edge * edge;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = metallic;
                surfaceData.smoothness = saturate(smoothness);
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;
                surfaceData.emission = emission;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogCoord;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(N);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
