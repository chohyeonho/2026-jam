// 차원문 배경 위의 빨려 드는 효과를 UI(Image)로 그린다. 타원 안에서만 보이게 조각마다 타원 판정을 한다.
// 색 처리(premultiplied 시트, 색상 돌리기, 밝기)는 이 저장소의 Assets/Art/Core/Effects/Shaders/PixelFxSprite.shader 와 같다.
// 그 셰이더는 SpriteRenderer 용이라 VN 의 캔버스 위에 그릴 수 없어, 같은 셈을 UI 용으로 다시 적고 타원 가림을 더했다.
// 타원은 뿌리 캔버스의 좌표로 받는다: _EllipseCenter 가 가운데, _EllipseAxisX 와 _EllipseAxisY 는 반지름 벡터를 그 길이의 제곱으로 나눈 것.
Shader "BeforeJam/VN/PortalSuckFx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0, 8)) = 1
        _HueShift ("Hue Shift (degrees)", Range(-180, 180)) = 0
        _GlowColor ("Glow Color", Color) = (0.93,0.86,1,1)
        _Whiten ("Whiten (0 sheet color, 1 glow color)", Range(0, 1)) = 1
        _EllipseCenter ("Ellipse Center (world)", Vector) = (0,0,0,0)
        _EllipseAxisX ("Ellipse Axis X / r^2 (world)", Vector) = (1,0,0,0)
        _EllipseAxisY ("Ellipse Axis Y / r^2 (world)", Vector) = (0,1,0,0)
        _Feather ("Edge Feather", Range(0.001, 1)) = 0.1
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            half _Intensity;
            half _HueShift;
            fixed4 _GlowColor;
            half _Whiten;
            float4 _EllipseCenter;
            float4 _EllipseAxisX;
            float4 _EllipseAxisY;
            half _Feather;

            v2f Vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                // 캔버스가 묶어 넘기는 꼭짓점은 뿌리 캔버스의 좌표다. 타원도 그 좌표로 받는다.
                o.world = v.vertex.xyz;
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // 회색 축을 중심으로 색을 돌린다. 선형이라 premultiplied 색에 써도 된다(PixelFxSprite.shader 와 같은 셈).
            half3 Hue(half3 c, half degrees)
            {
                half a = radians(degrees), s = sin(a), k = cos(a);
                const half3 axis = half3(0.57735, 0.57735, 0.57735);
                return c * k + cross(axis, c) * s + axis * dot(axis, c) * (1.0 - k);
            }

            half4 Frag(v2f IN) : SV_Target
            {
                half4 c = tex2D(_MainTex, IN.texcoord);
                c.rgb = max(Hue(c.rgb, _HueShift), 0.0);
                // 시트의 색을 버리고 한 가지 빛깔로 칠한다(_Whiten 이 1이면 다). 덮인 만큼은 알파와 가장 밝은 채널 중 큰 쪽으로 본다.
                half cover = max(c.a, max(c.r, max(c.g, c.b)));
                c.rgb = lerp(c.rgb, _GlowColor.rgb * cover, _Whiten);
                c.rgb *= IN.color.rgb * (IN.color.a * _Intensity);
                c.a *= IN.color.a;
                // 타원 판정: 가운데에서 0, 둘레에서 1. 둘레 가까이에서 부드럽게 사라지고 밖은 0이다.
                float3 d = IN.world - _EllipseCenter.xyz;
                float u = dot(d, _EllipseAxisX.xyz);
                float w = dot(d, _EllipseAxisY.xyz);
                half inside = saturate((1.0 - (u * u + w * w)) / max(_Feather, 0.001));
                return c * inside;
            }
            ENDCG
        }
    }

    Fallback Off
}
