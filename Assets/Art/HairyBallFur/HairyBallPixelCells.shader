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
                float3 weight = float3(2.0, 3.0, 1.0);
                float3 first = RasterHex(HAIRY_PALETTE[0]);
                float3 second = first;
                float best = 3.402823466e+38;
                float next = 3.402823466e+38;
                [loop] for (int i = 0; i < 14; i++)
                {
                    float3 color = RasterHex(HAIRY_PALETTE[i]);
                    float3 d = bytes - color;
                    float distance = dot(d * d, weight);
                    // The cheek pink (the last colour) lies near the fur orange F28B53, differing in blue alone,
                    // so it was the second nearest colour of most orange cells and the dither sowed pink dots
                    // over the fur. It is a candidate only for a cell that is nearly the cheek pink itself.
                    if (i == 13 && distance > HAIRY_CHEEK_NEAR) distance = 3.402823466e+38;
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
