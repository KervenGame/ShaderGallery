Shader "ShaderGallery/MetalIce"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("主体色调", Color) = (0.95, 0.97, 1, 1)
        _Metallic ("不锈钢金属度", Range(0, 1)) = 0.95
        _Smoothness ("不锈钢光滑度", Range(0, 1)) = 0.92

        [Header(ViewUVShift)]
        _IceMix ("冰晶化比例（0 = 不锈钢，1 = 冰晶）", Range(0, 1)) = 0
        _ViewShift ("视角UV偏移强度", Range(-1, 1)) = 0.35
        _Tiling ("UV平铺缩放", Range(0.5, 10)) = 2
        _BandFrequency ("拉丝/晶纹密度", Range(4, 60)) = 22
        _FlowSpeed ("UV流动速度", Range(-3, 3)) = 0.15

        [Header(ReflectionAndGlow)]
        _EnvReflectionStrength ("金属棚灯反射强度", Range(0, 2)) = 0.75
        _CrystalGlow ("冰晶棱线发光", Range(0, 3)) = 0.85
        _EdgeColor ("冰晶棱光颜色", Color) = (0.3, 0.85, 1, 1)
        _EdgeRim ("冰晶边缘光强度", Range(0, 2)) = 0.45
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

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _EdgeColor;
            float  _Metallic;
            float  _Smoothness;
            float  _IceMix;
            float  _ViewShift;
            float  _Tiling;
            float  _BandFrequency;
            float  _FlowSpeed;
            float  _EnvReflectionStrength;
            float  _CrystalGlow;
            float  _EdgeRim;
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

        // 2D Voronoi：输出到晶胞边界的距离 edgeDist 与晶胞随机亮度
        void Voronoi2(float2 x, out float edgeDist, out float cellRand)
        {
            cellRand = 0.0;
            float2 n = floor(x);
            float2 f = frac(x);
            float md = 8.0;
            float2 mr = 0.0;
            float2 mg = 0.0;

            for (int j = -1; j <= 1; j++)
            {
                for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2((float)i, (float)j);
                    float2 o = hash22(n + g);
                    float2 r = g + o - f;
                    float d = dot(r, r);
                    if (d < md)
                    {
                        md = d;
                        mr = r;
                        mg = g;
                        cellRand = hash21(n + g + 3.1);
                    }
                }
            }

            // 第二遍求与最近晶胞边界的精确距离
            md = 8.0;
            for (int j2 = -1; j2 <= 1; j2++)
            {
                for (int i2 = -1; i2 <= 1; i2++)
                {
                    float2 g2 = float2((float)i2, (float)j2);
                    if (abs(mg.x - g2.x) + abs(mg.y - g2.y) < 0.5)
                    {
                        continue;
                    }
                    float2 o2 = hash22(n + g2);
                    float2 r2 = g2 + o2 - f;
                    float2 diff = r2 - mr;
                    float d2 = dot(0.5 * (mr + r2), normalize(diff));
                    md = min(md, d2);
                }
            }

            edgeDist = md;
        }

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float4 tangentOS  : TANGENT;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS   : TEXCOORD1;
            float4 tangentWS  : TEXCOORD2;
            float2 uv         : TEXCOORD3;
            float  fogCoord   : TEXCOORD4;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings BuildVaryings(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
            VertexNormalInputs nrmInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
            output.positionCS = posInputs.positionCS;
            output.positionWS = posInputs.positionWS;
            output.normalWS = nrmInputs.normalWS;

            // 程序化网格可能未写入 Tangent 顶点流：做长度兜底并给出与法线正交的备用切线，杜绝 NaN
            float3 nWS = normalize(nrmInputs.normalWS);
            float3 tWS = TransformObjectToWorldDir(input.tangentOS.xyz);
            tWS = tWS - nWS * dot(nWS, tWS);
            float tLen = length(tWS);
            if (tLen < 0.001)
            {
                tWS = normalize(abs(nWS.y) < 0.95 ? cross(float3(0, 1, 0), nWS) : cross(float3(1, 0, 0), nWS));
            }
            else
            {
                tWS = tWS / tLen;
            }
            output.tangentWS = float4(tWS, 1.0);
            output.uv = input.uv;
            output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "MetalIceForward"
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

            Varyings vert(Attributes input) { return BuildVaryings(input); }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = cross(N, T);

                // ---- 原文 #7 核心：切线空间 View Direction 驱动 UV 偏移（Tiling And Offset）----
                float3 viewTS = float3(dot(V, T), dot(V, B), dot(V, N));
                float2 uvShift = input.uv * _Tiling + viewTS.xy * _ViewShift + float2(_Time.y * _FlowSpeed, _Time.y * _FlowSpeed * 0.35);

                float ice = smoothstep(0.0, 1.0, _IceMix);

                // ---- 不锈钢：拉丝条纹 + 视角偏移的视差金属纹 + 棚灯软箱反射 ----
                float brushStreak = valueNoise(float2(uvShift.x * 4.0, uvShift.y * _BandFrequency * 2.5)) * 0.6
                                    + valueNoise(float2(uvShift.x * 14.0, uvShift.y * _BandFrequency * 6.0)) * 0.4;
                float metalBand = sin(uvShift.x * _BandFrequency * 0.5) * 0.5 + 0.5;
                float metalShade = saturate(brushStreak * 0.65 + metalBand * 0.35);
                float3 metalAlbedo = lerp(float3(0.32, 0.34, 0.39), float3(0.95, 0.97, 1.0), metalShade);

                // 铬钢质感来自“暗反射区 + 锐利明亮棚灯条”的强反差，而不是均匀亮白
                float3 R = reflect(-V, N);
                float envBands = smoothstep(0.1, 0.7, sin(R.y * 5.5 + R.x * 2.2 + viewTS.x * _ViewShift * 4.0));
                float softbox1 = pow(saturate(dot(R, normalize(float3(0.45, 0.75, -0.5)))), 90.0);
                float softbox2 = pow(saturate(dot(R, normalize(float3(-0.6, 0.45, -0.6)))), 120.0);
                float3 envReflect = float3(0.18, 0.21, 0.28) * (0.25 + 1.1 * envBands)
                                    + float3(2.2, 2.25, 2.4) * (softbox1 + softbox2 * 0.9);

                // ---- 冰晶：Voronoi 晶面 + 晶界亮棱 ----
                float edgeDist, cellRand;
                Voronoi2(uvShift * (_BandFrequency * 0.14), edgeDist, cellRand);
                float seam = 1.0 - smoothstep(0.0, 0.045, edgeDist);
                float3 iceAlbedo = float3(0.42, 0.72, 0.95) * (0.75 + 0.4 * cellRand);

                float fres = pow(1.0 - saturate(dot(N, V)), 3.0);

                float3 albedo = lerp(metalAlbedo * _BaseColor.rgb, iceAlbedo, ice);
                float metallic = lerp(_Metallic, 0.06, ice);
                float smoothness = lerp(_Smoothness, 0.82, ice);

                // 金属棚灯反射加入金属自身亮度（无 HDRI 天空盒时也有镜面高光），冰晶棱线发光叠加在冰侧
                float3 metalEnv = envReflect * _EnvReflectionStrength * metallic * (1.0 - ice);
                float3 iceEmission = _EdgeColor.rgb * (seam * _CrystalGlow + fres * _EdgeRim * 2.0) * ice;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = metallic;
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;
                surfaceData.emission = metalEnv + iceEmission;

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

        // ---------------- 阴影投射 ----------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        // ---------------- 深度预渲染 ----------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
