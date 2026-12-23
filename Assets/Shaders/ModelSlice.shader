Shader "ShaderGallery/ModelSlice"
{
    Properties
    {
        [Header(Base)]
        _BaseMap ("基础贴图", 2D) = "white" {}
        _BaseColor ("基础颜色", Color) = (0.45, 0.62, 0.80, 1)
        _Metallic ("金属度", Range(0, 1)) = 0.6
        _Smoothness ("光滑度", Range(0, 1)) = 0.55

        [Header(SlicePlane)]
        _SliceProgress ("裁切进度", Range(0, 1)) = 0.38
        _SliceTilt ("切面倾斜角（度）", Range(0, 65)) = 14
        _SliceYaw ("切面方位角（度）", Range(0, 360)) = 200
        _SliceOrigin ("包围盒中心（脚本写入）", Vector) = (0, 1, 0, 0)
        _SliceMin ("法向投影下限（脚本写入）", Float) = -2
        _SliceMax ("法向投影上限（脚本写入）", Float) = 2

        [Header(CrossSection)]
        _EdgeColor ("切缘激光颜色", Color) = (0.25, 0.9, 1, 1)
        _EdgeWidth ("切缘宽度（米）", Range(0.002, 0.12)) = 0.02
        _EdgeIntensity ("切缘亮度", Range(0, 20)) = 7
        _GridScale ("截面网格密度", Range(1, 40)) = 8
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
            float4 _SliceOrigin;
            float  _Metallic;
            float  _Smoothness;
            float  _SliceProgress;
            float  _SliceTilt;
            float  _SliceYaw;
            float  _SliceMin;
            float  _SliceMax;
            float  _EdgeWidth;
            float  _EdgeIntensity;
            float  _GridScale;
        CBUFFER_END

        // 法线由倾斜角 / 方位角两个 Float 决定，和 C# ComputePlaneNormal 公式一致
        float3 GetSliceNormal()
        {
            float t = radians(_SliceTilt);
            float y = radians(_SliceYaw);
            return normalize(float3(sin(y) * sin(t), cos(t), cos(y) * sin(t)));
        }

        // 到切平面的有符号剩余量：>= 0 保留在切面下方（保留下半部，让朝上断面正对镜头），< 0 裁掉
        // _SliceProgress = 0 时切面位于最高点（完整保留），= 1 时切面落到底部（全部裁完）
        float EvalSliceRemain(float3 positionWS)
        {
            float planeOffset = lerp(_SliceMax, _SliceMin, saturate(_SliceProgress));
            return planeOffset - dot(positionWS - _SliceOrigin.xyz, GetSliceNormal());
        }

        float EvalEdgeGate()
        {
            // 0%（未裁到）与 100%（全部裁光）时不显示切缘线
            return smoothstep(0.0, 0.03, _SliceProgress) * (1.0 - smoothstep(0.97, 1.0, _SliceProgress));
        }

        void GetPlaneBasis(float3 n, out float3 t1, out float3 t2)
        {
            float3 refAxis = abs(n.z) < 0.99 ? float3(0, 0, 1) : float3(1, 0, 0);
            t1 = normalize(cross(n, refAxis));
            t2 = cross(n, t1);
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
            float2 uv         : TEXCOORD2;
            float  fogCoord   : TEXCOORD3;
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
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
            return output;
        }
        ENDHLSL

        // ---------------- 外表面：PBR + 激光切缘 ----------------
        Pass
        {
            Name "ModelSliceForward"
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

                float remain = EvalSliceRemain(input.positionWS);
                clip(remain);
                float edge = (1.0 - saturate(remain / max(_EdgeWidth, 0.0002))) * EvalEdgeGate();

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 normalWS = normalize(input.normalWS);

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
                surfaceData.emission = _EdgeColor.rgb * _EdgeIntensity * edge * edge;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = normalize(GetWorldSpaceViewDir(input.positionWS));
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

        // ---------------- 截面内壁：技术网格 + 扫描线，表现实心断面 ----------------
        Pass
        {
            Name "ModelSliceCrossSection"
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

                float remain = EvalSliceRemain(input.positionWS);
                clip(remain);
                float edge = (1.0 - saturate(remain / max(_EdgeWidth, 0.0002))) * EvalEdgeGate();

                float3 n = GetSliceNormal();
                float3 t1, t2;
                GetPlaneBasis(n, t1, t2);
                float2 rel = input.positionWS - _SliceOrigin.xyz;
                float2 planeUV = float2(dot(rel, t1), dot(rel, t2)) * _GridScale;

                // fwidth 抗锯齿网格线：不管距离远近都保持约 1 像素宽，不会摩尔纹
                float2 fw = max(fwidth(planeUV), float2(0.0001, 0.0001));
                float2 g = abs(frac(planeUV - 0.5) - 0.5) / fw;
                float gridLine = 1.0 - saturate(min(g.x, g.y));

                float scan = 0.5 + 0.5 * sin(planeUV.y * 0.4 - _Time.y * 3.0);
                float3 inner = _BaseColor.rgb * 0.1 + _EdgeColor.rgb * (0.03 + 0.03 * scan);
                inner += _EdgeColor.rgb * gridLine * 0.65;
                inner += _EdgeColor.rgb * _EdgeIntensity * edge * edge * 0.85;
                inner = MixFog(inner, input.fogCoord);
                return half4(inner, 1.0);
            }
            ENDHLSL
        }

        // ---------------- 阴影投射：只投射切剩部分的阴影 ----------------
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
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(EvalSliceRemain(input.positionWS));
                return 0;
            }
            ENDHLSL
        }

        // ---------------- 深度预渲染：同步裁切 ----------------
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                clip(EvalSliceRemain(input.positionWS));
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
