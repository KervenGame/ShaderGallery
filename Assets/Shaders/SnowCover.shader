Shader "ShaderGallery/SnowCover"
{
    Properties
    {
        [Header(BaseSurface)]
        _BaseColor ("基底颜色", Color) = (0.24, 0.25, 0.29, 1)
        _BaseMap ("基底贴图", 2D) = "white" {}
        _Metallic ("基底金属度", Range(0, 1)) = 0.08
        _Smoothness ("基底光滑度", Range(0, 1)) = 0.32

        [Header(SnowAccumulation)]
        _Progress ("积雪进度", Range(0, 1)) = 0.58
        _NoiseScale ("噪声缩放", Range(0.5, 20)) = 4.5
        _NoiseWeight ("噪声权重", Range(0, 0.65)) = 0.36
        _SnowNormalMin ("最小朝上分量 N·Up", Range(-0.2, 0.7)) = 0.18
        _EdgeSoftness ("雪线柔和度", Range(0.005, 0.25)) = 0.055

        [Header(SnowLook)]
        _SnowColor ("雪颜色", Color) = (0.93, 0.96, 1, 1)
        _SnowSmoothness ("雪光滑度", Range(0, 1)) = 0.16
        _SparkleIntensity ("雪面闪点", Range(0, 3)) = 0.85
        _RimColor ("雪棱冷光颜色", Color) = (0.62, 0.82, 1, 1)
        _RimPower ("雪棱菲涅尔指数", Range(0.5, 8)) = 3.5
        _RimIntensity ("雪棱冷光强度", Range(0, 2)) = 0.22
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

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _SnowColor;
            float4 _RimColor;
            float  _Metallic;
            float  _Smoothness;
            float  _Progress;
            float  _NoiseScale;
            float  _NoiseWeight;
            float  _SnowNormalMin;
            float  _EdgeSoftness;
            float  _SnowSmoothness;
            float  _SparkleIntensity;
            float  _RimPower;
            float  _RimIntensity;
        CBUFFER_END

        float hash31(float3 p)
        {
            p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        float3 hash33(float3 p)
        {
            p = float3(dot(p, float3(127.1, 311.7, 74.7)),
                       dot(p, float3(269.5, 183.3, 246.1)),
                       dot(p, float3(113.5, 271.9, 124.6)));
            return frac(sin(p) * 43758.5453);
        }

        float noise3(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);

            float n000 = hash31(i);
            float n100 = hash31(i + float3(1, 0, 0));
            float n010 = hash31(i + float3(0, 1, 0));
            float n110 = hash31(i + float3(1, 1, 0));
            float n001 = hash31(i + float3(0, 0, 1));
            float n101 = hash31(i + float3(1, 0, 1));
            float n011 = hash31(i + float3(0, 1, 1));
            float n111 = hash31(i + float3(1, 1, 1));

            float nx00 = lerp(n000, n100, f.x);
            float nx10 = lerp(n010, n110, f.x);
            float nx01 = lerp(n001, n101, f.x);
            float nx11 = lerp(n011, n111, f.x);
            return lerp(lerp(nx00, nx10, f.y), lerp(nx01, nx11, f.y), f.z);
        }

        // 积雪遮罩：0 = 完全露出基底，1 = 完全被雪覆盖
        float EvalSnowMask(float3 positionOS, float3 normalWS)
        {
            // 世界法线与正上方 (0,1,0) 的点积：平顶 ≈ 1，竖直侧壁 ≈ 0，朝下面 < 0
            float up = dot(normalize(normalWS), float3(0, 1, 0));
            float up01 = saturate(up * 0.5 + 0.5); // 映射到 [0,1]

            float n1 = noise3(positionOS * _NoiseScale);
            float n2 = noise3(positionOS * _NoiseScale * 2.43 + 11.7);
            float n = lerp(n1, n1 * 0.65 + n2 * 0.35, 0.6);

            // 法线朝向与噪声按权重混合，严格落在 [0,1] 内
            float field = saturate(lerp(up01, n, _NoiseWeight));

            // 进度 0 -> 阈值高于 1（无雪）；进度 1 -> 阈值低于 0（全雪）
            float threshold = lerp(1.06, -0.06, _Progress);
            float soft = max(_EdgeSoftness, 0.002);
            float cover = smoothstep(threshold - soft, threshold + soft, field);

            // 朝向门控：陡峭侧壁与朝下面不积雪，即使进度拉满也只保留顶面和坡面雪
            float normalGate = smoothstep(_SnowNormalMin - 0.08, _SnowNormalMin + 0.08, up);
            return cover * normalGate;
        }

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
            float3 positionOS : TEXCOORD2;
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
            VertexNormalInputs nrmInputs = GetVertexNormalInputs(input.normalOS);
            output.positionCS = posInputs.positionCS;
            output.positionWS = posInputs.positionWS;
            output.normalWS = nrmInputs.normalWS;
            output.positionOS = input.positionOS.xyz;
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "SnowCoverForward"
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

                float snowMask = EvalSnowMask(input.positionOS, input.normalWS);
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 baseAlbedo = baseSample.rgb * _BaseColor.rgb;

                // 雪面微颗粒：轻微明暗起伏，避免大片纯白像塑料
                float grain = noise3(input.positionWS * 42.0);
                float3 snowAlbedo = _SnowColor.rgb * (0.94 + 0.1 * grain);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = lerp(baseAlbedo, snowAlbedo, snowMask);
                surfaceData.metallic = lerp(_Metallic, 0.0, snowMask);
                surfaceData.smoothness = lerp(_Smoothness, _SnowSmoothness, snowMask);
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;

                float fres = pow(1.0 - saturate(dot(N, V)), _RimPower);
                surfaceData.emission = _RimColor.rgb * _RimIntensity * fres * snowMask;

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

                // 视角相关雪晶闪点：随机微法线对半角向量取高次幂，镜头转动时闪点跳跃
                if (_SparkleIntensity > 0.001 && snowMask > 0.01)
                {
                    Light mainLight = GetMainLight(inputData.shadowCoord);
                    float3 H = normalize(mainLight.direction + V);
                    float3 cell = floor(input.positionWS * 85.0);
                    float3 rnd = hash33(cell);
                    float3 glintN = normalize(N + (rnd - 0.5) * 1.2);
                    float glint = pow(saturate(dot(glintN, H)), 36.0) * step(0.78, rnd.x);
                    color.rgb += mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation
                                 * glint * _SparkleIntensity * snowMask;
                }

                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        // ---------------- 阴影投射：积雪岩石在地面投下完整阴影 ----------------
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

    FallBack "Universal Render Pipeline/Lit"
}
