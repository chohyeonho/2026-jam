// The three renderers of raster-game-skill src/renderers.js, worked once per grid cell.
// https://github.com/hyun2xyz/raster-game-skill at be07fc8e0475634a31b303401facd0dfa9280a9c,
// MIT License, Copyright (c) 2026 hyun2xyz. See docs/third-party.md.
//   gridForWidth, lines 60-64: GridForWidth below, the dither (432) and pixel (144) grids.
//   asciiRenderer cols and rows, lines 127-171: ClayCells below, ceil(size / (4, 6) * scale).
//   sample(), lines 73-80: pass 0 (CellAverage) into a grid-sized texture, once per cell.
//   the per-cell loops of ditherRenderer 88-95, pixelRenderer 101-125, asciiRenderer 127-171:
//     pass 1 (CellMap) into a second grid-sized texture, once per cell.
//   destination.drawImage(..., output.width, output.height), lines 97, 124 and 173-242:
//     pass 2 (Expand) into the camera colour, nearest cell, and for clay the glyph bits per pixel.
// The old Full Screen Pass Renderer Features (RasterDither.shader, RasterPixel.shader,
// RasterClayAscii.shader) are kept beside this one, off, so the two can be compared.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Core
{
    /// <summary>
    /// One renderer feature for the three raster renderers, which shrinks the camera picture to
    /// the grid once, works the palette, the dither limit or the glyph and tone once per cell, and
    /// draws the cells back over the screen nearest-neighbour. The values of each renderer, such as
    /// the grid width and the inks, are read from the old Full Screen Pass's material.
    /// Kept off in the renderer asset; RasterRendererSwitch turns it on.
    /// </summary>
    public sealed class RasterCellsRendererFeature : ScriptableRendererFeature
    {
        [Tooltip("The renderer drawn while this feature is on.")]
        [SerializeField] RasterMode mode = RasterMode.Dither;

        [Tooltip("Raster/DitherCells.")]
        [SerializeField] Shader ditherShader;

        [Tooltip("Raster/PixelCells.")]
        [SerializeField] Shader pixelShader;

        [Tooltip("Raster/ClayAsciiCells.")]
        [SerializeField] Shader clayAsciiShader;

        [Tooltip("The dither renderer's values: RasterDither.mat of the old Full Screen Pass.")]
        [SerializeField] Material ditherSettings;

        [Tooltip("The pixel renderer's values: RasterPixel.mat of the old Full Screen Pass.")]
        [SerializeField] Material pixelSettings;

        [Tooltip("The clay ASCII renderer's values: RasterClayAscii.mat of the old Full Screen Pass.")]
        [SerializeField] Material clayAsciiSettings;

        static readonly List<RasterCellsRendererFeature> loaded = new List<RasterCellsRendererFeature>();

        Material ditherMaterial;
        Material pixelMaterial;
        Material clayAsciiMaterial;
        RasterCellsPass pass;

        /// <summary>The features of the renderers URP has made, for a switch that names none.</summary>
        public static IReadOnlyList<RasterCellsRendererFeature> Loaded => loaded;

        /// <summary>The renderer drawn while this feature is on.</summary>
        public RasterMode Mode
        {
            get => mode;
            set => mode = value;
        }

        public override void Create()
        {
            if (!loaded.Contains(this))
                loaded.Add(this);
            pass = new RasterCellsPass
            {
                // Where the old Full Screen Passes stood (injectionPoint 600).
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing,
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (mode == RasterMode.None || pass == null)
                return;
            CameraType cameraType = renderingData.cameraData.cameraType;
            if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection)
                return;
            // A camera whose RasterRendererSwitch names a pixel material of its own draws with it,
            // its grid width and palette, and every other camera as the renderer asset sets it.
            Material material = mode == RasterMode.Pixel ? PixelOverrideOf(renderingData.cameraData.camera) : null;
            if (material == null)
                material = MaterialFor(mode);
            if (material == null)
                return;
            pass.Setup(mode, material);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            loaded.Remove(this);
            CoreUtils.Destroy(ditherMaterial);
            CoreUtils.Destroy(pixelMaterial);
            CoreUtils.Destroy(clayAsciiMaterial);
            ditherMaterial = null;
            pixelMaterial = null;
            clayAsciiMaterial = null;
        }

        static Material PixelOverrideOf(Camera camera)
        {
            if (camera == null || !camera.TryGetComponent(out RasterRendererSwitch rasterSwitch))
                return null;
            return rasterSwitch.isActiveAndEnabled ? rasterSwitch.PixelOverride : null;
        }

        Material MaterialFor(RasterMode which)
        {
            switch (which)
            {
                case RasterMode.Dither:
                    return Prepare(ref ditherMaterial, ditherShader, ditherSettings);
                case RasterMode.Pixel:
                    return Prepare(ref pixelMaterial, pixelShader, pixelSettings);
                case RasterMode.ClayAscii:
                    return Prepare(ref clayAsciiMaterial, clayAsciiShader, clayAsciiSettings);
                default:
                    return null;
            }
        }

        // The material of the cell shader, with every value of the old material copied over each
        // frame, so the old material stays the one place the renderer's values are set.
        static Material Prepare(ref Material material, Shader shader, Material settings)
        {
            if (shader == null)
                return null;
            if (material == null || material.shader != shader)
            {
                CoreUtils.Destroy(material);
                material = CoreUtils.CreateEngineMaterial(shader);
            }
            if (settings != null)
                material.CopyPropertiesFromMaterial(settings);
            return material;
        }

        /// <summary>
        /// The three passes: cell average and cell map into two small textures of the grid's
        /// size, then the expand back into the camera colour.
        /// </summary>
        sealed class RasterCellsPass : ScriptableRenderPass
        {
            const int CellAveragePass = 0;
            const int CellMapPass = 1;
            const int ExpandPass = 2;

            static readonly int SourceSizeId = Shader.PropertyToID("_RasterSourceSize");
            static readonly int GridSizeId = Shader.PropertyToID("_RasterGridSize");
            static readonly int GridWidthId = Shader.PropertyToID("_GridWidth");
            static readonly int ScaleId = Shader.PropertyToID("_Scale");

            RasterMode mode;
            Material material;
            static bool warnedHalfTone;

            sealed class PassData
            {
                public TextureHandle source;
                public Material material;
                public int pass;
                public Vector4 sourceSize;
                public Vector4 gridSize;
            }

            public RasterCellsPass()
            {
                profilingSampler = new ProfilingSampler("Raster Cells");
                // The camera colour is read and written as a texture, never the back buffer.
                requiresIntermediateTexture = true;
            }

            public void Setup(RasterMode drawn, Material drawnWith)
            {
                mode = drawn;
                material = drawnWith;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (material == null)
                    return;
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer)
                    return;
                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
                RenderTextureDescriptor target = cameraData.cameraTargetDescriptor;
                Vector2Int size = new Vector2Int(Mathf.Max(1, target.width), Mathf.Max(1, target.height));
                Vector2Int grid = mode == RasterMode.ClayAscii
                    ? ClayCells(size, material.GetFloat(ScaleId))
                    : GridForWidth(size, material.GetFloat(GridWidthId));

                GraphicsFormat mapFormat = GraphicsFormat.R8G8B8A8_UNorm;
                if (mode == RasterMode.ClayAscii)
                    mapFormat = ToneFormat();

                TextureHandle color = resources.activeColorTexture;
                TextureHandle cells = CellTexture(renderGraph, grid, GraphicsFormat.R8G8B8A8_UNorm, "_RasterCellBytes");
                TextureHandle mapped = CellTexture(renderGraph, grid, mapFormat, "_RasterCellMap");
                Vector4 sourceSize = new Vector4(size.x, size.y, 0f, 0f);
                Vector4 gridSize = new Vector4(grid.x, grid.y, 0f, 0f);

                AddPass(renderGraph, "Raster Cell Average", color, cells, CellAveragePass, sourceSize, gridSize);
                AddPass(renderGraph, "Raster Cell Map", cells, mapped, CellMapPass, sourceSize, gridSize);
                AddPass(renderGraph, "Raster Expand", mapped, color, ExpandPass, sourceSize, gridSize);
            }

            void AddPass(RenderGraph renderGraph, string name, TextureHandle source, TextureHandle destination,
                int shaderPass, Vector4 sourceSize, Vector4 gridSize)
            {
                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(name, out PassData data, profilingSampler))
                {
                    data.source = source;
                    data.material = material;
                    data.pass = shaderPass;
                    data.sourceSize = sourceSize;
                    data.gridSize = gridSize;
                    builder.UseTexture(source, AccessFlags.Read);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderFunc((PassData passData, RasterGraphContext context) => Execute(passData, context));
                }
            }

            static void Execute(PassData data, RasterGraphContext context)
            {
                context.cmd.SetGlobalVector(SourceSizeId, data.sourceSize);
                context.cmd.SetGlobalVector(GridSizeId, data.gridSize);
                Blitter.BlitTexture(context.cmd, data.source, new Vector4(1f, 1f, 0f, 0f), data.material, data.pass);
            }

            static TextureHandle CellTexture(RenderGraph renderGraph, Vector2Int grid, GraphicsFormat format, string name)
            {
                RenderTextureDescriptor descriptor = new RenderTextureDescriptor(grid.x, grid.y, format, 0)
                {
                    msaaSamples = 1,
                    useMipMap = false,
                    autoGenerateMips = false,
                };
                return UniversalRenderer.CreateRenderGraphTexture(renderGraph, descriptor, name, false,
                    FilterMode.Point, TextureWrapMode.Clamp);
            }

            // The clay tone is kept as a 32-bit float, the float the old shader worked with; a
            // device that cannot draw into one gets half floats, whose tones may differ a little.
            static GraphicsFormat ToneFormat()
            {
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R32G32_SFloat, GraphicsFormatUsage.Render))
                    return GraphicsFormat.R32G32_SFloat;
                if (SystemInfo.IsFormatSupported(GraphicsFormat.R32G32B32A32_SFloat, GraphicsFormatUsage.Render))
                    return GraphicsFormat.R32G32B32A32_SFloat;
                if (!warnedHalfTone)
                {
                    warnedHalfTone = true;
                    Debug.LogWarning("Raster Cells: this device cannot draw into a 32-bit float texture, so the clay ASCII tones are kept as half floats and may differ a little from the original.");
                }
                return GraphicsFormat.R16G16B16A16_SFloat;
            }

            // Math.round: halves go up, as RasterRound in RasterCommon.hlsl.
            static int Round(float value)
            {
                return (int)Mathf.Floor(value + 0.5f);
            }

            // gridForWidth(output, requestedWidth), renderers.js lines 60-64, as RasterGridForWidth.
            static Vector2Int GridForWidth(Vector2Int size, float requestedWidth)
            {
                int w = Mathf.Max(1, Mathf.Min(size.x, Round(requestedWidth)));
                int h = Mathf.Max(1, Round(w * (float)size.y / (float)size.x));
                return new Vector2Int(w, h);
            }

            // asciiRenderer's cols and rows: ceil(output / cell), the cell 4 x 6 glyph pixels times scale.
            static Vector2Int ClayCells(Vector2Int size, float scale)
            {
                int s = Mathf.Max(1, Round(scale));
                int cellWidth = 4 * s;
                int cellHeight = 6 * s;
                return new Vector2Int((size.x + cellWidth - 1) / cellWidth, (size.y + cellHeight - 1) / cellHeight);
            }
        }
    }
}
