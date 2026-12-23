Shader "ShaderGallery/DecalMagicCircle"
{
    Properties
    {
        [Header(HaloRing)]
        _Radius ("光环中心半径（UV）", Range(0.3, 1.05)) = 0.88
        _RingWidth ("光环宽度", Range(0.004, 0.12)) = 0.018
        _OuterRingRatio ("外环间距比例", Range(1.02, 1.25)) = 1.06
        _GlowSoftness ("柔光扩散宽度", Range(0.01, 0.2)) = 0.05

        [Header(Pulse)]
        _PulseSpeed ("呼吸脉冲速度", Range(0, 10)) = 2.0
        _PulseAmount ("脉冲幅度", Range(0, 1)) = 0.25
        _SpinSpeed ("符文旋转速度", Range(-5, 5)) = 0.6

        [Header(Color)]
        _BaseColor ("光环颜色", Color) = (0.25, 0.85, 1, 1)
        _Intensity ("光环亮度", Range(0.2, 10)) = 2.4
        _Opacity ("整体不透明度", Range(0, 1)) = 0.9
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
            Name "DecalMagicCircleHalo"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float  _Radius;
                float  _RingWidth;
                float  _OuterRingRatio;
                float  _GlowSoftness;
                float  _PulseSpeed;
                float  _PulseAmount;
                float  _SpinSpeed;
                float  _Intensity;
                float  _Opacity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = (input.uv - 0.5) * 2.0;
                float r = length(p);
                float t = _Time.y;

                // 双细环 + 宽柔光晕，铺在 Decal 法阵周围提供地面能量底盘
                float rOuter = min(_Radius * _OuterRingRatio, 0.98);
                float d1 = abs(r - _Radius);
                float d2 = abs(r - rOuter);
                float w = max(_RingWidth * 0.35, 0.002);

                float ring1 = 1.0 - smoothstep(w * 0.5, w * 1.6, d1);
                float ring2 = 1.0 - smoothstep(w * 0.4, w * 1.4, d2);
                float glow = exp(-min(d1, d2) / max(_GlowSoftness, 0.005)) * 0.35;

                // 内圈刻度虚线环
                float angle = atan2(p.y, p.x);
                float ticks = step(0.5, frac(angle / 6.2831853 * 36.0 + t * _SpinSpeed));
                float rTick = _Radius * 0.93;
                float tickBand = (1.0 - smoothstep(w, w * 2.2, abs(r - rTick))) * ticks * 0.65;

                float pulse = 1.0 + sin(t * _PulseSpeed) * _PulseAmount;
                float mask = (ring1 + ring2 * 0.85 + glow + tickBand) * pulse;
                float edgeFade = 1.0 - smoothstep(0.94, 1.0, r);
                float a = _Opacity;

                float3 col = _BaseColor.rgb * mask * _Intensity * a * edgeFade;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
