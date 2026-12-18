// pixelRenderer of raster-game-skill src/renderers.js (lines 15-21, 60-64, 101-125),
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c, MIT,
// Copyright (c) 2026 hyun2xyz. Used as the pass material of a Full Screen Pass Renderer Feature.
Shader "Raster/Pixel"
{
    Properties
    {
        _GridWidth ("Grid width in cells (width)", Float) = 144
        _Matte ("Matte (#142020)", Color) = (0.078431375, 0.1254902, 0.1254902, 1)
        [ToggleUI] _MatteFromAlpha ("Lay the matte under the picture's alpha", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "RasterPixel"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "RasterCommon.hlsl"

            float _GridWidth;

            static const uint PIXEL_PALETTE[22] =
            {
                0x0d1618u, 0x162326u, 0x1f3032u, 0x293d3eu, 0x354c4bu,
                0x415e5bu, 0x536f6bu, 0x67847bu, 0x7f9789u, 0x97ab93u,
                0xb1bfa2u, 0xced2b2u, 0xe4e2c5u, 0xf9f1d4u, 0x302a25u,
                0x443930u, 0x644d38u, 0x866641u, 0xb28446u, 0xdaa252u,
                0xf4c573u, 0xffe1a1u,
            };

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 size = RasterSourceSize();
                int2 grid = RasterGridForWidth(size, _GridWidth);
                int2 cell = RasterNearestCell(RasterTopPixel(input.texcoord, size), grid, size);
                float3 bytes = RasterCellBytes(cell, grid, size);
                float3 choice = RasterHex(PIXEL_PALETTE[0]);
                float best = 3.402823466e+38;
                [loop] for (int i = 0; i < 22; i++)
                {
                    float3 color = RasterHex(PIXEL_PALETTE[i]);
                    float3 d = bytes - color;
                    float distance = d.r * d.r * 2.0 + d.g * d.g * 3.0 + d.b * d.b;
                    if (distance < best)
                    {
                        best = distance;
                        choice = color;
                    }
                }
                return RasterOutput(choice);
            }
            ENDHLSL
        }
    }
}
