Shader "ShaderGallery/EnergyOrb"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("主体颜色", Color) = (0.1, 0.5, 1.0, 1)
        _EdgeColor ("边缘光颜色", Color) = (0.6, 0.95, 1.0, 1)
        _CoreColor ("核心辉光颜色", Color) = (0.45, 0.85, 1.0, 1)
        _Intensity ("整体亮度", Range(0, 8)) = 3.2
        _Alpha ("整体透明度", Range(0, 1)) = 1

        [Header(Wave)]
        _WaveHeight ("波动幅度", Range(0, 0.2)) = 0.014
        _WaveSpeed ("波动速度", Range(0, 10)) = 1.6
        _WaveFrequency ("波动频率", Range(0.5, 20)) = 5.5

        [Header(Flow)]
        _NoiseScale ("噪声缩放", Range(0.5, 40)) = 5
        _FlowSpeed1 ("流动速度A", Range(-5, 5)) = 0.32
        _FlowSpeed2 ("流动速度B", Range(-5, 5)) = -0.21
        _FlowStrength ("流动强度", Range(0, 1)) = 0.6

        [Header(Rim)]
        _FresnelPower ("菲涅尔指数", Range(0.5, 8)) = 2.0

        [Header(Pulse)]
        _PulseSpeed ("脉冲速度", Range(0, 10)) = 1.8
        _PulseAmount ("脉冲强度", Range(0, 1)) = 0.18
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

        // ---------- 内层：体积内芯（画朝向相机的近侧表面，叠加出中心亮核）----------
        Pass
        {
            Name "OrbInner"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragInner
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _EdgeColor; float4 _CoreColor;
                float _Intensity; float _Alpha;
                float _WaveHeight; float _WaveSpeed; float _WaveFrequency;
                float _NoiseScale; float _FlowSpeed1; float _FlowSpeed2; float _FlowStrength;
                float _FresnelPower;
                float _PulseSpeed; float _PulseAmount;
            CBUFFER_END

            #define TWO_PI 6.2831853

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p); float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float3 Displace(float3 posOS, float3 nrmOS)
            {
                float t = _Time.y * _WaveSpeed;
                float freq = _WaveFrequency;
                float wave = sin(posOS.y * freq + t) * cos(posOS.x * freq * 0.7 + t * 1.3);
                wave += sin(posOS.z * freq * 1.4 - t * 0.85) * 0.6;
                wave += sin((posOS.x + posOS.z) * freq * 0.5 + t * 0.6) * 0.4;
                return posOS + nrmOS * wave * _WaveHeight;
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                float3 posOS = Displace(input.positionOS.xyz, input.normalOS);
                VertexPositionInputs pi = GetVertexPositionInputs(posOS);
                VertexNormalInputs ni = GetVertexNormalInputs(input.normalOS);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = ni.normalWS;
                return o;
            }

            half4 fragInner(Varyings input) : SV_Target
            {
                float3 nrm = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(nrm, viewDir));

                float2 uv1 = input.positionWS.xy * _NoiseScale + _Time.y * _FlowSpeed1;
                float2 uv2 = input.positionWS.zy * _NoiseScale * 1.3 + _Time.y * _FlowSpeed2;
                float n = valueNoise(uv1) * valueNoise(uv2);
                float flow = lerp(1.0, n * 2.2, _FlowStrength);

                float pulse = 1.0 + sin(_Time.y * _PulseSpeed * TWO_PI) * _PulseAmount;
                float core = pow(facing, 1.8);

                float3 color = _CoreColor.rgb * core * 1.1 + _BaseColor.rgb * 0.55;
                color *= flow * pulse * _Intensity * 0.55;

                float alpha = saturate(0.3 + core * 0.7);
                return half4(color, alpha);
            }
            ENDHLSL
        }

        // ---------- 外层：远端表面，边缘光 ----------
        Pass
        {
            Name "OrbOuter"
            // URP 对同一 ShaderTagId 只绘制一次；第二个前向 Pass 须用 SRPDefaultUnlit 才会被执行
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragOuter
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _EdgeColor; float4 _CoreColor;
                float _Intensity; float _Alpha;
                float _WaveHeight; float _WaveSpeed; float _WaveFrequency;
                float _NoiseScale; float _FlowSpeed1; float _FlowSpeed2; float _FlowStrength;
                float _FresnelPower;
                float _PulseSpeed; float _PulseAmount;
            CBUFFER_END

            #define TWO_PI 6.2831853

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p); float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float3 Displace(float3 posOS, float3 nrmOS)
            {
                float t = _Time.y * _WaveSpeed;
                float freq = _WaveFrequency;
                float wave = sin(posOS.y * freq + t) * cos(posOS.x * freq * 0.7 + t * 1.3);
                wave += sin(posOS.z * freq * 1.4 - t * 0.85) * 0.6;
                wave += sin((posOS.x + posOS.z) * freq * 0.5 + t * 0.6) * 0.4;
                return posOS + nrmOS * wave * _WaveHeight;
            }

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                float3 posOS = Displace(input.positionOS.xyz, input.normalOS);
                VertexPositionInputs pi = GetVertexPositionInputs(posOS);
                VertexNormalInputs ni = GetVertexNormalInputs(input.normalOS);
                o.positionCS = pi.positionCS;
                o.positionWS = pi.positionWS;
                o.normalWS = ni.normalWS;
                return o;
            }

            half4 fragOuter(Varyings input) : SV_Target
            {
                float3 nrm = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                // 本 Pass 为 Cull Front（背面半球），法线背向相机 dot < 0；用 abs 取视线夹角余弦，
                // 才能让圆心处 fresnel≈0、轮廓边缘 fresnel=1，而不是整片恒为 1 把内芯盖成均匀色饼
                float ndv = abs(dot(nrm, viewDir));
                float fresnel = pow(1.0 - saturate(ndv), _FresnelPower);

                float2 uv1 = input.positionWS.xy * _NoiseScale + _Time.y * _FlowSpeed1;
                float2 uv2 = input.positionWS.zy * _NoiseScale * 1.15 - _Time.y * _FlowSpeed2;
                float n = valueNoise(uv1) * 0.6 + valueNoise(uv2) * 0.6;
                float flow = lerp(1.0, n * 1.3, _FlowStrength);

                float pulse = 1.0 + sin(_Time.y * _PulseSpeed * TWO_PI) * _PulseAmount;

                // 边缘光 + 表面流动，都乘整体亮度，配合 Bloom 出辉光
                float3 color = _EdgeColor.rgb * fresnel * 1.5;
                color += _BaseColor.rgb * flow * 0.35;
                color *= pulse * _Intensity * 0.22;

                float alpha = saturate(0.06 + fresnel * 0.94);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}



