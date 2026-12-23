Shader "ShaderGallery/FlagWave"
{
    Properties
    {
        [Header(Fabric)]
        _BaseColor ("旗面颜色", Color) = (0.82, 0.09, 0.07, 1)
        _EmblemColor ("徽章颜色", Color) = (1, 0.78, 0.2, 1)
        _Smoothness ("布料光滑度", Range(0, 1)) = 0.28

        [Header(Wave)]
        _WaveAmplitude ("波浪幅度", Range(0, 0.5)) = 0.3
        _WaveFrequency ("波浪频率", Range(1, 15)) = 4.5
        _WindSpeed ("风速", Range(0, 8)) = 2.4
        _NoiseScale ("噪声缩放", Range(0.5, 12)) = 3
        _NoiseStrength ("噪声扰动", Range(0, 1)) = 0.35
        _RootPinPower ("旗根固定指数", Range(0.5, 3)) = 1.2

        [Header(Emblem)]
        _EmblemRadius ("徽章半径（UV比例）", Range(0.06, 0.35)) = 0.17
        _MeshSize ("旗面尺寸（宽,高）", Vector) = (2.4, 1.5, 0, 0)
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
            float4 _EmblemColor;
            float4 _MeshSize;
            float  _Smoothness;
            float  _WaveAmplitude;
            float  _WaveFrequency;
            float  _WindSpeed;
            float  _NoiseScale;
            float  _NoiseStrength;
            float  _RootPinPower;
            float  _EmblemRadius;
        CBUFFER_END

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

        // 布料波场：振幅乘以 pow(uv.x, RootPinPower)，uv.x=0 处（旗杆侧）严格固定不动！
        float3 WaveOffset(float2 uv)
        {
            float pin = pow(saturate(uv.x), max(_RootPinPower, 0.01));
            float t = _Time.y * _WindSpeed;

            float n = valueNoise(float2(uv.x * _NoiseScale - t * 0.45, uv.y * _NoiseScale * 0.8 + t * 0.12)) - 0.5;
            float phase = uv.x * _WaveFrequency - t * 2.0;
            float wave = sin(phase) * 0.62 + sin(phase * 1.63 + uv.y * 3.2) * 0.38;

            float z = (wave + n * _NoiseStrength * 2.2) * _WaveAmplitude * pin;
            float y = sin(phase * 0.6 + uv.y * 4.5) * _WaveAmplitude * 0.18 * pin;
            // 布料长度近似守恒：波浪越大，自由端向内收拢越明显
            float x = -abs(z) * 0.32 * uv.x;
            return float3(x, y, z);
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

        float3 DisplaceOS(float3 posOS, float2 uv)
        {
            return posOS + WaveOffset(uv);
        }

        float3 ComputeNormalOS(float3 posOS, float2 uv)
        {
            float du = 0.008;
            float dv = 0.012;
            float3 p0 = DisplaceOS(posOS, uv);
            float3 pu = DisplaceOS(posOS + float3(_MeshSize.x * du, 0, 0), uv + float2(du, 0));
            float3 pv = DisplaceOS(posOS + float3(0, _MeshSize.y * dv, 0), uv + float2(0, dv));
            float3 n = cross(pu - p0, pv - p0);
            float len = length(n);
            return len > 1e-5 ? n / len : float3(0, 0, 1);
        }

        // 精确五角星多边形 SDF：把角度折叠进 [0, π/5] 半扇区后，求射线与“外尖点到内凹点”线段的精确交点半径
        float Star5Mask(float2 p, float radius)
        {
            float phi = 0.62831853;           // π/5 = 36 度（半个扇区角度）
            float sector = 1.25663706;       // 2π/5 = 72 度
            float rel = atan2(p.y, p.x) - 1.5707963; // 五角星一个尖角朝上（π/2）
            float local = abs(frac(rel / sector + 0.5) - 0.5) * sector; // 折叠到 [0, π/5]

            float inner = radius * 0.4;
            float sinPhi = sin(phi);
            float radiusAtAngle = (radius * inner * sinPhi) / max(inner * sin(phi - local) + radius * sin(local), 1e-4);

            float d = length(p) - radiusAtAngle;
            return 1.0 - smoothstep(-0.0035, 0.0035, d);
        }

        struct ShadowVaryings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
        };
        ENDHLSL

        Pass
        {
            Name "FlagWaveForward"
            Tags { "LightMode" = "UniversalForward" }

            // 布料双面可见；法线按视线方向翻转保证正反两面光照一致
            Cull Off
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

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 displacedOS = DisplaceOS(input.positionOS.xyz, input.uv);
                float3 nrmOS = ComputeNormalOS(input.positionOS.xyz, input.uv);
                VertexPositionInputs pi = GetVertexPositionInputs(displacedOS);
                VertexNormalInputs ni = GetVertexNormalInputs(nrmOS);

                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = ni.normalWS;
                o.uv = input.uv;
                o.fogCoord = ComputeFogFactor(pi.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 N = normalize(input.normalWS);
                if (dot(N, V) < 0.0) N = -N; // 双面布料统一朝向观察者，不依赖网格绕序

                float2 uv = input.uv;
                // 旗面左上角（靠旗杆上侧）一枚五角金星 + 外圈光环
                float2 emblemCenter = float2(0.26, 0.62);
                float2 ep = float2((uv.x - emblemCenter.x) * 1.6, uv.y - emblemCenter.y);
                float star = Star5Mask(ep, _EmblemRadius);
                float ring = (1.0 - smoothstep(0.004, 0.011, abs(length(ep) - _EmblemRadius * 1.45))) * 0.85;
                float emblem = saturate(star + ring);

                // 布料经纬编织微纹理
                float weave = sin(uv.x * 700.0) * sin(uv.y * 440.0) * 0.025 + 1.0;
                float3 albedo = lerp(_BaseColor.rgb * weave, _EmblemColor.rgb, emblem);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0;
                surfaceData.smoothness = _Smoothness + emblem * 0.2;
                surfaceData.normalTS = float3(0, 0, 1);
                surfaceData.occlusion = 1;
                surfaceData.alpha = 1;
                surfaceData.specular = 0;
                surfaceData.clearCoatMask = 0;
                surfaceData.clearCoatSmoothness = 0;
                surfaceData.emission = float3(0, 0, 0);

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

        // ---------------- 阴影投射（同样做顶点位移，旗影随风摆动）----------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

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
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowOutput
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowOutput ShadowVert(ShadowAttributes input)
            {
                ShadowOutput output = (ShadowOutput)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 displacedOS = DisplaceOS(input.positionOS.xyz, input.uv);
                float3 positionWS = TransformObjectToWorld(displacedOS);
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

            half4 ShadowFrag(ShadowOutput input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        // ---------------- 深度预渲染（同样位移）----------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthOutput
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthOutput DepthVert(DepthAttributes input)
            {
                DepthOutput output = (DepthOutput)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 displacedOS = DisplaceOS(input.positionOS.xyz, input.uv);
                output.positionCS = TransformObjectToHClip(displacedOS);
                return output;
            }

            half4 DepthFrag(DepthOutput input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
