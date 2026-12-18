// asciiRenderer of raster-game-skill src/renderers.js (lines 22-42, 73-80, 127-171, 173-242),
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c, MIT,
// Copyright (c) 2026 hyun2xyz. Drawn by RasterCellsRendererFeature in three passes:
//   pass 0 CellAverage, sample() (lines 73-80) once per cell into a cols x rows texture;
//   pass 1 CellMap, once per cell: tones[cell] = Math.pow(luminance, 0.86) and the glyph
//     atlas[clamp(round((tone + grain * 0.085) * (atlas.length - 1)))], kept as (tone, index)
//     in a 32-bit float texture so the tone is the same float the old shader worked with;
//   pass 2 Expand, per output pixel: the bilinear tone of interpolationByPixel, the glyph
//     bits of its own cell and its neighbours' (heights), bevel, shadow and colorRamp, read
//     from the cell texture instead of averaging the source again for each of the 3 x 3 cells.
// The material's values are copied from RasterClayAscii.mat, the old Full Screen Pass's material.
Shader "Raster/ClayAsciiCells"
{
    Properties
    {
        [IntRange] _Scale ("Glyph scale (scale)", Range(1, 8)) = 1
        _Relief ("Relief (relief)", Float) = 1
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

        float _Scale;
        float _Relief;

        // One glyph's 3 x 5 bits: the five octal digits of its pattern, top row first.
        #define G(a, b, c, d, e) (((a) << 12) | ((b) << 9) | ((c) << 6) | ((d) << 3) | (e))

        // GLYPHS of renderers.js lines 25-42, already in the order glyphAtlas() sorts them
        // (by ink, the count of set bits; Array.prototype.sort keeps equal ink in table order).
        // The same table as RasterClayAscii.shader.
        static const uint GLYPHS[64] =
        {
            G(0,0,0,0,0), // ' ' ink 0
            G(0,0,0,0,2), // '.' ink 1
            G(0,0,0,2,4), // ',' ink 2
            G(2,2,0,0,0), // "'" ink 2
            G(0,2,0,2,0), // ':' ink 2
            G(0,0,7,0,0), // '-' ink 3
            G(0,0,0,0,7), // '_' ink 3
            G(0,2,0,2,4), // ';' ink 3
            G(2,5,0,0,0), // '^' ink 3
            G(0,0,3,6,0), // '~' ink 4
            G(2,2,2,0,2), // '!' ink 4
            G(0,2,5,2,0), // '*' ink 4
            G(1,1,2,4,4), // '/' ink 5
            G(2,2,2,2,2), // '|' ink 5
            G(2,4,4,4,2), // '(' ink 5
            G(2,1,1,1,2), // ')' ink 5
            G(0,2,7,2,0), // '+' ink 5
            G(0,0,5,5,2), // 'v' ink 5
            G(0,5,2,5,0), // 'x' ink 5
            G(1,0,1,5,2), // 'j' ink 5
            G(0,7,0,7,0), // '=' ink 6
            G(0,3,6,4,4), // 'r' ink 6
            G(0,3,4,4,3), // 'c' ink 6
            G(0,3,4,1,6), // 's' ink 6
            G(0,2,5,5,2), // 'o' ink 6
            G(0,2,6,4,3), // 'e' ink 6
            G(1,1,1,5,2), // 'J' ink 6
            G(2,0,6,2,7), // 'i' ink 7
            G(4,4,4,4,7), // 'L' ink 7
            G(3,4,4,4,3), // 'C' ink 7
            G(7,2,2,2,2), // 'T' ink 7
            G(6,2,2,2,3), // 'l' ink 7
            G(3,2,3,2,2), // 'f' ink 7
            G(0,3,1,3,5), // 'a' ink 7
            G(0,6,5,6,4), // 'p' ink 7
            G(5,1,2,4,5), // '%' ink 7
            G(2,5,2,5,2), // '8' ink 7
            G(0,5,5,5,3), // 'u' ink 8
            G(0,7,2,4,7), // 'z' ink 8
            G(0,6,5,5,5), // 'n' ink 8
            G(2,7,2,2,3), // 't' ink 8
            G(2,5,5,5,2), // 'O' ink 8
            G(3,4,6,1,6), // 'S' ink 8
            G(7,4,6,4,4), // 'F' ink 8
            G(6,5,6,4,4), // 'P' ink 8
            G(4,5,6,5,5), // 'k' ink 9
            G(5,5,2,5,5), // 'X' ink 9
            G(5,5,5,5,2), // 'V' ink 9
            G(3,4,5,5,3), // 'G' ink 9
            G(2,5,2,5,7), // '&' ink 9
            G(2,5,5,6,3), // 'Q' ink 9
            G(2,5,7,4,3), // '@' ink 9
            G(6,5,5,5,6), // 'D' ink 10
            G(2,5,7,5,5), // 'A' ink 10
            G(7,4,6,4,7), // 'E' ink 10
            G(6,5,6,5,6), // 'B' ink 10
            G(6,5,6,5,5), // 'R' ink 10
            G(5,5,5,5,7), // 'U' ink 11
            G(5,5,7,5,5), // 'H' ink 11
            G(5,7,5,5,5), // 'M' ink 11
            G(5,5,5,7,5), // 'W' ink 11
            G(5,7,5,7,5), // '#' ink 12
            G(3,7,6,7,6), // '$' ink 12
            G(5,7,7,7,5), // 'N' ink 13
        };

        static const uint CLAY_COLORS[5] = { 0x160f15u, 0x3d2830u, 0x795048u, 0xba846eu, 0xf8d5a7u };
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

            // grainAt(x, y): Math.imul wraps as uint multiplication does.
            float GrainAt(int x, int y)
            {
                uint seed = ((uint)(x + 101) * 0x9e3779b1u) ^ ((uint)(y + 313) * 0x85ebca6bu);
                seed = (seed ^ (seed >> 15)) * 0xc2b2ae35u;
                seed = seed ^ (seed >> 16);
                // seed / 4294967296 kept below 1: float holds 24 bits, so the low 8 are dropped.
                return (float)(seed >> 8) * (1.0 / 16777216.0);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 cell = clamp(RasterCellOf(input.positionCS), int2(0, 0), RasterCellsGridSize() - 1);
                // tones[cell]; luminance of bytes is never below 0, max() only quiets pow's warning.
                float tone = pow(max(0.0, RasterLuminance(RasterCellBytesAt(cell))), 0.86);
                float grain = GrainAt(cell.x, cell.y) - 0.5;
                int index = clamp(RasterRound((tone + grain * 0.085) * 63.0), 0, 63);
                return float4(tone, (float)index, 0.0, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Expand"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            static int2 sCells;
            static int2 sCellSize;
            static int sScale;

            float ToneAt(int2 cell)
            {
                return RasterCellLoad(cell).r;
            }

            uint GlyphOf(int2 cell)
            {
                return GLYPHS[clamp((int)(RasterCellLoad(cell).g + 0.5), 0, 63)];
            }

            // heights[p]: 1 where the glyph of the pixel's cell has ink. Rows and columns past
            // the 3 x 5 bits (the ${pattern}0 row and the fourth column) stay 0.
            float HeightAt(int2 p)
            {
                int2 cell = int2(uint2(p) / uint2(sCellSize));
                int2 inner = int2(uint2(p - cell * sCellSize) / (uint)sScale);
                if (inner.x >= 3 || inner.y >= 5)
                    return 0.0;
                uint pattern = GlyphOf(cell);
                uint digit = (pattern >> (uint)(3 * (4 - inner.y))) & 7u;
                return (float)((digit >> (uint)(2 - inner.x)) & 1u);
            }

            // interpolationByPixel(length, step, cells) for one pixel: (index, fraction).
            float2 Interpolation(int i, int step, int cells)
            {
                float position = clamp((i + 0.5) / step - 0.5, 0.0, cells - 1);
                float index = floor(position);
                return float2(index, position - index);
            }

            // colorRamp(palette)[i]: 256 steps through the five CLAY_COLORS.
            float3 Ramp(int i)
            {
                float position = i / 255.0 * 4.0;
                int from = (int)floor(position);
                int to = min(from + 1, 4);
                float mix = position - from;
                float3 a = RasterHex(CLAY_COLORS[from]);
                float3 b = RasterHex(CLAY_COLORS[to]);
                return floor(a + (b - a) * mix + 0.5);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 size = RasterCellsSourceSize();
                sScale = max(1, RasterRound(_Scale));
                sCellSize = int2(4, 6) * sScale;
                sCells = RasterCellsGridSize();
                int2 canvas = sCells * sCellSize;
                // drawImage(clay.canvas, 0, 0, output.width, output.height, ...) copies the clay
                // canvas's top-left output-sized part 1:1, so a clay pixel is the output pixel.
                int2 p = RasterTopPixel(input.texcoord, size);

                float2 ix = Interpolation(p.x, sCellSize.x, sCells.x);
                float2 iy = Interpolation(p.y, sCellSize.y, sCells.y);
                int leftCol = (int)ix.x;
                int rightCol = min(leftCol + 1, sCells.x - 1);
                int topRow = (int)iy.x;
                int bottomRow = min(topRow + 1, sCells.y - 1);
                float u = ix.y;
                float t = iy.y;
                float top = ToneAt(int2(leftCol, topRow)) * (1.0 - u) + ToneAt(int2(rightCol, topRow)) * u;
                float bottom = ToneAt(int2(leftCol, bottomRow)) * (1.0 - u) + ToneAt(int2(rightCol, bottomRow)) * u;
                float tone = top * (1.0 - t) + bottom * t;

                float raised = HeightAt(p);
                int left = p.x > 0 ? -1 : 0;
                int right = p.x + 1 < canvas.x ? 1 : 0;
                int up = p.y > 0 ? -1 : 0;
                int down = p.y + 1 < canvas.y ? 1 : 0;
                float slopeX = HeightAt(p + int2(right, 0)) - HeightAt(p + int2(left, 0));
                float slopeY = HeightAt(p + int2(0, down)) - HeightAt(p + int2(0, up));
                float bevel = (slopeX * 0.045 + slopeY * 0.065) * (raised > 0.5 ? 1.0 : 0.35);
                float shadow = HeightAt(p + int2(left, up)) * (1.0 - raised) * 0.075;
                float shade = 0.02 + tone * 0.79 + _Relief * (raised * (0.095 + tone * 0.085) + bevel - shadow);
                return RasterOutput(Ramp(clamp(RasterRound(shade * 255.0), 0, 255)));
            }
            ENDHLSL
        }
    }
}
