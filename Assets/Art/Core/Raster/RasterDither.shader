// ditherRenderer of raster-game-skill src/renderers.js (lines 4-14, 49-51, 60-64, 82-99),
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c, MIT,
// Copyright (c) 2026 hyun2xyz. Used as the pass material of a Full Screen Pass Renderer Feature.
Shader "Raster/Dither"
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

        Pass
        {
            Name "RasterDither"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "RasterCommon.hlsl"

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

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 size = RasterSourceSize();
                int2 grid = RasterGridForWidth(size, _GridWidth);
                int2 cell = RasterNearestCell(RasterTopPixel(input.texcoord, size), grid, size);
                float3 bytes = RasterCellBytes(cell, grid, size);
                float limit = (BAYER[((uint)cell.y % 8u) * 8u + (uint)cell.x % 8u] + 0.5) / 64.0;
                // colors[Number(luminance + exposure >= limit)]: the inks come in as material
                // colours, which Unity already turns into the colour buffer's space.
                float3 ink = (RasterLuminance(bytes) + _Exposure >= limit) ? _InkLight.rgb : _InkDark.rgb;
                return float4(ink, 1.0);
            }
            ENDHLSL
        }
    }
}
