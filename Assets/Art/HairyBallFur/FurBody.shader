// 털난 공 몸(바탕 털 층). 빛을 화면 왼쪽 위에서 오는 것으로 두고 몸을 털과 같은 여섯 띠
// (#FFE09B #FFBC72 #F28B53 #D85D45 #A13F50 #653149)로 칠한다. 띠 경계는 매끈하게 긋지 않고, 공에 붙은 작은 칸마다
// 고정된 해시 값으로 띠를 한 단계쯤 흩어 두 색의 점이 섞여 찍힌 점묘로 넘어가게 한다. 칸은 공의 로컬 자리 기준이라 공이 돌면 같이 돈다.
// 텍스처 없이 셰이더로만 그린다(URP 17, Shader Graph 없음). 굵은 외곽선은 두지 않는다. 경계는 위에 얹힌 획의 끝이 만든다.
// 값 에셋이 털 색을 넘기면(HairyBallLook.Apply) 여섯 색 대신 그 아홉 색을 쓰고, 두 색 나눔이 켜져 있으면 공 로컬의 아래쪽을 어두운 쪽 색으로 칠한다.
Shader "BeforeJam/HairyBall/FurBody"
{
    Properties
    {
        // 몸 띠를 털보다 몇 몫 어둡게 미는 값. 획 사이로 보이는 몸이 털보다 조금 어두워 깊이가 생긴다.
        // 너무 느슨 0(몸과 털이 같은 색이라 획이 묻힌다), 너무 빡빡 0.45(몸이 자주색 구멍처럼 보인다), 중간 0.18.
        _BandShift ("Band shift", Range(-0.5, 0.5)) = 0.18
        // 단위 구에서 한 축의 점 칸 수. 너무 느슨 15(점이 굵은 얼룩), 너무 빡빡 90(격자 한 칸보다 작아 뭉개진다), 중간 44(가로 240칸 격자의 한 칸).
        _DotScale ("Dot cells per unit", Range(8, 120)) = 44
        // 점마다 띠를 흩는 몫. 너무 느슨 0(띠 경계가 매끈한 줄), 너무 빡빡 0.8(온몸이 얼룩덜룩), 중간 0.4(띠 한 단계쯤).
        _Dither ("Band dither", Range(0, 1)) = 0.4
        // 가장 어두운 띠 안에서 한 띠 밝은 색으로 돌리는 칸의 몫(띠 어귀 기준, 가장 깊은 곳은 그 절반).
        // 너무 느슨 0(어두운 쪽이 한 색 면), 너무 빡빡 0.8(어두운 띠가 사라진다), 중간 0.4.
        _DarkMix ("Darkest band mix", Range(0, 1)) = 0.4
        // 두 색 나눔에서 이 조각이 받는 쪽. 0 나눔을 따른다(몸), 1 늘 밝은 쪽(꼬리), -1 늘 어두운 쪽(귀 겉), 2 귀 안쪽 색 한 가지. BallCatParts가 조각마다 넣는다.
        _Tone ("Tone side", Range(-1, 2)) = 0
        // 꼬리 빛(TailGlow가 다 모인 꼬리에만 조각마다 넣는다). 재질 파일에서는 늘 꺼져 있다. 색은 sRGB 값(0~1)이다.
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

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _BandShift;
            float _DotScale;
            float _Dither;
            float _DarkMix;
            float _Tone;
            float _GlowOn;
            float _GlowRim;
            float4 _GlowLight;
            float4 _GlowMid;
            float4 _GlowDeep;
            float4 _GlowRimColor;
        CBUFFER_END

        // 꼬리 빛: 띠 band(0 밝은 쪽 ~ 5)를 따뜻한 분홍빛 금색 세 색으로 칠하고, 테두리 몫 rim(0 정면 ~ 1 옆 끝)이 1 - _GlowRim을 넘는 자리는
        // 테두리 색으로 칠한다. 섞지 않고 네 색 가운데 하나를 고른다: 화면 팔레트에 이 네 색이 '그 색에 아주 가까운 칸만' 칸으로 들어 있어
        // (BallFaceLayer.Apply) 픽셀화 뒤에도 보라 털 색으로 돌아가지 않는다. 돌려주는 값은 sRGB다.
        half3 TailGlowColor(int band, float rim)
        {
            half3 c = band <= 1 ? _GlowLight.rgb : band <= 3 ? _GlowMid.rgb : _GlowDeep.rgb;
            if (rim > 1.0 - _GlowRim) c = _GlowRimColor.rgb;
            return c;
        }

        // 값 에셋이 넘기는 털 색과 두 색 나눔(HairyBallLook.Apply가 전역 값으로 넣는다. FurStrand.shader에 같은 셈이 있다).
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

        // 넘겨받은 털 색에서 띠 band의 색(sRGB). dirOS는 공 로컬에서 그 점의 방향, tone은 _Tone이다.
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
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionOS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.positionOS = v.positionOS.xyz;
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }

        // 털 팔레트. 0 밝은 털 #FFE09B, 1 #FFBC72, 2 기본 털 #F28B53, 3 #D85D45, 4 그림자 #A13F50, 5 #653149.
        half3 FurPalette(int i)
        {
            half3 c = i <= 0 ? half3(1.000, 0.878, 0.608)
                : i == 1 ? half3(1.000, 0.737, 0.447)
                : i == 2 ? half3(0.949, 0.545, 0.325)
                : i == 3 ? half3(0.847, 0.365, 0.271)
                : i == 4 ? half3(0.631, 0.247, 0.314)
                : half3(0.396, 0.192, 0.286);
            #if !defined(UNITY_COLORSPACE_GAMMA)
            c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
            #endif
            return c;
        }

        // 0 빛 쪽 ~ 1 그림자 쪽. 빛은 화면 왼쪽 위 앞에서 온다(카메라가 돌아도 화면에서 늘 왼쪽 위).
        float FurShade(float3 normalWS)
        {
            float3 nV = normalize(mul((float3x3)UNITY_MATRIX_V, normalWS));
            float3 l = normalize(float3(-0.55, 0.62, 0.56));
            return 1.0 - saturate(dot(nV, l) * 0.5 + 0.5);
        }

        float3 Hash3(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return frac((p.xxy + p.yxx) * p.zyx);
        }

        half4 FragColor(Varyings i) : SV_Target
        {
            // 공에 붙은 점 칸: 로컬 자리(단위 구 위)를 _DotScale 칸으로 나눈 칸마다 고정된 0~1 값 하나.
            float3 n = normalize(i.positionOS);
            float3 hash = Hash3(floor(n * _DotScale) + 7.0);
            float raw = (FurShade(normalize(i.normalWS)) - 0.05 + _BandShift) * 1.35 + (hash.x - 0.5) * _Dither;
            int band = min(5, (int)floor(saturate(raw) * 6.0));
            // 가장 어두운 띠는 그 아래 띠가 없어 한 색 면으로 뭉친다. 그 안에서도 칸마다 고정된 둘째 값으로
            // 일부 칸을 한 띠 밝은 색(#A13F50)으로 돌려 두 색 점이 섞이게 한다. 깊이 들어갈수록 밝은 칸이 준다.
            if (band == 5)
            {
                float deep = saturate((raw - 0.8333) / 0.45);
                if (hash.y < lerp(_DarkMix, _DarkMix * 0.5, deep)) band = 4;
            }
            // 다 모인 꼬리(TailGlow): 같은 띠를 꼬리 빛 색에서 고르고, 화면에서 본 옆 끝을 테두리 색으로 칠한다.
            if (_GlowOn > 0.5)
            {
                float3 nV = normalize(mul((float3x3)UNITY_MATRIX_V, normalize(i.normalWS)));
                half3 g = TailGlowColor(band, 1.0 - saturate(abs(nV.z)));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                g = g * (g * (g * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return half4(g, 1.0);
            }
            // 값 에셋이 털 색을 넘겼으면 같은 띠를 그 색에서 고른다(띠의 셈과 점묘는 그대로라 밝기 단계가 같은 꼴로 남는다).
            if (_HairyFurRampOn > 0.5)
            {
                half3 c = HairyRamp(band, i.positionOS, _Tone);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return half4(c, 1.0);
            }
            return half4(FurPalette(band), 1.0);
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
