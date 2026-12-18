Shader "ShaderGallery/Hologram"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("主体颜色", Color) = (0.15, 0.75, 1, 1)
        _FresnelColor ("边缘光颜色", Color) = (0.45, 0.95, 1, 1)
        _FresnelPower ("菲涅尔指数", Range(0.5, 8)) = 3.0
        _Alpha ("整体透明度", Range(0, 1)) = 0.8

        [Header(Scanline)]
        _ScanDensity ("扫描线密度", Range(1, 120)) = 30
        _ScanSpeed ("扫描线速度", Range(-20, 20)) = 3
        _ScanIntensity ("扫描线强度", Range(0, 4)) = 1.2

        [Header(Noise)]
        _NoiseScale ("噪声缩放", Range(0.1, 40)) = 8
        _NoiseSpeed ("噪声流动速度", Range(-5, 5)) = 0.6
        _NoiseAmount ("噪声影响强度", Range(0, 1)) = 0.35

        [Header(Flicker)]
        _FlickerSpeed ("闪烁频率", Range(0, 20)) = 6
        _FlickerAmount ("闪烁强度", Range(0, 1)) = 0.15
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

        Pass
        {
            Name "HologramForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _FresnelColor;
                float  _FresnelPower;
                float  _Alpha;
                float  _ScanDensity;
                float  _ScanSpeed;
                float  _ScanIntensity;
                float  _NoiseScale;
                float  _NoiseSpeed;
                float  _NoiseAmount;
                float  _FlickerSpeed;
                float  _FlickerAmount;
            CBUFFER_END

            #define TWO_PI 6.2831853

            // 基于哈希的二维值噪声，用于制造全息投影的抖动与不均匀感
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
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = input.uv;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 1. 菲涅尔边缘光：视角越倾斜越亮，形成轮廓
                float fresnel = pow(saturate(1.0 - saturate(dot(normalWS, viewDirWS))), _FresnelPower);

                // 2. 扫描线：沿世界 Y 轴随时间的细亮条
                float scanPhase = input.positionWS.y * _ScanDensity - _Time.y * _ScanSpeed;
                float scanRaw = sin(scanPhase * TWO_PI) * 0.5 + 0.5;
                float scan = pow(scanRaw, 10.0);

                // 3. 噪声：流动的不均匀干扰
                float2 noiseUV = input.positionWS.xz * _NoiseScale + _Time.y * _NoiseSpeed * float2(0.7, 0.3);
                float noise = valueNoise(noiseUV);

                // 4. 闪烁：低频抖动，模拟信号不稳定
                float flickerWave = sin(_Time.y * _FlickerSpeed * TWO_PI * 1.7) * 0.5 + 0.5;
                float flicker = 1.0 - _FlickerAmount * flickerWave;

                // 主体颜色：基础色 + 边缘光叠加
                float3 color = _BaseColor.rgb * (0.35 + fresnel * 0.85);
                color += _FresnelColor.rgb * fresnel * 1.8;
                color += _FresnelColor.rgb * scan * _ScanIntensity;

                // 噪声对亮度做轻微扰动，避免过于干净
                color *= lerp(1.0, 0.7 + noise * 0.6, _NoiseAmount);
                color *= flicker;

                float alpha = saturate((0.3 + fresnel * 0.7) * _Alpha) * flicker;

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}


