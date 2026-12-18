// 털난 공 무대의 배경 판. 방 그림(_MainTex) 한 장을 읽어 밝기만 쓰고, 어두운 곳은 _DarkColor, 밝은 곳은 _LightColor로 옮긴다.
// 그림의 가는 선은 픽셀 처리 뒤에도 남게 둘레 여덟 곳의 가장 어두운 값을 골라 굵힌다(_LineSpread, 텍스처 칸 수).
// 깊이를 쓰지 않고 가장 먼저 그려, 공과 바닥 줄이 늘 이 위에 온다. BallBackdrop.cs가 판을 카메라 앞에 놓고 값을 넣는다.
// 그림을 휘게 하려면 이 셰이더에서 _MainTex를 읽는 UV(Sample의 uv)만 바꾸면 된다.
Shader "BeforeJam/HairyBall/Backdrop"
{
    Properties
    {
        _MainTex ("Room picture", 2D) = "black" {}
        _DarkColor ("Dark color (sRGB)", Color) = (0.063, 0.075, 0.145, 1)
        _LightColor ("Light color (sRGB)", Color) = (0.165, 0.2, 0.314, 1)
        // 밝은 곳이 _LightColor까지 가는 몫. 0이면 온통 _DarkColor(그림이 안 보인다), 1이면 흰 곳이 _LightColor.
        _Strength ("Strength", Range(0, 1)) = 1
        // 선을 굵히는 거리(텍스처 칸). 너무 느슨 0(가는 선이 픽셀 처리에서 끊긴다), 너무 빡빡 6(선이 띠가 되고 가구가 뭉개진다), 중간 3.
        _LineSpread ("Line spread (texels)", Range(0, 6)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }
        Cull Off
        ZWrite Off
        ZTest LEqual

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float4 _DarkColor;
                float4 _LightColor;
                float _Strength;
                float _LineSpread;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }

            float Sample(float2 uv)
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                return dot(c, half3(0.2126, 0.7152, 0.0722));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * _LineSpread;
                float lum = Sample(i.uv);
                lum = min(lum, Sample(i.uv + float2(d.x, 0)));
                lum = min(lum, Sample(i.uv + float2(-d.x, 0)));
                lum = min(lum, Sample(i.uv + float2(0, d.y)));
                lum = min(lum, Sample(i.uv + float2(0, -d.y)));
                lum = min(lum, Sample(i.uv + float2(d.x, d.y) * 0.7071));
                lum = min(lum, Sample(i.uv + float2(-d.x, d.y) * 0.7071));
                lum = min(lum, Sample(i.uv + float2(d.x, -d.y) * 0.7071));
                lum = min(lum, Sample(i.uv + float2(-d.x, -d.y) * 0.7071));
                half3 c = lerp(_DarkColor.rgb, _LightColor.rgb, saturate(lum * _Strength));
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
