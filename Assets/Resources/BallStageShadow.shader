// 털난 공 아래 타원 그림자(BallStageFloor)의 셰이더. 아래 그림에 곱해 어둡게만 하고 알파는 쓰지 않는다(ColorMask RGB).
// 배경 판이 남긴 알파 0이 그대로 남아, 그림자가 덮은 칸도 픽셀 처리(HairyBallPixelCells)에서 '배경만 있는 칸'으로 색을 지킨다:
// 그림자는 팔레트 점무늬가 아니라 바닥보다 어두운 부드러운 타원으로 보인다.
// 정점 색의 rgb가 그림자 색, a가 진하기다. BallStageFloor가 Resources.Load로 읽는다.
Shader "BeforeJam/HairyBall/StageShadow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend DstColor Zero
        ColorMask RGB

        Pass
        {
            Name "Shadow"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 진하기 0이면 1을 곱해 그대로, 1이면 그림자 색을 곱한다.
                return half4(lerp(half3(1, 1, 1), i.color.rgb, saturate(i.color.a)), 1);
            }
            ENDHLSL
        }
    }
}
