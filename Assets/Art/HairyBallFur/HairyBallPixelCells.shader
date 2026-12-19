// The pixel renderer of HairyBallSandbox alone: RasterPixelCells.shader (Assets/Art/Core/Raster,
// ported from raster-game-skill, https://github.com/hyun2xyz/raster-game-skill at
// be07fc8e0475634a31b303401facd0dfa9280a9c, MIT, Copyright (c) 2026 hyun2xyz) with the scene's own
// orange and purple palette in place of PIXEL_PALETTE, and an ordered dither between the two
// nearest palette colours so a tone between two of them shows as mixed dots.
// Drawn by RasterCellsRendererFeature on the camera whose RasterRendererSwitch names
// HairyBallPixel.mat as its pixel override; every other camera keeps RasterPixelCells.
Shader "Raster/HairyBallPixelCells"
{
    Properties
    {
        _GridWidth ("Grid width in cells (width)", Float) = 240
        _Dither ("Ordered dither between the two nearest colours (0 off, 1 full)", Range(0, 1)) = 1
        _Matte ("Matte (#101325)", Color) = (0.0627451, 0.0745098, 0.14509805, 1)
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
        #include "Assets/Art/Core/Raster/RasterCells.hlsl"

        float _GridWidth;
        float _Dither;
        // A palette handed in by the scene's settings (HairyBallLook.Apply): when _HairyPixelCount is above 0 its
        // colours (sRGB, 0 to 1) stand in for the seven fur colours of HAIRY_PALETTE, and the other seven stay.
        // A colour whose w is 1 is a candidate only for a cell nearly that colour, as the cheek pink is.
        float4 _HairyPixelPalette[16];
        float _HairyPixelCount;
        // The palette a cell of the backdrop alone is tinted toward (HairyBallSettings.backdropRamp), apart from the fur's:
        // the room goes a dark, muted purple, darker than the fur's purple. With _HairyBackdropCount 0 such a cell uses HAIRY_PALETTE.
        float4 _HairyBackdropPalette[16];
        float _HairyBackdropCount;
        // Global, not a material property: how far a cell of the backdrop alone goes toward its palette colour.
        float _HairyBackdropTint;

        // Light FFE09B FFBC72, orange F28B53 D85D45, shade A13F50 653149, rising hair 301F32,
        // background 101325 1A2035, comb 74D9F5 318BD1 244378, white, cheek F28B9B.
        static const uint HAIRY_PALETTE[14] =
        {
            0xffe09bu, 0xffbc72u, 0xf28b53u, 0xd85d45u, 0xa13f50u,
            0x653149u, 0x301f32u, 0x101325u, 0x1a2035u, 0x74d9f5u,
            0x318bd1u, 0x244378u, 0xffffffu, 0xf28b9bu,
        };

        // How near a cell must lie to the cheek pink, in the weighted squared byte distance of the palette
        // choice, for the pink to be a candidate at all: 30 bytes of blue. The fur orange lies 72 away.
        static const float HAIRY_CHEEK_NEAR = 900.0;

        // The 4 x 4 Bayer matrix, by cell.
        static const float HAIRY_BAYER[16] =
        {
            0.0, 8.0, 2.0, 10.0,
            12.0, 4.0, 14.0, 6.0,
            3.0, 11.0, 1.0, 9.0,
            15.0, 7.0, 13.0, 5.0,
        };
        ENDHLSL

        Pass
        {
            Name "CellAverage"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            // RasterCellAverageFrag (RasterCells.hlsl) with the cell's largest alpha kept beside its mean colour.
            // The backdrop plate (BallBackdrop.shader, _KeepColor on) writes alpha 0 and everything drawn over it
            // writes more, so a cell whose alpha is 0 holds the backdrop alone.
            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 size = RasterCellsSourceSize();
                int2 grid = RasterCellsGridSize();
                int2 cell = clamp(RasterCellOf(input.positionCS), int2(0, 0), grid - 1);
                float3 bytes = RasterCellBytes(cell, grid, size);
                float2 perCell = float2(size) / float2(grid);
                int2 first = clamp(int2(ceil(float2(cell) * perCell - 0.5)), int2(0, 0), size - 1);
                int2 last = clamp(int2(ceil(float2(cell + 1) * perCell - 0.5)) - 1, first, size - 1);
                int2 count = last - first + 1;
                int2 stride = max(int2(1, 1), int2((uint2(count) + RASTER_MAX_TAPS - 1) / RASTER_MAX_TAPS));
                // A cell that holds both the backdrop (alpha 0) and something drawn over it (alpha above 0) is not
                // averaged across the two, since the mix of the room's pink with the fur lands on a palette colour
                // neither has (pink dots along the outline). The side with more pixels takes the cell: its mean
                // alone is the cell's colour, and the cell counts as backdrop (mark 0) or as drawn over (mark 1).
                float3 overSum = 0.0;
                float3 backSum = 0.0;
                float overCount = 0.0;
                float backCount = 0.0;
                [loop] for (int y = first.y; y <= last.y; y += stride.y)
                {
                    [loop] for (int x = first.x; x <= last.x; x += stride.x)
                    {
                        int2 p = int2(x, y);
                        if (RasterRowZeroIsBottom())
                            p.y = size.y - 1 - p.y;
                        float4 c = LOAD_TEXTURE2D_X(_BlitTexture, p);
                        float3 srgb = saturate(c.rgb);
        #if !defined(UNITY_COLORSPACE_GAMMA)
                        srgb = LinearToSRGB(srgb);
        #endif
                        if (c.a > 0.5 / 255.0)
                        {
                            overSum += srgb;
                            overCount += 1.0;
                        }
                        else
                        {
                            backSum += srgb;
                            backCount += 1.0;
                        }
                    }
                }
                // The matte under the picture's alpha, or a cell of one side alone: the plain mean, as before.
                if (_MatteFromAlpha > 0.5 || backCount < 0.5)
                    return float4(bytes / 255.0, 1.0);
                if (overCount < 0.5)
                    return float4(bytes / 255.0, 0.0);
                if (overCount >= backCount)
                    return float4(floor(overSum / overCount * 255.0 + 0.5) / 255.0, 1.0);
                return float4(floor(backSum / backCount * 255.0 + 0.5) / 255.0, 0.0);
            }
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
                // A cell of the backdrop alone (alpha 0 in every source pixel) keeps its mean colour: no palette.
                // _HairyBackdropTint (0 to 1, the warp level, set by BallBackdropWarp.cs) mixes the palette colour, dither and all, into it.
                bool backdropAlone = RasterCellLoad(cell).a < 0.5 / 255.0;
                float tint = saturate(_HairyBackdropTint);
                if (backdropAlone && tint <= 0.0)
                    return float4(bytes / 255.0, 1.0);
                float3 weight = float3(2.0, 3.0, 1.0);
                float3 first = RasterHex(HAIRY_PALETTE[0]);
                float3 second = first;
                float best = 3.402823466e+38;
                float next = 3.402823466e+38;
                int handed = (int)((backdropAlone ? _HairyBackdropCount : _HairyPixelCount) + 0.5);
                [loop] for (int i = 0; i < 23; i++)
                {
                    // Slots 0 to 15 are the handed palette, 16 to 22 the last seven of HAIRY_PALETTE (background,
                    // comb, white, cheek); with none handed, slots 0 to 13 are HAIRY_PALETTE as before.
                    float3 color = 0.0;
                    bool nearOnly = false;
                    if (handed > 0)
                    {
                        if (i < 16)
                        {
                            if (i >= handed) continue;
                            float4 slotColor = backdropAlone ? _HairyBackdropPalette[i] : _HairyPixelPalette[i];
                            color = floor(slotColor.rgb * 255.0 + 0.5);
                            nearOnly = slotColor.a > 0.5;
                        }
                        else
                        {
                            color = RasterHex(HAIRY_PALETTE[i - 9]);
                            nearOnly = i == 22;
                        }
                    }
                    else
                    {
                        if (i >= 14) continue;
                        color = RasterHex(HAIRY_PALETTE[i]);
                        nearOnly = i == 13;
                    }
                    float3 d = bytes - color;
                    float distance = dot(d * d, weight);
                    // The cheek pink (the last colour) lies near the fur orange F28B53, differing in blue alone,
                    // so it was the second nearest colour of most orange cells and the dither sowed pink dots
                    // over the fur. It is a candidate only for a cell that is nearly the cheek pink itself.
                    if (nearOnly && distance > HAIRY_CHEEK_NEAR) distance = 3.402823466e+38;
                    if (distance < best)
                    {
                        next = best;
                        second = first;
                        best = distance;
                        first = color;
                    }
                    else if (distance < next)
                    {
                        next = distance;
                        second = color;
                    }
                }
                // How far the cell lies from the nearest colour toward the second, 0 to 0.5,
                // against the cell's Bayer limit: the nearer the middle, the more cells take the second.
                float3 axis = second - first;
                float span = dot(axis * axis, weight);
                float along = span > 0.0 ? saturate(dot((bytes - first) * axis, weight) / span) : 0.0;
                int slot = (cell.y % 4) * 4 + (cell.x % 4);
                float limit = lerp(1.0, (HAIRY_BAYER[slot] + 0.5) / 16.0, saturate(_Dither));
                float3 choice = along > limit ? second : first;
                // A backdrop cell goes from its own colour toward the palette colour by the warp level, with no step.
                if (backdropAlone) choice = floor(lerp(bytes, choice, tint) + 0.5);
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
