// pixelRenderer of raster-game-skill src/renderers.js (lines 15-21, 60-64, 73-80, 101-125),
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c, MIT,
// Copyright (c) 2026 hyun2xyz. Drawn by RasterCellsRendererFeature in three passes:
//   pass 0 CellAverage, sample() (lines 73-80) once per cell into a w x h texture;
//   pass 1 CellMap, the nearest PIXEL_PALETTE colour by r*r*2 + g*g*3 + b*b once per cell,
//     kept as its bytes;
//   pass 2 Expand, line 124: each output pixel takes its nearest cell's colour.
// The material's values are copied from RasterPixel.mat, the old Full Screen Pass's material.
Shader "Raster/PixelCells"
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

        HLSLINCLUDE
        #pragma target 3.5
        #include "RasterCells.hlsl"

        float _GridWidth;

        static const uint PIXEL_PALETTE[22] =
        {
            0x0d1618u, 0x162326u, 0x1f3032u, 0x293d3eu, 0x354c4bu,
            0x415e5bu, 0x536f6bu, 0x67847bu, 0x7f9789u, 0x97ab93u,
            0xb1bfa2u, 0xced2b2u, 0xe4e2c5u, 0xf9f1d4u, 0x302a25u,
            0x443930u, 0x644d38u, 0x866641u, 0xb28446u, 0xdaa252u,
            0xf4c573u, 0xffe1a1u,
        };
        ENDHLSL

        Pass
        {
            Name "CellAverage"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment RasterCellAverageFrag
            ENDHLSL
        }

        Pass
        {
            Name "CellMap"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 cell = clamp(RasterCellOf(input.positionCS), int2(0, 0), RasterCellsGridSize() - 1);
                float3 bytes = RasterCellBytesAt(cell);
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
                // The chosen colour's bytes, which an 8-bit UNorm texture holds exactly.
                return float4(choice / 255.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Expand"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 topPixel;
                int2 cell = RasterExpandCell(input.texcoord, topPixel);
                return RasterOutput(RasterCellBytesAt(cell));
            }
            ENDHLSL
        }
    }
}
