Shader "ShaderGallery/ScreenRefraction"
{
    Properties
    {
        [Header(Refraction)]
        _IOR ("折射率 IOR", Range(1.0, 2.2)) = 1.45
        _RefractionStrength ("折射强度", Range(0, 4)) = 1.0
        _Thickness ("折射厚度（物体尺寸倍数）", Range(0, 2)) = 0.85
        _Dispersion ("色散强度", Range(0, 0.12)) = 0.025

        [Header(Frosted)]
        _Roughness ("磨砂程度", Range(0, 1)) = 0.18
        _BlurRadius ("磨砂半径（像素）", Range(0, 24)) = 10

        [Header(Absorption)]
        _Tint ("玻璃色调", Color) = (0.80, 0.92, 1.0, 1)
        _Absorption ("吸收强度", Range(0, 4)) = 0.5

        [Header(Reflection)]
        _ReflectionColor ("反射色调", Color) = (0.82, 0.92, 1.0, 1)
        _ReflectionStrength ("反射强度", Range(0, 2)) = 0.9
        _FresnelPower ("菲涅尔指数", Range(1, 8)) = 4.5
        _ScreenReflection ("屏幕空间反射", Range(0, 1)) = 0.35
        _EnvSkyColor ("环境天空色", Color) = (0.16, 0.20, 0.30, 1)
        _EnvGroundColor ("环境地面色", Color) = (0.04, 0.045, 0.06, 1)

        [Header(Specular)]
        _SpecularColor ("高光颜色", Color) = (1, 0.96, 0.9, 1)
        _SpecularIntensity ("高光强度", Range(0, 8)) = 1.6
        _SpecularSmoothness ("高光锐度", Range(1, 256)) = 90

        [Header(Edge)]
        _RimColor ("边缘光颜色", Color) = (0.60, 0.90, 1.0, 1)
        _RimIntensity ("边缘光强度", Range(0, 4)) = 0.5
        _RimPower ("边缘光宽度", Range(1, 8)) = 3.0

        [Header(Blend)]
        _Opacity ("整体不透明度", Range(0, 1)) = 1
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

        // 玻璃折射：透明物体在 URP 的不透明 Pass 之后渲染，
        // 因此可以直接采样 _CameraOpaqueTexture 获得"玻璃背后的画面"
        Pass
        {
            Name "ScreenRefraction"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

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
                float4 screenPos  : TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float  _IOR;
                float  _RefractionStrength;
                float  _Thickness;
                float  _Dispersion;
                float  _Roughness;
                float  _BlurRadius;
                float4 _Tint;
                float  _Absorption;
                float4 _ReflectionColor;
                float  _ReflectionStrength;
                float  _FresnelPower;
                float  _ScreenReflection;
                float4 _EnvSkyColor;
                float4 _EnvGroundColor;
                float4 _SpecularColor;
                float  _SpecularIntensity;
                float  _SpecularSmoothness;
                float4 _RimColor;
                float  _RimIntensity;
                float  _RimPower;
                float  _Opacity;
            CBUFFER_END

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
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            // 世界坐标 → 屏幕 UV。
            // 渲染到 RenderTexture 时投影矩阵会翻转 Y（_ProjectionParams.x < 0），
            // 这里与 ComputeScreenPos 使用相同的翻转规则，保证两者可以相减得到偏移量
            float2 WorldToScreenUV(float3 positionWS)
            {
                float4 cs = TransformWorldToHClip(positionWS);
                float2 ndc = cs.xy / max(cs.w, 1e-4);
                return float2(ndc.x * 0.5 + 0.5,
                              ndc.y * 0.5 * _ProjectionParams.x + 0.5);
            }

            // 总折射率全反射时 refract 返回 0，退化回入射方向
            float3 RefractSafe(float3 incident, float3 normal, float eta)
            {
                float3 dir = refract(incident, normal, eta);
                return dot(dir, dir) > 1e-6 ? dir : incident;
            }

            // 5 抽头十字模糊：给磨砂玻璃用
            float3 SampleBlurred(float2 uv, float2 stepUV)
            {
                float3 col = SampleSceneColor(uv) * 0.4;
                col += SampleSceneColor(uv + float2(stepUV.x, 0.0)) * 0.15;
                col += SampleSceneColor(uv - float2(stepUV.x, 0.0)) * 0.15;
                col += SampleSceneColor(uv + float2(0.0, stepUV.y)) * 0.15;
                col += SampleSceneColor(uv - float2(0.0, stepUV.y)) * 0.15;
                return col;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - input.positionWS);  // 表面 → 相机
                float3 I = -V;                                                 // 入射方向
                float NdotV = saturate(dot(N, V));

                // 物体世界尺寸：厚度按物体大小缩放，同一个材质放在不同大小的物体上也协调
                float objectSize = max(length(unity_ObjectToWorld._m00_m10_m20),
                                       max(length(unity_ObjectToWorld._m01_m11_m21),
                                           length(unity_ObjectToWorld._m02_m12_m22)));
                float thicknessWorld = max(_Thickness, 1e-4) * objectSize;
                float probeDist = thicknessWorld * _RefractionStrength;

                // ---- 折射：R/G/B 用略微不同的 IOR 模拟色散 ----
                float iorR = max(_IOR * (1.0 - _Dispersion), 1.0001);
                float iorG = max(_IOR, 1.0001);
                float iorB = max(_IOR * (1.0 + _Dispersion), 1.0001);

                float3 dirR = RefractSafe(I, N, 1.0 / iorR);
                float3 dirG = RefractSafe(I, N, 1.0 / iorG);
                float3 dirB = RefractSafe(I, N, 1.0 / iorB);

                float2 uvR = WorldToScreenUV(input.positionWS + dirR * probeDist);
                float2 uvG = WorldToScreenUV(input.positionWS + dirG * probeDist);
                float2 uvB = WorldToScreenUV(input.positionWS + dirB * probeDist);

                // 磨砂：按像素半径做通道内模糊
                float2 blurStep = _CameraOpaqueTexture_TexelSize.xy * (_BlurRadius * _Roughness);
                float blurMix = saturate(_Roughness * 2.0);
                float3 sharpTint;
                sharpTint.r = SampleSceneColor(uvR).r;
                sharpTint.g = SampleSceneColor(uvG).g;
                sharpTint.b = SampleSceneColor(uvB).b;

                float3 refracted = sharpTint;
                if (blurStep.x > 0.0 || blurStep.y > 0.0)
                {
                    float3 blurred;
                    blurred.r = SampleBlurred(uvR, blurStep).r;
                    blurred.g = SampleBlurred(uvG, blurStep).g;
                    blurred.b = SampleBlurred(uvB, blurStep).b;
                    refracted = lerp(sharpTint, blurred, blurMix);
                }

                // ---- 吸收：Beer-Lambert，路径越长颜色越深 ----
                float path = thicknessWorld * (0.55 + 0.75 * NdotV);
                float3 sigma = (1.0 - saturate(_Tint.rgb)) * _Absorption;
                float3 transmittance = exp(-sigma * path);

                // ---- 反射：程序化环境 + 屏幕空间反射 ----
                float3 R = reflect(I, N);
                float3 env = lerp(_EnvGroundColor.rgb, _EnvSkyColor.rgb, saturate(R.y * 0.5 + 0.5));
                float2 reflUV = WorldToScreenUV(input.positionWS + R * (thicknessWorld * 1.5));
                float3 screenRefl = SampleSceneColor(reflUV);
                float3 reflectionColor = (env + screenRefl * _ScreenReflection) * _ReflectionColor.rgb;

                // Schlick 菲涅尔：F0 = 0.04
                float fresnel = 0.04 + 0.96 * pow(1.0 - NdotV, _FresnelPower);
                float reflWeight = saturate(fresnel * _ReflectionStrength);

                float3 color = lerp(refracted * transmittance, reflectionColor, reflWeight);

                // ---- 主光高光 ----
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), _SpecularSmoothness) * _SpecularIntensity;
                color += mainLight.color * mainLight.shadowAttenuation * _SpecularColor.rgb * spec;

                // ---- 边缘光：让玻璃轮廓更清晰 ----
                float rim = pow(1.0 - NdotV, _RimPower);
                color += _RimColor.rgb * (_RimIntensity * rim);

                color = MixFog(color, input.fogCoord);
                return half4(color, _Opacity);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
