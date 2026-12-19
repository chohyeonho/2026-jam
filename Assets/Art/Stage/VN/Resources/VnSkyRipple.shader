// 배경 뒤 하늘 겹(VnSkyLayer.cs)을 멈추지 않고 천천히 일렁이게 하는 UI 셰이더.
// VnSkyLayerSettings.WholeRippleBackgrounds 목록의 배경은 배경 그림 한 장 전체에 이 셰이더를 걸어 같은 결로 일렁인다(_Zoom 으로 조금 키워 그림).
// 차원문 전환(VnPortalWarp.shader)의 물결과 같은 결이다: 가운데에서 퍼지는 물결과 잔잔한 엇물결.
// 전환과 달리 돌지 않고, 빨려 들지 않고, 흐리지 않고, 색을 바꾸지 않는다. 그림을 조금씩 밀기만 해 별이 그대로 보인다.
// 세기와 빠르기는 VnSkyLayerSettings 한 곳에서 VnSkyLayer가 넣는다. 틀(스텐실, 마스크 자르기, 색)은 Unity 의 UI/Default 를 따른다.
Shader "BeforeJam/VN/SkyRipple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Phase ("Phase", Float) = 0
        _Amplitude ("Ripple amplitude", Float) = 0.004
        _RippleFreq ("Ripple frequency", Float) = 12
        _Cross ("Cross ripple (times amplitude)", Float) = 0.5
        _Aspect ("Aspect (width / height)", Float) = 1.7777778
        _Zoom ("Zoom (draw the middle this much larger)", Float) = 1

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
            #pragma target 2.0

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
            float _Phase;
            float _Amplitude;
            float _RippleFreq;
            float _Cross;
            float _Aspect;
            float _Zoom;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                // _Zoom 이 1보다 크면 그림 가운데를 그만큼 키워 그린다. 배경 그림 한 장 전체를 일렁일 때 가장자리가 밀려 비지 않게 한다. 하늘 겹은 1.
                float2 d = (IN.texcoord - 0.5) / max(_Zoom, 1.0);
                d.x *= _Aspect;
                float r = length(d);

                // 가운데에서 퍼지는 물결과 잔잔한 엇물결. 전환 셰이더와 같은 꼴이고 세기와 빠르기만 낮다.
                float2 dir = d / max(r, 1e-4);
                d += dir * sin(r * _RippleFreq - _Phase) * _Amplitude;
                d += float2(sin(d.y * 7.0 + _Phase * 0.7), sin(d.x * 5.0 - _Phase * 0.6)) * (_Amplitude * _Cross);

                d.x /= _Aspect;
                float2 at = saturate(d + 0.5);
                fixed4 c = (tex2D(_MainTex, at) + _TextureSampleAdd) * IN.color;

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
