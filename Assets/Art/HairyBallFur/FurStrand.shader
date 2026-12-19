// 털난 공의 털 가닥(털결 다발 층과 솟는 털 층). HairRenderer가 정점에 넣은 값을 읽는다:
// UV0의 x = 띠를 어둡게 미는 값(털이 뾰족하게 솟는 지점 둘레 털만 0보다 크다. UV0이 없는 메시는 0),
// 법선 = 뿌리의 구 법선(다발 하나가 같은 빛 띠를 받는다), 색 r = 뿌리 0 ~ 끝 1, g = 가닥마다 다른 0~1 값, b = 1이면 솟는 털.
// 빛은 화면 왼쪽 위에서 온다고 두고 털 팔레트 여섯 색(#FFE09B #FFBC72 #F28B53 #D85D45 #A13F50 #653149) 중에서 띠를 고른다.
// 끝으로 갈수록 한 띠쯤 밝고, 가닥마다 띠가 조금 달라 다발 안에서 가닥이 갈려 보인다. 솟는 털도 둘레 털과 같은 셈으로 색을 받는다(따로 어두운 색이 없다).
// 값 에셋이 털 색을 넘기면(HairyBallLook.Apply) 여섯 색 대신 그 아홉 색을 쓰고, 두 색 나눔이 켜져 있으면 뿌리가 공 로컬의 아래쪽인 가닥을 어두운 쪽 색으로 칠한다.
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
        // 이제 쓰지 않는다(솟는 털은 둘레 털과 같은 띠 색을 받는다). 재질 파일에 값이 남아 있어 칸만 둔다.
        _SpikeColor ("Spike color (unused)", Color) = (0.188, 0.122, 0.196, 1)
        // 두 색 나눔에서 이 조각이 받는 쪽. 0 나눔을 따른다(공의 털), 1 늘 밝은 쪽(꼬리의 털 올), -1 늘 어두운 쪽. BallCatParts가 조각마다 넣는다.
        _Tone ("Tone side", Range(-1, 2)) = 0
        // 꼬리 빛(TailGlow가 다 모인 꼬리의 털 올에만 조각마다 넣는다). 재질 파일에서는 늘 꺼져 있다. 색은 sRGB 값(0~1)이다.
        [HideInInspector] _GlowOn ("Tail glow on", Float) = 0
        [HideInInspector] _GlowRim ("Tail glow rim", Range(0, 1)) = 0
        [HideInInspector] _GlowLight ("Tail glow light", Vector) = (1, 0.878, 0.608, 0)
        [HideInInspector] _GlowMid ("Tail glow mid", Vector) = (1, 0.737, 0.447, 0)
        [HideInInspector] _GlowDeep ("Tail glow deep", Vector) = (0.91, 0.49, 0.55, 0)
        [HideInInspector] _GlowRimColor ("Tail glow rim color", Vector) = (1, 0.96, 0.84, 0)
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
            float _Tone;
            float _GlowOn;
            float _GlowRim;
            float4 _GlowLight;
            float4 _GlowMid;
            float4 _GlowDeep;
            float4 _GlowRimColor;
        CBUFFER_END

        // 꼬리 빛: FurBody.shader의 같은 셈. 띠를 따뜻한 분홍빛 금색 세 색으로, 테두리 몫이 1 - _GlowRim을 넘는 자리는 테두리 색으로 칠한다(sRGB).
        half3 TailGlowColor(int band, float rim)
        {
            half3 c = band <= 1 ? _GlowLight.rgb : band <= 3 ? _GlowMid.rgb : _GlowDeep.rgb;
            if (rim > 1.0 - _GlowRim) c = _GlowRimColor.rgb;
            return c;
        }

        // 값 에셋이 넘기는 털 색과 두 색 나눔(HairyBallLook.Apply가 전역 값으로 넣는다. FurBody.shader에 같은 셈이 있다).
        // _HairyFurRampOn 1이면 아래 여섯 색 대신 _HairyFurRamp 아홉 색(sRGB, 밝은 쪽부터)을 쓴다.
        // _HairySplit: x 나눔 켬, y 나눔 높이(공 로컬 y), z 경계가 울퉁불퉁한 정도, w 울퉁불퉁한 덩어리 수. 경계 아래쪽은 띠를 _HairySplitBands만큼 어두운 쪽으로 민다.
        float4 _HairyFurRamp[9];
        float _HairyFurRampOn;
        float4 _HairySplit;
        float _HairySplitBands;
        float4 _HairyEarInner;

        float HairyHash(float3 p)
        {
            p = frac(p * 0.1031);
            p += dot(p, p.yzx + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        // 공에 붙은 부드러운 잡음 0~1. 나눔의 경계를 털 뭉치처럼 울퉁불퉁하게 한다.
        float HairyNoise(float3 p)
        {
            float3 c = floor(p);
            float3 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float x00 = lerp(HairyHash(c), HairyHash(c + float3(1, 0, 0)), f.x);
            float x10 = lerp(HairyHash(c + float3(0, 1, 0)), HairyHash(c + float3(1, 1, 0)), f.x);
            float x01 = lerp(HairyHash(c + float3(0, 0, 1)), HairyHash(c + float3(1, 0, 1)), f.x);
            float x11 = lerp(HairyHash(c + float3(0, 1, 1)), HairyHash(c + float3(1, 1, 1)), f.x);
            return lerp(lerp(x00, x10, f.y), lerp(x01, x11, f.y), f.z);
        }

        // 넘겨받은 털 색에서 띠 band의 색(sRGB). dirOS는 공 로컬에서 그 가닥 뿌리의 방향, tone은 _Tone이다.
        half3 HairyRamp(int band, float3 dirOS, float tone)
        {
            if (tone > 1.5) return _HairyEarInner.rgb;
            int shift = 0;
            if (tone < -0.5)
            {
                shift = (int)(_HairySplitBands + 0.5) + 2;
            }
            else if (tone < 0.5 && _HairySplit.x > 0.5)
            {
                float3 n = normalize(dirOS);
                float bump = (HairyNoise(n * _HairySplit.w + 11.0) - 0.5) * 2.0 * _HairySplit.z;
                if (n.y + bump < _HairySplit.y) shift = (int)(_HairySplitBands + 0.5);
            }
            return _HairyFurRamp[clamp(band + shift, 0, 8)].rgb;
        }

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
            float3 rootOS : TEXCOORD3;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.data = v.color;
            o.darken = v.uv.x;
            o.rootOS = v.normalOS;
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
            // 솟는 털(색 b = 1)도 둘레 털과 같은 셈으로 띠를 고른다. 따로 어두운 색을 주지 않아 털 가운데 어두운 덩어리가 생기지 않고,
            // 솟는 곳은 올의 꼴(둘레 털보다 길고 한쪽으로 기운 올)로만 읽힌다.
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
                // 다 모인 꼬리의 털 올(TailGlow): 같은 띠를 꼬리 빛 색에서 고른다. 테두리 몫은 화면에서 본 옆 끝과 올의 끝 쪽(색 r) 중 큰 쪽이라
                // _GlowRim이 맥박처럼 커졌다 줄면 꼬리 둘레의 올 끝부터 밝은 테두리 색이 번졌다 걷힌다.
                if (_GlowOn > 0.5)
                {
                    float3 nV = normalize(mul((float3x3)UNITY_MATRIX_V, normalize(i.normalWS)));
                    c = TailGlowColor(band, max(1.0 - saturate(abs(nV.z)), i.data.r * 0.85));
                }
                // 값 에셋이 털 색을 넘겼으면 같은 띠를 그 색에서 고른다(띠의 셈은 그대로라 밝은 획과 어두운 바탕의 단계 차이가 같은 꼴로 남는다).
                else if (_HairyFurRampOn > 0.5) c = HairyRamp(band, i.rootOS, _Tone);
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
