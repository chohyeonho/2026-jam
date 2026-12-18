// <<portalwarp>>(VnPortalWarp.cs)의 일렁이는 전환에 쓰는 UI 셰이더. 잡아 둔 화면(RawImage)과 새 배경 그림(Image)에 건다.
// _Strength 가 0이면 그림 그대로, 1이면 가운데로 돌며 줄어들고, 물결처럼 일렁이고, 흐리고, 짙은 보랏빛으로 가라앉는다.
// 틀(스텐실, 마스크 자르기, 색)은 Unity 의 UI/Default 를 따른다.
Shader "BeforeJam/VN/PortalWarp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Strength ("Strength", Range(0, 1)) = 0
        _Phase ("Phase", Float) = 0
        _Aspect ("Aspect (width / height)", Float) = 1.7777778
        _UVRect ("UV Rect (x, y, w, h)", Vector) = (0, 0, 1, 1)
        _Swirl ("Swirl (radians at the middle)", Float) = 3.2
        _Suck ("Suck toward the middle", Float) = 1.6
        _Ripple ("Ripple amplitude", Float) = 0.03
        _RippleFreq ("Ripple frequency", Float) = 28
        _Blur ("Blur radius", Float) = 0.03
        _VoidColor ("Void color", Color) = (0.16, 0.08, 0.26, 1)
        _Dim ("Dim toward void color", Range(0, 1)) = 0.5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _Strength;
            float _Phase;
            float _Aspect;
            float4 _UVRect;
            float _Swirl;
            float _Suck;
            float _Ripple;
            float _RippleFreq;
            float _Blur;
            fixed4 _VoidColor;
            float _Dim;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            // 그림 안(0~1)의 자리 한 곳을 읽는다. 그림 밖은 짙은 보랏빛이다.
            fixed4 Tap(float2 local)
            {
                float inside = step(0.0, local.x) * step(local.x, 1.0) * step(0.0, local.y) * step(local.y, 1.0);
                fixed4 c = tex2D(_MainTex, _UVRect.xy + saturate(local) * _UVRect.zw) + _TextureSampleAdd;
                return lerp(_VoidColor, c, inside);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float s = _Strength;
                float2 local = (IN.texcoord - _UVRect.xy) / max(_UVRect.zw, 1e-5);
                float2 d = local - 0.5;
                d.x *= _Aspect;
                float r = length(d);

                // 가운데로 갈수록 세게 도는 소용돌이.
                float fall = saturate(1.0 - r / 0.9);
                float angle = s * _Swirl * fall * fall + s * s * 0.8;
                float cs = cos(angle);
                float sn = sin(angle);
                d = float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);

                // 바깥을 끌어와 읽어, 그림이 가운데로 줄어들며 빨려 드는 것처럼 보인다.
                d *= 1.0 + _Suck * s * s;

                // 가운데에서 퍼지는 물결과 잔잔한 엇물결.
                float2 dir = d / max(length(d), 1e-4);
                d += dir * sin(r * _RippleFreq - _Phase) * _Ripple * s;
                d += float2(sin(d.y * 17.0 + _Phase * 1.3), sin(d.x * 13.0 - _Phase * 0.9)) * (_Ripple * 0.4 * s);

                d.x /= _Aspect;
                float2 at = d + 0.5;

                // 둥글게 여덟 곳과 가운데를 섞어 흐린다.
                float b = _Blur * s;
                float2 step1 = float2(b / _Aspect, b);
                fixed4 c = Tap(at) * 2.0;
                c += Tap(at + step1 * float2(1.0, 0.0));
                c += Tap(at + step1 * float2(-1.0, 0.0));
                c += Tap(at + step1 * float2(0.0, 1.0));
                c += Tap(at + step1 * float2(0.0, -1.0));
                c += Tap(at + step1 * float2(0.7071, 0.7071));
                c += Tap(at + step1 * float2(-0.7071, 0.7071));
                c += Tap(at + step1 * float2(0.7071, -0.7071));
                c += Tap(at + step1 * float2(-0.7071, -0.7071));
                c /= 10.0;

                // 짙은 보랏빛으로 가라앉힌다. 가장자리부터 더 어둡게, 가운데는 조금 남긴다.
                float edge = saturate(r * 1.1);
                c.rgb = lerp(c.rgb, _VoidColor.rgb, s * _Dim * (0.6 + 0.4 * edge));

                c *= IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
