// Shared code of the three raster renderers (RasterDither, RasterPixel, RasterClayAscii).
// Ported line by line from src/renderers.js of raster-game-skill,
// https://github.com/hyun2xyz/raster-game-skill at commit be07fc8e0475634a31b303401facd0dfa9280a9c,
// MIT License, Copyright (c) 2026 hyun2xyz. See docs/third-party.md.
//
// The original works on a 2D canvas: it draws the game picture smoothed into a small grid,
// reads the grid back as sRGB bytes (getImageData), maps each cell to a colour and draws the
// grid back over the whole output with smoothing off. Here each output pixel works out the
// cell it shows and the colour of that cell from the camera colour buffer URP's
// Full Screen Pass Renderer Feature hands in as _BlitTexture.
#ifndef RASTER_COMMON_INCLUDED
#define RASTER_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

// The most source pixels one box average reads along an axis; a larger cell is read every few pixels.
#define RASTER_MAX_TAPS 32

float4 _Matte;
float _MatteFromAlpha;

// Size of the camera colour buffer in pixels.
int2 RasterSourceSize()
{
    return max(int2(1, 1), int2(_ScaledScreenParams.xy + 0.5));
}

// Whether row 0 of the colour buffer holds the bottom of the picture. The canvas counts rows
// from the top, so every grid, Bayer row and glyph row here is counted from the top as well.
bool RasterRowZeroIsBottom()
{
#if UNITY_UV_STARTS_AT_TOP
    return _ProjectionParams.x < 0.0;
#else
    return true;
#endif
}

// Math.round: halves go up.
int RasterRound(float value)
{
    return (int)floor(value + 0.5);
}

// renderers.js rgb(hex): a 0xRRGGBB constant as bytes.
float3 RasterHex(uint hex)
{
    return float3((hex >> 16) & 255u, (hex >> 8) & 255u, hex & 255u);
}

// The output pixel this fragment writes, counted from the top-left as on the canvas.
int2 RasterTopPixel(float2 texcoord, int2 size)
{
    int2 p = clamp(int2(floor(texcoord * float2(size))), int2(0, 0), size - 1);
    if (RasterRowZeroIsBottom())
        p.y = size.y - 1 - p.y;
    return p;
}

// One source pixel, counted from the top-left, as sRGB values in 0..1, the space the canvas works in.
float3 RasterLoadSRGB(int2 topPixel, int2 size)
{
    int2 p = clamp(topPixel, int2(0, 0), size - 1);
    if (RasterRowZeroIsBottom())
        p.y = size.y - 1 - p.y;
    float4 c = LOAD_TEXTURE2D_X(_BlitTexture, p);
    float3 srgb = saturate(c.rgb);
    float3 matte = _Matte.rgb;
#if !defined(UNITY_COLORSPACE_GAMMA)
    srgb = LinearToSRGB(srgb);
    matte = LinearToSRGB(matte);
#endif
    // sample(): the canvas is filled with the matte, then the picture is drawn over it.
    // Unity's camera picture is opaque, so its alpha is used only when asked for.
    if (_MatteFromAlpha > 0.5)
        srgb = lerp(matte, srgb, saturate(c.a));
    return srgb;
}

// gridForWidth(output, requestedWidth).
int2 RasterGridForWidth(int2 size, float requestedWidth)
{
    int w = max(1, min(size.x, RasterRound(requestedWidth)));
    int h = max(1, RasterRound(w * (float)size.y / (float)size.x));
    return int2(w, h);
}

// The grid cell an output pixel shows when the grid is drawn over the output with
// imageSmoothingEnabled = false: the nearest cell to the pixel's centre.
int2 RasterNearestCell(int2 topPixel, int2 gridSize, int2 size)
{
    int2 cell = int2(floor((float2(topPixel) + 0.5) * float2(gridSize) / float2(size)));
    return clamp(cell, int2(0, 0), gridSize - 1);
}

// sample(): the whole source drawn smoothed into a gridSize canvas, then read back with
// getImageData as bytes. Cell is the mean of the source pixels whose centres fall in it.
float3 RasterCellBytes(int2 cell, int2 gridSize, int2 size)
{
    float2 perCell = float2(size) / float2(gridSize);
    int2 first = clamp(int2(ceil(float2(cell) * perCell - 0.5)), int2(0, 0), size - 1);
    int2 last = clamp(int2(ceil(float2(cell + 1) * perCell - 0.5)) - 1, first, size - 1);
    int2 count = last - first + 1;
    int2 stride = max(int2(1, 1), int2((uint2(count) + RASTER_MAX_TAPS - 1) / RASTER_MAX_TAPS));
    float3 sum = 0.0;
    float taken = 0.0;
    [loop] for (int y = first.y; y <= last.y; y += stride.y)
    {
        [loop] for (int x = first.x; x <= last.x; x += stride.x)
        {
            sum += RasterLoadSRGB(int2(x, y), size);
            taken += 1.0;
        }
    }
    return floor(sum / taken * 255.0 + 0.5);
}

// luminance(pixels, i).
float RasterLuminance(float3 bytes)
{
    return (0.2126 * bytes.r + 0.7152 * bytes.g + 0.0722 * bytes.b) / 255.0;
}

// writeRGB(): bytes written to the output, turned into the colour buffer's space.
float4 RasterOutput(float3 bytes)
{
    float3 c = bytes / 255.0;
#if !defined(UNITY_COLORSPACE_GAMMA)
    c = SRGBToLinear(c);
#endif
    return float4(c, 1.0);
}

#endif
