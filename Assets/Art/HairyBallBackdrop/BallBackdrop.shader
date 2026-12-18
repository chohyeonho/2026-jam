// 털난 공 무대의 배경 판. 방 그림(_MainTex) 한 장을 읽어 밝기만 쓰고, 밝기로 세 가지로 갈라 팔레트 색으로 칠한다:
// 방 밖(그림의 검정) = _DarkColor, 방 바닥(그림의 흰 면) = _LightColor, 선(그림의 회색 선) = _LineColor.
// 세 색을 팔레트 색 그대로 두면 화면의 픽셀 처리(팔레트, 디더)가 바닥과 방 밖을 점무늬 없이 한 색으로 칠한다.
// 그림의 가는 선은 픽셀 처리 뒤에도 남게 둘레 여덟 곳에서 '선인 정도'가 가장 큰 값을 골라 굵힌다(_LineSpread, 텍스처 칸 수).
// 깊이를 쓰지 않고 가장 먼저 그려, 공과 바닥 줄이 늘 이 위에 온다. BallBackdrop.cs가 판을 카메라 앞에 놓고 값을 넣는다.
// 그림은 털 방향대로 일그러진다: 그림을 읽는 좌표를 화면 자리마다 민다(WarpOffset). 값은 BallBackdropWarp.cs가 넣는다.
Shader "BeforeJam/HairyBall/Backdrop"
{
    Properties
    {
        _MainTex ("Room picture", 2D) = "black" {}
        _DarkColor ("Dark color (sRGB)", Color) = (0.063, 0.075, 0.145, 1)
        // 방 바닥 색. 팔레트의 어두운 남색 1A2035.
        _LightColor ("Floor color (sRGB)", Color) = (0.102, 0.1255, 0.2078, 1)
        // 선 색. 팔레트의 어두운 파랑 244378.
        _LineColor ("Line color (sRGB)", Color) = (0.1412, 0.2627, 0.4706, 1)
        // 방 그림이 보이는 몫. 0이면 온통 _DarkColor(그림이 안 보인다), 1이면 바닥과 선이 제 색 그대로.
        _Strength ("Strength", Range(0, 1)) = 1
        // 선을 굵히는 거리(텍스처 칸). 픽셀 처리 한 칸은 그림의 4.8칸쯤, 선은 4~5칸쯤이라 양쪽으로 이만큼씩 굵힌다.
        // 너무 느슨 0(선이 한 칸에 못 미쳐 끊긴다), 너무 빡빡 4(선이 띠가 되고 가구가 뭉개진다), 중간 1.5(선이 1.2~1.8칸).
        _LineSpread ("Line spread (texels)", Range(0, 6)) = 1.5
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
                float4 _LineColor;
                float _Strength;
                float _LineSpread;
            CBUFFER_END

            // 털 방향대로 일그러뜨리는 값. BallBackdropWarp.cs가 매 프레임 넣는다. 단위는 최종 픽셀 한 칸(화면 세로 240칸).
            // 같은 식이 BackdropWarpLogic.cs에 있다. 여기를 바꾸면 그쪽도 같이 바꾼다.
            #define WARP_RIM_COUNT 24
            #define WARP_PINCH_COUNT 2
            float4 _WarpBall;      // xy 공의 화면 중심(칸), z 공의 화면 반지름(칸), w 세기 0~1 (0이면 밀지 않는다)
            float4 _WarpParams;    // x 털 변위 칸 수, y 닿는 거리 안쪽(반지름 배), z 바깥, w 잡음 간격(칸)
            float4 _WarpUvToCell;  // 칸 = 판의 uv * xy + zw
            float4 _WarpRim[WARP_RIM_COUNT];          // xy 둘레 표본의 화면에 투영한 털 방향(길이 0~1). 표본 i는 화면 각도 i/24 바퀴
            float4 _WarpPinch[WARP_PINCH_COUNT];      // xy 집는 점의 화면 자리(칸), zw 단위 털 방향
            float4 _WarpPinchShape[WARP_PINCH_COUNT]; // x 미는 칸 수, y 털 방향 쪽 퍼짐, z 옆쪽 퍼짐(칸)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 plateUv : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.plateUv = v.uv;
                return o;
            }

            float WarpHash(float2 p)
            {
                return frac(sin(p.x * 127.1 + p.y * 311.7) * 43758.5453);
            }

            // 화면에 고정된 낮은 주파수의 값 잡음 0~1. 시간에 따라 움직이지 않는다.
            float WarpNoise(float2 cell, float spacing)
            {
                float2 p = cell / max(spacing, 1.0);
                float2 i = floor(p);
                float2 f = p - i;
                f = f * f * (3.0 - 2.0 * f);
                float a = lerp(WarpHash(i), WarpHash(i + float2(1, 0)), f.x);
                float b = lerp(WarpHash(i + float2(0, 1)), WarpHash(i + float2(1, 1)), f.x);
                return lerp(a, b, f.y);
            }

            // 공 중심에서 본 offset 쪽의 털 방향: 화면 각도로 이웃한 둘레 표본 둘을 보간한다.
            float2 WarpRimDirection(float2 offset)
            {
                float t = atan2(offset.y, offset.x) * (WARP_RIM_COUNT / 6.28318530718);
                if (t < 0.0) t += WARP_RIM_COUNT;
                float fl = floor(t);
                int a = (int)fmod(fl, (float)WARP_RIM_COUNT);
                int b = a + 1;
                if (b >= WARP_RIM_COUNT) b = 0;
                return lerp(_WarpRim[a].xy, _WarpRim[b].xy, t - fl);
            }

            // 화면 자리 cell(칸)에서 그림을 읽는 자리가 밀리는 양(칸). 닿는 거리 밖과 세기 0에서는 0.
            float2 WarpOffset(float2 cell)
            {
                float level = _WarpBall.w;
                float radius = _WarpBall.z;
                if (level <= 0.0 || radius <= 0.0) return float2(0, 0);
                float2 d = cell - _WarpBall.xy;
                float m = 1.0 - smoothstep(_WarpParams.y * radius, _WarpParams.z * radius, length(d));
                if (m <= 0.0) return float2(0, 0);
                float n = lerp(0.65, 1.35, WarpNoise(cell, _WarpParams.w));
                float2 hair = WarpRimDirection(d) * (level * m * n * _WarpParams.x);
                float2 moved = cell + hair;
                float2 total = hair;
                for (int k = 0; k < WARP_PINCH_COUNT; k++)
                {
                    float2 a = _WarpPinch[k].zw;
                    float2 b = float2(-a.y, a.x);
                    float2 q = moved - _WarpPinch[k].xy;
                    float u = dot(q, a) / max(_WarpPinchShape[k].y, 0.001);
                    float v = dot(q, b) / max(_WarpPinchShape[k].z, 0.001);
                    float w = exp(-0.5 * (u * u + v * v));
                    total += a * (level * m * _WarpPinchShape[k].x * w);
                }
                return total;
            }

            // 색을 가르는 문턱. 값은 그림 밝기(선형)의 제곱근이라 눈에 보이는 밝기 0~1에 가깝다.
            // 방 밖과 선 사이: OUT_LOW 아래는 온전히 방 밖, OUT_HIGH 위는 방 안(선이나 바닥).
            // 선과 바닥 사이: LINE_LOW 아래는 온전히 선, LINE_HIGH 위는 온전히 바닥. 그 사이(안쪽 벽의 회색)는 선 색이 옅게 섞인다.
            #define OUT_LOW 0.04
            #define OUT_HIGH 0.12
            #define LINE_LOW 0.4
            #define LINE_HIGH 0.7

            // 눈에 보이는 밝기에 가까운 값 0~1 (선형 밝기의 제곱근).
            float Sample(float2 uv)
            {
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb;
                return sqrt(saturate(dot(c, half3(0.2126, 0.7152, 0.0722))));
            }

            // 방 안인 정도 0~1. 그림의 검정(방 밖)에서 0.
            float Inside(float v)
            {
                return smoothstep(OUT_LOW, OUT_HIGH, v);
            }

            // 선인 정도 0~1. 방 밖의 검정과 바닥의 흰 면에서는 0, 그 사이 회색에서 1.
            float LineAmount(float v)
            {
                return Inside(v) * (1.0 - smoothstep(LINE_LOW, LINE_HIGH, v));
            }

            float LineAt(float2 uv)
            {
                return LineAmount(Sample(uv));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * _LineSpread;
                // 그림을 읽는 좌표를 화면 자리마다 민다. 선 굵힘은 민 좌표에서 그대로 한다.
                float2 uv = i.uv;
                if (_WarpBall.w > 0.0)
                {
                    float2 cell = i.plateUv * _WarpUvToCell.xy + _WarpUvToCell.zw;
                    float2 perCell = _MainTex_ST.xy / max(abs(_WarpUvToCell.xy), 0.0001);
                    uv += WarpOffset(cell) * perCell;
                }
                // 민 좌표로 읽은 뒤의 색 칠하기: 면(방 밖이냐 바닥이냐)은 제자리 밝기로, 선은 둘레에서 가장 선다운 값으로 정한다.
                float center = Sample(uv);
                float ink = LineAmount(center);
                ink = max(ink, LineAt(uv + float2(d.x, 0)));
                ink = max(ink, LineAt(uv + float2(-d.x, 0)));
                ink = max(ink, LineAt(uv + float2(0, d.y)));
                ink = max(ink, LineAt(uv + float2(0, -d.y)));
                ink = max(ink, LineAt(uv + float2(d.x, d.y) * 0.7071));
                ink = max(ink, LineAt(uv + float2(-d.x, d.y) * 0.7071));
                ink = max(ink, LineAt(uv + float2(d.x, -d.y) * 0.7071));
                ink = max(ink, LineAt(uv + float2(-d.x, -d.y) * 0.7071));
                half3 face = lerp(_DarkColor.rgb, _LightColor.rgb, Inside(center));
                half3 room = lerp(face, _LineColor.rgb, ink);
                half3 c = lerp(_DarkColor.rgb, room, saturate(_Strength));
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
}
