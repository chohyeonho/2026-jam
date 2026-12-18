// 털난 공 무대의 배경 판. 방 그림(_MainTex, 색 그림) 한 장을 읽어 그 색을 그대로 낸다.
// 판은 화면을 꼭 덮고, 그림은 늘이지 않고 판 안에 놓인다(_MainTex_ST를 BallBackdrop.cs가 넣는다).
// 그림 밖으로 남는 곳(그림 좌표가 0~1을 벗어난 곳)은 _DarkColor로 채운다.
// 깊이를 쓰지 않고 가장 먼저 그려, 공과 바닥 줄이 늘 이 위에 온다. BallBackdrop.cs가 판을 카메라 앞에 놓고 값을 넣는다.
// 그림은 털 방향대로 일그러진다: 그림을 읽는 좌표를 화면 자리마다 민다(WarpOffset). 값은 BallBackdropWarp.cs가 넣는다.
Shader "BeforeJam/HairyBall/Backdrop"
{
    Properties
    {
        _MainTex ("Room picture", 2D) = "black" {}
        // 그림 밖으로 남는 곳의 색. 그림 둘레의 어두운 회색(2B2A30쯤)에 맞춘다.
        _DarkColor ("Outside color (sRGB)", Color) = (0.169, 0.165, 0.188, 1)
        // 방 그림이 보이는 몫. 0이면 온통 _DarkColor(그림이 안 보인다), 1이면 그림 색 그대로.
        _Strength ("Strength", Range(0, 1)) = 1
        // 1이면 알파 0을 남긴다: 픽셀 처리(HairyBallPixelCells)가 알파 0뿐인 칸은 팔레트 맞춤을 건너뛰고 칸 평균색을 그대로 낸다. 0이면 알파 1(팔레트로 간다).
        [ToggleUI] _KeepColor ("Keep color through the pixel palette", Float) = 0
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
                float4 _DarkColor;
                float _Strength;
                float _KeepColor;
            CBUFFER_END

            // 털 방향대로 일그러뜨리는 값. BallBackdropWarp.cs가 매 프레임 넣는다. 단위는 최종 픽셀 한 칸(화면 세로 240칸).
            // 같은 식이 BackdropWarpLogic.cs에 있다. 여기를 바꾸면 그쪽도 같이 바꾼다.
            #define WARP_RIM_COUNT 24
            #define WARP_PINCH_COUNT 2
            #define WARP_HAIR_SWING 1.3
            float4 _WarpBall;      // xy 공의 화면 중심(칸), z 공의 화면 반지름(칸), w 세기 0~1 (왜곡 값의 제곱근. 0이면 밀지 않는다)
            float4 _WarpParams;    // x 털 변위 칸 수, y 닿는 거리 안쪽(반지름 배), z 바깥, w 잡음 간격(칸)
            float4 _WarpUvToCell;  // 칸 = 판의 uv * xy + zw
            float4 _WarpRim[WARP_RIM_COUNT];          // xy 둘레 표본의 화면에 투영한 털 방향(길이 0~1). 표본 i는 화면 각도 i/24 바퀴
            float4 _WarpPinch[WARP_PINCH_COUNT];      // xy 집는 점의 화면 자리(칸), zw 단위 털 방향
            float4 _WarpPinchShape[WARP_PINCH_COUNT]; // x 엇갈려 미는 칸 수, y 털 방향 쪽 퍼짐, z 옆쪽 퍼짐(칸), w 안 쓴다
            float4 _WarpExtra;     // x 닿는 거리 밖(방 가장자리)에 남는 몫, y 잡음만으로 미는 몫(털 변위 칸 수의 배), z 잡음이 방향을 트는 가장 큰 각도(라디안)
            float4 _WarpShift;     // xy 잡음을 옮기는 양(잡음 간격 단위). 시간에 따라 느리게 바뀌면 꿈틀거린다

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

            // 잡음 간격 단위의 자리 p의 낮은 주파수 값 잡음 0~1.
            float WarpNoiseAt(float2 p)
            {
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

            // 울퉁불퉁한 덩어리 값(두 성분, 대략 -1.4~1.4): 잡음 간격의 잔 덩어리에 그 2.7배 간격의 큰 덩어리를 더한다.
            float2 WarpLump(float2 cell)
            {
                float2 p = cell / max(_WarpParams.w, 1.0) + _WarpShift.xy;
                float2 fine = float2(WarpNoiseAt(p), WarpNoiseAt(p + float2(37.2, 11.7))) * 2.0 - 1.0;
                float2 bp = p * 0.37 + 5.3;
                float2 big = float2(WarpNoiseAt(bp), WarpNoiseAt(bp + float2(91.1, 47.3))) * 2.0 - 1.0;
                return fine * 0.6 + big * 0.8;
            }

            // 화면 자리 cell(칸)에서 그림을 읽는 자리가 밀리는 양(칸). 세기 0에서는 0.
            // 공 둘레에서 가장 세고 방 가장자리로 가며 _WarpExtra.x 몫까지 준다. 덩어리 값(평균 0)이 자리마다 미는 방향을 틀고 털 방향 앞뒤로 밀어,
            // 방이 제 크기와 자리에 남은 채 제자리에서 울퉁불퉁하게 일그러진다. 공 쪽으로 모이는 알짜 끌림이 없다.
            float2 WarpOffset(float2 cell)
            {
                float level = _WarpBall.w;
                float radius = _WarpBall.z;
                if (level <= 0.0 || radius <= 0.0) return float2(0, 0);
                float2 d = cell - _WarpBall.xy;
                float closeBy = 1.0 - smoothstep(_WarpParams.y * radius, _WarpParams.z * radius, length(d));
                float m = lerp(saturate(_WarpExtra.x), 1.0, closeBy);
                if (m <= 0.0) return float2(0, 0);
                float2 lump = WarpLump(cell);
                float2 dir = WarpRimDirection(d);
                float turn = lump.x * _WarpExtra.z;
                float cs = cos(turn);
                float sn = sin(turn);
                dir = float2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
                // 덩어리 값은 평균이 0이라 털 방향의 앞으로도 뒤로도 민다: 한쪽으로 고르게 미는 몫이 없어 방이 공 쪽으로 끌리지 않는다.
                float2 hair = (dir * (lump.y * WARP_HAIR_SWING) + lump * _WarpExtra.y) * (level * m * _WarpParams.x);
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
                    // 털 방향으로 엇갈려 민다: 한 옆은 앞으로, 다른 옆은 뒤로. 그 점에서 그림이 꺾이되 그 점으로 모이지 않는다.
                    total += a * (_WarpPinchShape[k].x * v * level * m * w);
                }
                return total;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 그림을 읽는 좌표를 화면 자리마다 민다.
                float2 uv = i.uv;
                if (_WarpBall.w > 0.0)
                {
                    float2 cell = i.plateUv * _WarpUvToCell.xy + _WarpUvToCell.zw;
                    float2 perCell = _MainTex_ST.xy / max(abs(_WarpUvToCell.xy), 0.0001);
                    uv += WarpOffset(cell) * perCell;
                }
                // 민 좌표로 그림을 읽어 그 색을 그대로 낸다. 그림 밖(좌표가 0~1을 벗어난 곳)은 _DarkColor다.
                // 밀려서 그림 밖을 읽게 된 자리는 거울처럼 접어 그림 안을 읽는다: 일그러져도 화면 가장자리에 빈 곳이 새로 생기지 않는다.
                // 밀기 전부터 그림 밖인 자리(그림을 키우지 않아 남는 곳)만 _DarkColor다.
                float2 folded = 1.0 - abs(frac(uv * 0.5) * 2.0 - 1.0);
                half3 picture = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, folded, 0).rgb;
                float inside = (i.uv.x >= 0.0 && i.uv.x <= 1.0 && i.uv.y >= 0.0 && i.uv.y <= 1.0) ? 1.0 : 0.0;
                half3 c = lerp(_DarkColor.rgb, picture, inside * saturate(_Strength));
                return half4(c, _KeepColor > 0.5 ? 0.0 : 1.0);
            }
            ENDHLSL
        }
    }
}
