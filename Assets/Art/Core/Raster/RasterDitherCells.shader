// ditherRenderer of raster-game-skill src/renderers.js (lines 4-14, 49-51, 60-64, 73-80, 82-99),
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c, MIT,
// Copyright (c) 2026 hyun2xyz. Drawn by RasterCellsRendererFeature in three passes:
//   pass 0 CellAverage, sample() (lines 73-80) once per cell into a w x h texture;
//   pass 1 CellMap, lines 88-95 once per cell: limit = (BAYER[(y % 8) * 8 + x % 8] + 0.5) / 64
//     and Number(luminance + exposure >= limit), kept as 0 or 1;
//   pass 2 Expand, line 97: each output pixel takes its nearest cell's ink.
// The material's values are copied from RasterDither.mat, the old Full Screen Pass's material.
Shader "Raster/DitherCells"
{
    Properties
    {
        _GridWidth ("Grid width in cells (width)", Float) = 432
        _Exposure ("Exposure (exposure)", Float) = 0
        _InkDark ("Ink below the limit (INKS[0] #142020)", Color) = (0.078431375, 0.1254902, 0.1254902, 1)
        _InkLight ("Ink at or above the limit (INKS[1] #ede4bb)", Color) = (0.92941177, 0.89411765, 0.73333335, 1)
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
        float _Exposure;
        float4 _InkDark;
        float4 _InkLight;

        static const int BAYER[64] =
        {
             0, 32,  8, 40,  2, 34, 10, 42,
            48, 16, 56, 24, 50, 18, 58, 26,
            12, 44,  4, 36, 14, 46,  6, 38,
            60, 28, 52, 20, 62, 30, 54, 22,
             3, 35, 11, 43,  1, 33,  9, 41,
            51, 19, 59, 27, 49, 17, 57, 25,
            15, 47,  7, 39, 13, 45,  5, 37,
            63, 31, 55, 23, 61, 29, 53, 21,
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
                float limit = (BAYER[((uint)cell.y % 8u) * 8u + (uint)cell.x % 8u] + 0.5) / 64.0;
                // Number(luminance + exposure >= limit): the index of the ink, 0 or 1.
                float light = (RasterLuminance(bytes) + _Exposure >= limit) ? 1.0 : 0.0;
                return float4(light, 0.0, 0.0, 1.0);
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
                // colors[index]: the inks come in as material colours, which Unity already turns
                // into the colour buffer's space, as in RasterDither.shader.
                float3 ink = (RasterCellLoad(cell).r > 0.5) ? _InkLight.rgb : _InkDark.rgb;
                return float4(ink, 1.0);
            }
            ENDHLSL
        }
    }
}
