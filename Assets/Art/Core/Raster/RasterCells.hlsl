// Shared code of the cell-by-cell raster renderers (RasterDitherCells, RasterPixelCells,
// RasterClayAsciiCells), drawn by RasterCellsRendererFeature in three steps instead of the
// old Full Screen Pass shaders' one: the same formulas, worked once per grid cell.
// Ported from src/renderers.js of raster-game-skill,
// https://github.com/hyun2xyz/raster-game-skill at commit be07fc8e0475634a31b303401facd0dfa9280a9c,
// MIT License, Copyright (c) 2026 hyun2xyz. See docs/third-party.md.
//   sample() lines 73-80: pass 0 (CellAverage), RasterCellBytes of RasterCommon.hlsl, once per cell.
//   the per-cell loops of ditherRenderer 88-95, pixelRenderer 101-125, asciiRenderer 127-171: pass 1 (CellMap).
//   destination.drawImage(..., output.width, output.height) with smoothing off: pass 2 (Expand).
//
// Pass 0 and pass 1 draw into small render textures of the grid's size, one texel per cell.
// A cell texel is addressed by the fragment's own pixel position (SV_Position) when it is
// written and by the same integer coordinates when it is loaded, so cell (x, y) counts rows
// from the top as on the canvas whatever way up the graphics API keeps texture rows.
// The camera colour buffer is read and written as the old shaders do (RasterCommon.hlsl).
#ifndef RASTER_CELLS_INCLUDED
#define RASTER_CELLS_INCLUDED

#include "RasterCommon.hlsl"

// Set by RasterCellsRendererFeature for every pass: xy, the camera colour buffer's size in
// pixels (the old shaders' RasterSourceSize()), and the grid's size in cells, worked out in C#
// with the same gridForWidth formula so the small textures are made at that size.
float4 _RasterSourceSize;
float4 _RasterGridSize;

int2 RasterCellsSourceSize()
{
    return max(int2(1, 1), int2(_RasterSourceSize.xy + 0.5));
}

int2 RasterCellsGridSize()
{
    return max(int2(1, 1), int2(_RasterGridSize.xy + 0.5));
}

// The cell this fragment of a cell texture writes.
int2 RasterCellOf(float4 positionCS)
{
    return int2(floor(positionCS.xy));
}

// One texel of the cell texture bound as _BlitTexture by the pass before.
float4 RasterCellLoad(int2 cell)
{
    return LOAD_TEXTURE2D_X(_BlitTexture, cell);
}

// A cell's bytes, kept in an 8-bit UNorm texture as bytes / 255, which it holds exactly.
float3 RasterCellBytesAt(int2 cell)
{
    return floor(RasterCellLoad(cell).rgb * 255.0 + 0.5);
}

// Pass 0: sample() for one cell, the mean RasterCellBytes reads with the same taps at the
// same places as the old shaders, now once per cell instead of once per output pixel.
float4 RasterCellAverageFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    int2 size = RasterCellsSourceSize();
    int2 grid = RasterCellsGridSize();
    int2 cell = clamp(RasterCellOf(input.positionCS), int2(0, 0), grid - 1);
    float3 bytes = RasterCellBytes(cell, grid, size);
    return float4(bytes / 255.0, 1.0);
}

// Pass 2: the cell an output pixel shows, as the old shaders pick it.
int2 RasterExpandCell(float2 texcoord, out int2 topPixel)
{
    int2 size = RasterCellsSourceSize();
    topPixel = RasterTopPixel(texcoord, size);
    return RasterNearestCell(topPixel, RasterCellsGridSize(), size);
}

#endif
