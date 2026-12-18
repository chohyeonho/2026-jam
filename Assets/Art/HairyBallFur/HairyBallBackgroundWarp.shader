// The background material of the hairy ball scenes: draws a background element (the floor line,
// the ball's shadow, or a background picture) as Sprites/Default does, vertex colour times texture,
// and pushes it along the ball's hair. HairyBallBackgroundWarp.cs reads the hair direction at a
// ring of samples just inside the ball's outline every frame and hands them over as globals; the
// push at a screen point follows the nearest samples, fades with the distance from the ball's edge
// and is zero past the reach. The same sum is written in HairWarpLogic.cs, which the tests call:
// change both together. Screen positions are in height units (viewport y, viewport x times aspect).
// _PushPixels off: each vertex moves on screen (for a mesh with enough vertices, as the floor line).
// _PushPixels on: the vertices stay and the picture is read from where each pixel came from (for a
// picture on a quad of four vertices).
// Drawn as scene geometry, so the push happens before the 240-cell pixel renderer works on it.
Shader "BeforeJam/HairyBallBackgroundWarp"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [ToggleUI] _PushPixels ("Push the picture per pixel (off: per vertex)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "BackgroundWarp"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _PushPixels;
            CBUFFER_END

            // Set by HairyBallBackgroundWarp.cs. All zero when it does not run, which pushes nothing.
            float4 _HairWarpSamples[32]; // xy: the sample's screen position, zw: its push direction (length 0 to 1)
            float _HairWarpCount;
            float4 _HairWarpBall;        // xy: the ball's centre on screen, z: its radius, w: the reach in radii
            float4 _HairWarpParams;      // x: the amount in radii (0 off), y: the cell size to step by (0 smooth), z: aspect

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 screen : TEXCOORD1; // clip x, clip y the right way up, clip w
            };

            // HairWarpLogic.Displacement.
            float2 HairWarpPush(float2 q)
            {
                float amount = _HairWarpParams.x;
                float radius = _HairWarpBall.z;
                if (amount <= 0.0 || radius <= 1e-5)
                    return float2(0.0, 0.0);
                float reach = _HairWarpBall.w * radius;
                float away = max(0.0, length(q - _HairWarpBall.xy) - radius);
                if (reach <= 0.0 || away >= reach)
                    return float2(0.0, 0.0);
                float t = 1.0 - saturate(away / reach);
                float falloff = t * t * (3.0 - 2.0 * t);

                float2 sum = float2(0.0, 0.0);
                float total = 0.0;
                int count = min((int)_HairWarpCount, 32);
                for (int i = 0; i < count; i++)
                {
                    float4 s = _HairWarpSamples[i];
                    float2 d = (q - s.xy) / radius;
                    float w = 1.0 / (dot(d, d) + 0.01);
                    w *= w;
                    sum += s.zw * w;
                    total += w;
                }
                if (total <= 0.0)
                    return float2(0.0, 0.0);
                float2 push = sum / total * (amount * radius * falloff);
                float cell = _HairWarpParams.y;
                if (cell > 0.0)
                    push = floor(push / cell + 0.5) * cell;
                return push;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 cs = TransformObjectToHClip(input.positionOS.xyz);
                // Clip y is upside down while URP draws into a texture; the samples are the right way up.
                float flip = _ProjectionParams.x < 0.0 ? -1.0 : 1.0;
                float aspect = _HairWarpParams.z;
                if (_PushPixels < 0.5 && cs.w > 1e-4 && aspect > 1e-5)
                {
                    float2 view = float2(cs.x, cs.y * flip) / cs.w * 0.5 + 0.5;
                    float2 push = HairWarpPush(float2(view.x * aspect, view.y));
                    float2 ndc = float2(push.x / aspect, push.y) * 2.0;
                    cs.xy += float2(ndc.x, ndc.y * flip) * cs.w;
                }
                output.positionCS = cs;
                output.screen = float3(cs.x, cs.y * flip, cs.w);
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                output.color = input.color * _Color;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 uvx = ddx(input.uv);
                float2 uvy = ddy(input.uv);
                float aspect = _HairWarpParams.z;
                float2 view = input.screen.xy / max(input.screen.z, 1e-4) * 0.5 + 0.5;
                float2 q = float2(view.x * aspect, view.y);
                float2 qx = ddx(q);
                float2 qy = ddy(q);
                if (_PushPixels > 0.5 && aspect > 1e-5)
                {
                    // The pixel shows what lay at q - push: that step in pixels, then in picture coordinates.
                    float2 push = HairWarpPush(q);
                    float det = qx.x * qy.y - qx.y * qy.x;
                    if (abs(det) > 1e-12)
                    {
                        float2 pixels = float2(push.x * qy.y - push.y * qy.x, qx.x * push.y - qx.y * push.x) / det;
                        uv -= uvx * pixels.x + uvy * pixels.y;
                    }
                }
                return SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, uvx, uvy) * input.color;
            }
            ENDHLSL
        }
    }
}
