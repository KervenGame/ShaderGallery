Shader "ShaderGallery/ProximityDissolve"
{
    Properties
    {
        [Header(Base)]
        _BaseMap ("基础贴图", 2D) = "white" {}
        _BaseColor ("基础颜色", Color) = (0.42, 0.60, 0.82, 1)
        _Metallic ("金属度", Range(0, 1)) = 0.35
        _Smoothness ("光滑度", Range(0, 1)) = 0.55

        [Header(Proximity)]
        _DissolveThreshold ("侵蚀强度（0 = 不溶解）", Range(0, 2)) = 0.95
        _InfluenceRadius ("基础影响半径（米）", Range(0.2, 4)) = 1.35
        _DissolveCenter ("侵蚀中心（世界坐标，脚本驱动）", Vector) = (0, 1.3, 0, 0)
        _NoiseScale ("噪声缩放", Range(0.5, 20)) = 3.5
        _NoiseStrength ("噪声扭曲强度", Range(0, 1.5)) = 0.8
        _ScrollSpeed ("噪声流动速度", Range(-3, 3)) = 0.45

        [Header(Edge)]
        _EdgeColor ("能量边缘颜色", Color) = (0.1, 0.72, 1, 1)
        _EdgeWidth ("边缘宽度（米）", Range(0.005, 0.3)) = 0.05
        _EdgeIntensity ("边缘亮度", Range(0, 20)) = 5.5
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

        HLSLINCLUDE
        #pragma target 3.5

        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _EdgeColor;
            float4 _DissolveCenter;
            float  _Metallic;
            float  _Smoothness;
            float  _DissolveThreshold;
            float  _InfluenceRadius;
            float  _NoiseScale;
            float  _NoiseStrength;
            float  _ScrollSpeed;
            float  _EdgeWidth;
            float  _EdgeIntensity;
        CBUFFER_END

        // ---- 3D 值噪声：哈希 + 三线性插值，两层细节叠加 ----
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

        // 返回像素到侵蚀边界的“剩余距离”（>= 0 保留，< 0 裁掉）。
        // 所有 Pass（外壁 / 内壁 / 阴影 / 深度）共用这一个函数，保证裁切边界完全一致。
        float EvalRemain(float3 positionOS, float3 positionWS)
        {
            float3 np = positionOS * _NoiseScale + _Time.y * _ScrollSpeed;
            float n = noise3(np) * 0.65 + noise3(np * 2.31 + 17.3) * 0.35;

            // 乘性扰动距离场：系数恒为正，_DissolveThreshold = 0 时孔半径为 0，绝不会误裁像素
            float dist = distance(positionWS, _DissolveCenter.xyz);
            float perturbedDist = dist * (1.0 + (n - 0.5) * _NoiseStrength);
            float holeRadius = _InfluenceRadius * _DissolveThreshold;
            return perturbedDist - holeRadius;
        }

        float EvalEdge(float remain)
        {
            float e = 1.0 - saturate(remain / max(_EdgeWidth, 0.0001));
            // 强度为 0 时不残留发光环
            return e * smoothstep(0.0, 0.04, _DissolveThreshold);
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

        // ---------------- 外壁：PBR 材质 + 能量侵蚀边缘 ----------------
        Pass
        {
            Name "ProximityForward"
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

                float remain = EvalRemain(input.positionOS, input.positionWS);
                clip(remain);
                float edge = EvalEdge(remain);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = baseSample.rgb * _BaseColor.rgb;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;
                // 锐利亮核 + 极窄能量外溢，保留高饱和青色而不是整片发白
                float rimGlow = exp(-remain * 26.0) * smoothstep(0.0, 0.04, _DissolveThreshold);
                surfaceData.emission = _EdgeColor.rgb * _EdgeIntensity * (edge * edge + rimGlow * 0.35);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogCoord;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        // ---------------- 内壁：裁开处露出的背面，压暗 + 等离子内缘 ----------------
        Pass
        {
            Name "ProximityBack"
            // 注意：URP 对同一 ShaderTagId 只绘制一次，第二个 Pass 必须写 SRPDefaultUnlit 才会被执行
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragBack
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            Varyings vert(Attributes input) { return BuildVaryings(input); }

            half4 fragBack(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float remain = EvalRemain(input.positionOS, input.positionWS);
                clip(remain);
                float edge = EvalEdge(remain);

                float3 normalWS = normalize(-input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                float fres = pow(1.0 - saturate(dot(normalWS, viewDirWS)), 3.0);

                float3 inner = _BaseColor.rgb * 0.07;
                inner += _EdgeColor.rgb * (fres * 0.28 + edge * edge * _EdgeIntensity * 0.75);
                inner = MixFog(inner, input.fogCoord);
                return half4(inner, 1.0);
            }
            ENDHLSL
        }

        // ---------------- 阴影投射：同样裁剪，避免完整影子残留 ----------------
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
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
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
                output.positionWS = positionWS;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(EvalRemain(input.positionOS, input.positionWS));
                return 0;
            }
            ENDHLSL
        }

        // ---------------- 深度预渲染：同样裁剪，保持深度纹理干净 ----------------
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
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(EvalRemain(input.positionOS, input.positionWS));
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
