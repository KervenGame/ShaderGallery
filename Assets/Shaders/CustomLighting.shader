Shader "ShaderGallery/CustomLighting"
{
    Properties
    {
        [Header(Model)]
        _ModelIndex ("光照模型（0 Lambert / 1 Half-Lambert / 2 Oren-Nayar / 3 Minnaert / 4 次表面 / 5 各向异性）", Range(0, 5)) = 0

        [Header(Base)]
        _BaseColor ("基础颜色", Color) = (0.80, 0.80, 0.82, 1)
        _AmbientStrength ("环境光强度", Range(0, 1.5)) = 0.30

        [Header(Diffuse)]
        _Wrap ("Wrap 包裹", Range(0, 1)) = 0.45
        _OrenRoughness ("Oren-Nayar 粗糙度", Range(0, 1)) = 0.7
        _MinnaertPower ("Minnaert 指数", Range(0.1, 4)) = 1.0
        _Thickness ("次表面厚度", Range(0, 1)) = 0.6
        _Translucency ("次表面透光", Range(0, 2)) = 0.9
        _SSSColor ("次表面颜色", Color) = (1.0, 0.35, 0.22, 1)

        [Header(Specular)]
        _SpecColor ("高光颜色", Color) = (1, 1, 1, 1)
        _Smoothness ("光滑度", Range(0, 1)) = 0.55
        _SpecIntensity ("高光强度", Range(0, 8)) = 0.9
        _Anisotropy ("各向异性强度（模型 5）", Range(0, 1)) = 0.85
        _AnisoShift ("各向异性偏移（模型 5）", Range(-1, 1)) = 0.35

        [Header(Rim)]
        _RimColor ("边缘光颜色", Color) = (0.55, 0.85, 1, 1)
        _RimPower ("边缘光宽度", Range(1, 8)) = 3.5
        _RimIntensity ("边缘光强度", Range(0, 4)) = 0.35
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

        // 自定义光照模型：不用 UniversalFragmentPBR，自己实现漫反射 / 高光 / 次表面 / 各向异性
        Pass
        {
            Name "CustomLightingForward"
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
                float  fogCoord   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float  _ModelIndex;
                float4 _BaseColor;
                float  _AmbientStrength;
                float  _Wrap;
                float  _OrenRoughness;
                float  _MinnaertPower;
                float  _Thickness;
                float  _Translucency;
                float4 _SSSColor;
                float4 _SpecColor;
                float  _Smoothness;
                float  _SpecIntensity;
                float  _Anisotropy;
                float  _AnisoShift;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
            CBUFFER_END

            // ------------------------------------------------------------------
            // 漫反射模型
            // ------------------------------------------------------------------

            // 0：Lambert，标准 N·L
            float DiffuseLambert(float NdotL)
            {
                return saturate(NdotL);
            }

            // 1：Half-Lambert / 包裹漫反射，把明暗交界推过阴影侧
            float DiffuseHalfLambert(float NdotL, float wrap)
            {
                float wrapped = (NdotL + wrap) / (1.0 + wrap);
                return saturate(wrapped) * saturate(wrapped);
            }

            // 2：Oren-Nayar（简化版），粗糙表面在掠射角更亮
            float DiffuseOrenNayar(float3 N, float3 L, float3 V, float roughness)
            {
                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));

                float3 Lp = L - N * dot(N, L);
                float3 Vp = V - N * dot(N, V);
                float LpLen = max(length(Lp), 1e-4);
                float VpLen = max(length(Vp), 1e-4);
                float cosPhi = saturate(dot(Lp / LpLen, Vp / VpLen));

                float r2 = roughness * roughness;
                float A = 1.0 - 0.5 * r2 / (r2 + 0.33);
                float B = 0.45 * r2 / (r2 + 0.09);

                float sinAlpha = sqrt(1.0 - NdotL * NdotL);
                float tanBeta = sqrt(1.0 - NdotV * NdotV) / max(NdotV, 1e-3);

                return saturate(NdotL * (A + B * cosPhi * sinAlpha * tanBeta));
            }

            // 3：Minnaert，边缘变暗的丝绒质感
            float DiffuseMinnaert(float NdotL, float NdotV, float power)
            {
                float a = pow(max(NdotL, 0.0), power);
                float b = pow(max(NdotV, 1e-3), 1.0 - power);
                return saturate(a * b);
            }

            // 4：次表面近似，包裹漫反射 + 背光透射
            float DiffuseSubsurface(float3 N, float3 L, float3 V, float wrap, float thickness)
            {
                float base = DiffuseHalfLambert(dot(N, L), wrap);

                // 背光透射：光从背面穿过时，视线与 -L 越接近越亮
                float back = saturate(dot(V, -L));
                float trans = pow(back, lerp(8.0, 1.5, saturate(thickness)));
                return saturate(base + trans * 0.65);
            }

            // ------------------------------------------------------------------
            // 高光模型
            // ------------------------------------------------------------------

            // 光滑度映射到 Blinn-Phong 指数
            float SpecExponent(float smoothness)
            {
                return exp2(lerp(2.0, 10.0, saturate(smoothness)));
            }

            // Blinn-Phong 高光
            float SpecBlinnPhong(float3 N, float3 L, float3 V, float smoothness)
            {
                float3 H = normalize(L + V);
                float NdotH = saturate(dot(N, H));
                float spec = pow(NdotH, SpecExponent(smoothness));
                // 能量归一化，避免光滑度变化时亮度大幅跳变
                return spec * lerp(0.08, 0.6, saturate(smoothness));
            }

            // Kajiya-Kay 各向异性高光（头发 / 丝绸），tangent 用世界 up 投影得到
            float SpecAnisotropic(float3 N, float3 L, float3 V, float3 T, float smoothness, float shift)
            {
                float3 H = normalize(L + V);
                float3 Tshift = normalize(T + N * shift);

                float TdotH = dot(Tshift, H);
                float sinTH = sqrt(max(1.0 - TdotH * TdotH, 0.0));
                float spec = pow(sinTH, SpecExponent(smoothness));
                return spec * lerp(0.08, 0.6, saturate(smoothness));
            }

            // ------------------------------------------------------------------
            // 统一着色：对一个光源计算完整光照
            // ------------------------------------------------------------------
            float3 ShadeLight(float3 N, float3 V, float3 L, float3 lightColor, float attenuation,
                               float3 albedo, float3 tangent)
            {
                float NdotL = dot(N, L);
                float NdotV = saturate(dot(N, V));

                int model = (int)round(_ModelIndex);
                float diffuse;
                if (model == 1)
                {
                    diffuse = DiffuseHalfLambert(NdotL, _Wrap);
                }
                else if (model == 2)
                {
                    diffuse = DiffuseOrenNayar(N, L, V, _OrenRoughness);
                }
                else if (model == 3)
                {
                    diffuse = DiffuseMinnaert(NdotL, NdotV, _MinnaertPower);
                }
                else if (model == 4)
                {
                    diffuse = DiffuseSubsurface(N, L, V, _Wrap, _Thickness);
                }
                else
                {
                    diffuse = DiffuseLambert(NdotL);
                }

                float spec;
                if (model == 5)
                {
                    spec = SpecAnisotropic(N, L, V, tangent, _Smoothness, _AnisoShift) * _Anisotropy;
                }
                else
                {
                    spec = SpecBlinnPhong(N, L, V, _Smoothness);
                }

                float3 diffuseColor = albedo * diffuse;
                // 次表面模型额外叠一层透光色
                if (model == 4)
                {
                    float3 transDir = -L;
                    float back = saturate(dot(V, transDir));
                    float trans = pow(back, lerp(8.0, 1.5, saturate(_Thickness))) * _Translucency;
                    diffuseColor += _SSSColor.rgb * albedo * trans;
                }

                float3 specular = _SpecColor.rgb * spec * _SpecIntensity;

                return (diffuseColor + specular) * lightColor * attenuation;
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
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 各向异性需要的切线：世界 up 投影到切平面（球体上得到水平环状高光）
                float3 up = float3(0.0, 1.0, 0.0);
                float3 T = up - N * dot(N, up);
                T = length(T) > 1e-4 ? normalize(T) : normalize(float3(1.0, 0.0, 0.0));

                float3 albedo = _BaseColor.rgb;

                // 环境光：SH（天空 / 地面颜色）
                float3 color = albedo * SampleSH(N) * _AmbientStrength;

                // ---- 主光 ----
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                color += ShadeLight(N, V, normalize(mainLight.direction), mainLight.color, mainAtten, albedo, T);

                // ---- 附加光（点光 / 聚光），最多受管线每物体上限约束 ----
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    color += ShadeLight(N, V, normalize(light.direction), light.color, atten, albedo, T);
                LIGHT_LOOP_END

                // ---- 菲涅尔边缘光 ----
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower);
                color += _RimColor.rgb * (rim * _RimIntensity);

                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        // 阴影投射：使用 URP 标准 ShadowCaster，保证物体能在地面投下阴影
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // Shadows.hlsl 用到 LerpWhiteTo，它定义在核心包的 CommonMaterial.hlsl 里
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float  _ModelIndex;
                float4 _BaseColor;
                float  _AmbientStrength;
                float  _Wrap;
                float  _OrenRoughness;
                float  _MinnaertPower;
                float  _Thickness;
                float  _Translucency;
                float4 _SSSColor;
                float4 _SpecColor;
                float  _Smoothness;
                float  _SpecIntensity;
                float  _Anisotropy;
                float  _AnisoShift;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
            CBUFFER_END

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
                return 0;
            }
            ENDHLSL
        }

        // 深度预渲染：URP 需要 DepthOnly 才能被深度纹理正确记录（SSAO / 深度雾）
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}

