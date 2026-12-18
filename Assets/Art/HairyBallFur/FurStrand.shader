// 털난 공의 털 가닥(털결 다발 층과 솟는 털 층). HairRenderer가 정점에 넣은 값을 읽는다:
// UV0의 x = 띠를 어둡게 미는 값(털이 뾰족하게 솟는 지점 둘레 털만 0보다 크다. UV0이 없는 메시는 0),
// 법선 = 뿌리의 구 법선(다발 하나가 같은 빛 띠를 받는다), 색 r = 뿌리 0 ~ 끝 1, g = 가닥마다 다른 0~1 값, b = 1이면 솟는 털.
// 빛은 화면 왼쪽 위에서 온다고 두고 털 팔레트 여섯 색(#FFE09B #FFBC72 #F28B53 #D85D45 #A13F50 #653149) 중에서 띠를 고른다.
// 끝으로 갈수록 한 띠쯤 밝고, 가닥마다 띠가 조금 달라 다발 안에서 가닥이 갈려 보인다. 솟는 털은 뿌리 653149, 가운데 A13F50, 끝 D85D45로 뿌리에서 끝으로 밝아진다.
Shader "BeforeJam/HairyBall/FurStrand"
{
    Properties
    {
        // 털 띠를 미는 값(+ 어둡게). 너무 느슨 -0.15(공 절반이 노랑), 너무 빡빡 0.3(공이 적갈과 자주뿐), 중간 0.07.
        _BandShift ("Band shift", Range(-0.5, 0.5)) = 0.07
        // 가닥마다 띠를 흔드는 몫. 너무 느슨 0(다발이 한 덩어리 색), 너무 빡빡 0.6(색이 얼룩덜룩), 중간 0.25.
        _Jitter ("Per strand jitter", Range(0, 1)) = 0.25
        // 끝을 밝히는 몫. 너무 느슨 0(다발 끝이 몸에 묻힌다), 너무 빡빡 0.5(끝마다 노란 점), 중간 0.18.
        _TipLight ("Tip light", Range(0, 1)) = 0.18
        // 가장 어두운 띠 안에서 한 띠 밝은 색으로 돌리는 획의 몫(띠 어귀 기준, 가장 깊은 곳은 그 절반).
        // 너무 느슨 0(어두운 쪽이 한 색 면), 너무 빡빡 0.8(어두운 띠가 사라진다), 중간 0.45.
        _DarkMix ("Darkest band mix", Range(0, 1)) = 0.45
        // 이제 쓰지 않는다(솟는 털은 털 팔레트에서 뿌리에서 끝으로 밝아진다). 재질 파일에 값이 남아 있어 칸만 둔다.
        _SpikeColor ("Spike color (unused)", Color) = (0.188, 0.122, 0.196, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _BandShift;
            float _Jitter;
            float _TipLight;
            float _DarkMix;
            float4 _SpikeColor;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float4 data : TEXCOORD1;
            float darken : TEXCOORD2;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.data = v.color;
            o.darken = v.uv.x;
            return o;
        }

        half3 FurPalette(int i)
        {
            half3 c = i <= 0 ? half3(1.000, 0.878, 0.608)
                : i == 1 ? half3(1.000, 0.737, 0.447)
                : i == 2 ? half3(0.949, 0.545, 0.325)
                : i == 3 ? half3(0.847, 0.365, 0.271)
                : i == 4 ? half3(0.631, 0.247, 0.314)
                : half3(0.396, 0.192, 0.286);
            return c;
        }

        float FurShade(float3 normalWS)
        {
            float3 nV = normalize(mul((float3x3)UNITY_MATRIX_V, normalWS));
            float3 l = normalize(float3(-0.55, 0.62, 0.56));
            return 1.0 - saturate(dot(nV, l) * 0.5 + 0.5);
        }

        half4 FragColor(Varyings i) : SV_Target
        {
            half3 c;
            if (i.data.b > 0.5)
            {
                // 솟는 털: 뿌리는 가장 어두운 털색(653149), 가운데는 그림자색(A13F50), 끝은 중간 밝기 주황(D85D45). 한 가지 색 도장이 되지 않는다.
                c = FurPalette(i.data.r < 0.4 ? 5 : i.data.r < 0.8 ? 4 : 3);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
            }
            else
            {
                float raw = (FurShade(normalize(i.normalWS)) - 0.05 + _BandShift + i.darken) * 1.35
                    + (i.data.g - 0.5) * _Jitter - i.data.r * _TipLight;
                int band = min(5, (int)floor(saturate(raw) * 6.0));
                // 가장 어두운 띠는 그 아래 띠가 없어 한 색 면으로 뭉친다. 그래서 그 안에서도 획마다 고정된 값으로
                // 일부 획을 한 띠 밝은 색(#A13F50)으로 돌려 두 색 점이 섞이게 한다. 깊이 들어갈수록 밝은 획이 준다.
                if (band == 5)
                {
                    float deep = saturate((raw - 0.8333) / 0.45);
                    float pick = frac(i.data.g * 7.13 + 0.37);
                    if (pick < lerp(_DarkMix, _DarkMix * 0.5, deep)) band = 4;
                }
                c = FurPalette(band);
                // 팔레트는 sRGB 값이다. 재질의 Color 칸(_SpikeColor)은 Unity가 이미 선형으로 바꿔 넘기니 팔레트만 바꾼다.
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
            }
            return half4(c, 1.0);
        }

        half FragDepth(Varyings i) : SV_Target
        {
            return 0;
        }

        half4 FragDepthNormals(Varyings i) : SV_Target
        {
            return half4(normalize(i.normalWS), 0.0);
        }
        ENDHLSL

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragColor
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepthNormals
            ENDHLSL
        }
    }
}
