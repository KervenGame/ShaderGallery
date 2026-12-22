Shader "ShaderGallery/ToonCel"
{
    Properties
    {
        [Header(Toon Base)]
        _BaseColor ("亮部颜色", Color) = (1.0, 0.62, 0.36, 1)
        _ShadowColor ("暗部颜色", Color) = (0.32, 0.16, 0.36, 1)
        _RampSteps ("色阶数量", Range(1, 6)) = 2
        _RampBlend ("色阶混合", Range(0, 1)) = 1
        _ShadowStrength ("阴影接收强度", Range(0, 1)) = 0.85
        _AmbientStrength ("环境光强度", Range(0, 4)) = 1.0

        [Header(Specular)]
        _SpecColor ("高光颜色", Color) = (1, 1, 1, 1)
        _SpecPower ("高光锐度", Range(4, 512)) = 96
        _SpecSize ("高光大小", Range(0, 1)) = 0.5
        _SpecIntensity ("高光强度", Range(0, 4)) = 1

        [Header(Rim)]
        _RimColor ("边缘光颜色", Color) = (0.55, 0.90, 1.0, 1)
        _RimPower ("边缘光宽度", Range(1, 8)) = 3
        _RimIntensity ("边缘光强度", Range(0, 4)) = 0.7

        [Header(Outline)]
        _OutlineColor ("描边颜色", Color) = (0.05, 0.04, 0.09, 1)
        _OutlineWidth ("描边宽度（像素）", Range(0, 12)) = 2.6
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

        // ------------------------------------------------------------------
        // 描边 Pass：反向外扩（inverted hull）
        // Cull Front 只画背面，沿法线把顶点在屏幕空间外扩 _OutlineWidth 个像素
        // ------------------------------------------------------------------
        Pass
        {
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _ShadowColor;
                float  _RampSteps;
                float  _RampBlend;
                float  _ShadowStrength;
                float  _AmbientStrength;
                float4 _SpecColor;
                float  _SpecPower;
                float  _SpecSize;
                float  _SpecIntensity;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float4 _OutlineColor;
                float  _OutlineWidth;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);

                // 法线转到视图空间，再用投影矩阵得到屏幕方向的法线
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 normalVS = TransformWorldToViewDir(normalWS, true);
                float4 clipNormal = mul(UNITY_MATRIX_P, float4(normalVS, 0.0));

                // 屏幕空间外扩：2 / 分辨率 是"每像素"对应的 NDC 长度，乘 w 抵消透视除法
                float2 dir = clipNormal.xy;
                float len = max(length(dir), 1e-5);
                float2 ndcPerPixel = 2.0 / _ScreenParams.xy;
                positionCS.xy += (dir / len) * ndcPerPixel * _OutlineWidth * positionCS.w;

                output.positionCS = positionCS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // 卡渲 Pass：N·L 量化成色阶，叠加硬边高光与边缘光
        // ------------------------------------------------------------------
        Pass
        {
            Name "ToonCelForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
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
                float4 _BaseColor;
                float4 _ShadowColor;
                float  _RampSteps;
                float  _RampBlend;
                float  _ShadowStrength;
                float  _AmbientStrength;
                float4 _SpecColor;
                float  _SpecPower;
                float  _SpecSize;
                float  _SpecIntensity;
                float4 _RimColor;
                float  _RimPower;
                float  _RimIntensity;
                float4 _OutlineColor;
                float  _OutlineWidth;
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
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 L = normalize(mainLight.direction);

                // ---- 色阶：N·L 量化，阴影强度参与调制 ----
                float shadow = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
                float ndl = saturate(dot(N, L)) * shadow;
                float steps = max(_RampSteps, 1.0);

                // 每个阈值做一次 smoothstep，宽度取 fwidth 保证不同距离下色阶边缘都不锯齿
                float aa = max(fwidth(ndl) * 0.75, 0.002);
                float stepped = 0.0;
                [unroll]
                for (int i = 1; i < 6; i++)
                {
                    if (i >= (int)steps)
                    {
                        break;
                    }
                    float thr = (float)i / steps;
                    stepped += smoothstep(thr - aa, thr + aa, ndl);
                }
                stepped /= max(steps - 1.0, 1.0);
                stepped = steps <= 1.0 ? 1.0 : stepped;

                float ramp = lerp(ndl, saturate(stepped), _RampBlend);

                float3 albedo = lerp(_ShadowColor.rgb, _BaseColor.rgb, ramp);

                // 主光颜色 + 环境光（SH）共同照亮
                float3 lightTint = mainLight.color * 0.85 + 0.15;
                float3 ambient = SampleSH(N) * _AmbientStrength;
                float3 color = albedo * (lightTint + ambient);

                // ---- 硬边高光：Blinn-Phong 量化成光斑 ----
                float3 H = normalize(L + V);
                float specBase = pow(saturate(dot(N, H)), _SpecPower);
                float cutoff = lerp(0.95, 0.05, saturate(_SpecSize));
                float spec = smoothstep(cutoff - 0.02, cutoff + 0.02, specBase);
                color += _SpecColor.rgb * mainLight.color * (spec * _SpecIntensity * shadow);

                // ---- 边缘光：菲涅尔量化出一圈硬边 ----
                float rim = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float rimMask = smoothstep(0.55, 0.68, rim);
                color += _RimColor.rgb * (rimMask * _RimIntensity);

                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}


