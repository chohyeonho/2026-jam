// 털난 공 몸(바탕 털 층). 빛을 화면 왼쪽 위에서 오는 것으로 두고 몸을 다섯 띠(#FFBC72 #F28B53 #D85D45 #A13F50 #653149)로 칠한 뒤,
// 구 위 3차원 칸마다 작은 점과 짧은 획을 한 띠 어둡게(둘째 겹은 한 띠 밝게) 찍어 몸 전체에 빽빽한 털 질감을 둔다.
// 텍스처 없이 셰이더로만 그린다(URP 17, Shader Graph 없음). 굵은 외곽선은 두지 않는다. 경계는 위에 얹힌 털끝이 만든다.
Shader "BeforeJam/HairyBall/FurBody"
{
    Properties
    {
        // 몸 띠를 털보다 몇 몫 어둡게 미는 값. 털 다발 사이로 보이는 몸이 털보다 한 띠 어두워 깊이가 생긴다.
        // 너무 느슨 0(몸과 털이 같은 색이라 다발이 묻힌다), 너무 빡빡 0.45(몸이 자주색 구멍처럼 보인다), 중간 0.18.
        _BandShift ("Band shift", Range(-0.5, 0.5)) = 0.18
        // 단위 구에서 한 축의 칸 수. 너무 느슨 8(점이 듬성듬성 얼룩), 너무 빡빡 40(144칸 격자에서 뭉개져 안 보인다), 중간 18.
        _SpeckleScale ("Speckle cells per unit", Range(4, 60)) = 18
        // 무늬를 찍는 칸의 몫. 너무 느슨 0.3(빈 몸이 드러난다), 너무 빡빡 1(줄무늬처럼 겹친다), 중간 0.75.
        _SpeckleAmount ("Speckle share of cells", Range(0, 1)) = 0.75
        // 획의 반 길이(칸 비율). 너무 느슨 0.05(점뿐), 너무 빡빡 0.45(칸 끝에서 잘린 막대), 중간 0.28.
        _StrokeLength ("Stroke half length", Range(0, 0.5)) = 0.28
        // 점과 획의 반 굵기(칸 비율). 너무 느슨 0.05(안 보인다), 너무 빡빡 0.3(얼룩), 중간 0.12.
        _StrokeWidth ("Stroke half width", Range(0.02, 0.4)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _BandShift;
            float _SpeckleScale;
            float _SpeckleAmount;
            float _StrokeLength;
            float _StrokeWidth;
        CBUFFER_END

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

        // 한 겹의 무늬: 칸마다 접평면 위 점 하나나 짧은 획 하나. 찍히면 1.
        float Speckle(float3 n, float offset)
        {
            float3 p = n * _SpeckleScale + offset;
            float3 cell = floor(p);
            float3 f = p - cell;
            float3 h = Hash3(cell);
            float3 h2 = Hash3(cell + 17.0);
            if (h.x > _SpeckleAmount) return 0.0;
            float3 c = 0.25 + 0.5 * Hash3(cell + 41.0);
            float3 d = f - c;
            d -= n * dot(d, n);
            float3 dir = h2 - 0.5;
            dir -= n * dot(dir, n);
            dir = normalize(dir + 1e-4);
            float halfLength = h.y < 0.4 ? 0.0 : _StrokeLength;
            float along = clamp(dot(d, dir), -halfLength, halfLength);
            return length(d - dir * along) < _StrokeWidth ? 1.0 : 0.0;
        }

        half4 FragColor(Varyings i) : SV_Target
        {
            float3 n = normalize(i.positionOS);
            float t = saturate((FurShade(normalize(i.normalWS)) - 0.05 + _BandShift) * 1.35);
            int band = 1 + min(4, (int)floor(t * 5.0));
            band += (int)Speckle(n, 0.0);
            band -= (int)Speckle(n, 0.5);
            return half4(FurPalette(clamp(band, 0, 5)), 1.0);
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
