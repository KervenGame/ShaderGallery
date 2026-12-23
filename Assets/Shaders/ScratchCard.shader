Shader "ShaderGallery/ScratchCard"
{
    Properties
    {
        [Header(Mask)]
        _MaskTex ("涂层遮罩（A=涂层保留，脚本擦除）", 2D) = "white" {}
        _BrushSize ("刮刀半径（UV比例，脚本读取）", Range(0.02, 0.18)) = 0.06

        [Header(Foil)]
        _FoilColor ("金属涂层亮色", Color) = (0.86, 0.87, 0.92, 1)
        _FoilDarkColor ("涂层暗纹颜色", Color) = (0.52, 0.54, 0.62, 1)
        _FoilPatternScale ("涂层暗纹密度", Range(4, 90)) = 28
        _FoilShine ("金属反光强度", Range(0, 2)) = 0.85

        [Header(Edge)]
        _EdgeHighlight ("刮痕边缘亮度", Range(0, 5)) = 1.5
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
            Name "ScratchCardForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);
            float4 _MaskTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float4 _MaskTex_ST;
                float4 _FoilColor;
                float4 _FoilDarkColor;
                float  _BrushSize;
                float  _FoilPatternScale;
                float  _FoilShine;
                float  _EdgeHighlight;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _MaskTex);
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 texel = _MaskTex_TexelSize.xy;

                float m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv).a;
                float ml = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv - float2(texel.x * 2.0, 0)).a;
                float mr = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2(texel.x * 2.0, 0)).a;
                float md = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv - float2(0, texel.y * 2.0)).a;
                float mu = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv + float2(0, texel.y * 2.0)).a;

                if (m <= 0.002)
                {
                    return half4(0, 0, 0, 0);
                }

                // 涂层四周渐变遮罩，让刮痕边界有一圈银色金属剥落的亮边
                float minNeighbor = min(min(ml, mr), min(md, mu));
                float edge = saturate((m - minNeighbor) * 3.0);

                // 防伪菱形扭索纹 + 拉丝金属高光
                float2 p = uv * _FoilPatternScale;
                float guilloche = sin((p.x + p.y) * 3.14159) * sin((p.x - p.y) * 3.14159) * 0.5 + 0.5;
                float brush = sin(uv.x * 900.0 + sin(uv.y * 37.0) * 2.0) * 0.5 + 0.5;
                float diagonal = saturate(0.5 + (uv.x * 0.7 + uv.y * 0.6 - 0.6) * 1.4);

                float3 foil = lerp(_FoilDarkColor.rgb, _FoilColor.rgb, guilloche * 0.28 + brush * 0.1 + diagonal * 0.62);
                // 刮刮乐标志性的全息幻彩金属光泽
                float3 holo = cos(float3(0.0, 2.09, 4.18) + uv.x * 24.0 - uv.y * 15.0) * 0.5 + 0.5;
                foil += (holo - 0.5) * 0.22;
                float shineBand = exp(-pow((uv.x + uv.y * 0.5 - (frac(_Time.y * 0.25) * 2.0 - 0.5)) * 7.0, 2.0));
                foil += foil * shineBand * _FoilShine;

                // 边缘亮边叠加在涂层颜色上（高光处 HDR 触发 Bloom）
                float3 col = foil + _FoilColor.rgb * edge * _EdgeHighlight;
                float alpha = m * input.color.a;

                return half4(col * input.color.rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
