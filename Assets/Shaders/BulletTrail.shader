Shader "ShaderGallery/BulletTrail"
{
    Properties
    {
        [Header(TrailColor)]
        _ColorHead ("头部亮核颜色", Color) = (1, 0.95, 0.8, 1)
        _ColorMid ("拖尾主色", Color) = (0.15, 0.75, 1, 1)
        _ColorTail ("尾端消散颜色", Color) = (0.3, 0.2, 1, 1)

        [Header(Shape)]
        _CoreWidth ("亮核相对宽度", Range(0.05, 1)) = 0.4
        _EdgeSoftness ("边缘羽化锐度", Range(0.5, 4)) = 1.6
        _TailFalloff ("尾部消散锐度", Range(0.5, 4)) = 1.6
        _InvertUV ("翻转UV头尾（0/1）", Range(0, 1)) = 0

        [Header(Flow)]
        _NoiseScale ("流光纹理密度", Range(1, 40)) = 14
        _FlowSpeed ("流光滚动速度", Range(-20, 20)) = 8
        _Intensity ("发光亮度", Range(0.2, 12)) = 2.6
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
            Name "BulletTrailForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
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

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorHead;
                float4 _ColorMid;
                float4 _ColorTail;
                float  _CoreWidth;
                float  _EdgeSoftness;
                float  _TailFalloff;
                float  _InvertUV;
                float  _NoiseScale;
                float  _FlowSpeed;
                float  _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // u: 0 = 尾端，1 = 弹头（若实测相反用 _InvertUV 翻转）
                float u = lerp(input.uv.x, 1.0 - input.uv.x, _InvertUV);
                float v = input.uv.y;
                float t = _Time.y;

                // 横向中心距离（0 在带中央，1 在带边缘）
                float across = abs(v - 0.5) * 2.0;
                float core = saturate(1.0 - across / max(_CoreWidth, 0.05));
                float body = pow(saturate(1.0 - across), _EdgeSoftness);

                // 沿长度方向的能量流光丝：滚动的高频条纹拉长成丝状
                float streakCoord = u * _NoiseScale + t * _FlowSpeed;
                float s1 = sin(streakCoord * 6.2831853 + v * 9.0) * 0.5 + 0.5;
                float s2 = sin(streakCoord * 11.3 - v * 17.0 + t * 3.0) * 0.5 + 0.5;
                float streak = pow(s1 * 0.6 + s2 * 0.4, 3.0);

                // 头到尾的消散曲线：头部最亮，尾端平滑归零
                float headFade = pow(saturate(u), _TailFalloff);

                float3 col = lerp(_ColorTail.rgb, _ColorMid.rgb, smoothstep(0.0, 0.55, u));
                col = lerp(col, _ColorHead.rgb, core * smoothstep(0.5, 0.95, u));

                float energy = (body * (0.55 + streak * 1.2) + pow(core, 2.0) * headFade * 1.4) * headFade;
                // 乘上 TrailRenderer 顶点色（colorGradient 可在组件上控制首尾颜色过渡）
                float3 finalCol = col * energy * _Intensity * input.color.rgb;
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
