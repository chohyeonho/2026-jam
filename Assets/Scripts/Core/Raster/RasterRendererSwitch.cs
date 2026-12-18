using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Core
{
    /// <summary>The three renderers of raster-game-skill, or none of them.</summary>
    public enum RasterMode
    {
        None = 0,
        Dither = 1,
        Pixel = 2,
        ClayAscii = 3,
    }

    /// <summary>
    /// Turns on one of the three raster renderers ported from raster-game-skill
    /// (https://github.com/hyun2xyz/raster-game-skill, MIT), or none: the 1, 2 and 3 keys while
    /// playing, 0 or the same key again for none, or the public methods from a UnityEvent.
    /// Each renderer is a Full Screen Pass Renderer Feature of a URP renderer asset, kept off in
    /// the asset so no other scene gets it; this turns them on only while it is enabled.
    /// By default it drives RasterCellsRendererFeature instead, which draws the same picture
    /// working once per grid cell; the old features stay for comparison (UseCellsFeature off).
    /// </summary>
    public sealed class RasterRendererSwitch : MonoBehaviour
    {
        [Tooltip("The dither renderer's Full Screen Pass Renderer Features, one per URP renderer asset.")]
        [SerializeField] ScriptableRendererFeature[] ditherFeatures = new ScriptableRendererFeature[0];

        [Tooltip("The pixel renderer's Full Screen Pass Renderer Features, one per URP renderer asset.")]
        [SerializeField] ScriptableRendererFeature[] pixelFeatures = new ScriptableRendererFeature[0];

        [Tooltip("The clay ASCII renderer's Full Screen Pass Renderer Features, one per URP renderer asset.")]
        [SerializeField] ScriptableRendererFeature[] clayAsciiFeatures = new ScriptableRendererFeature[0];

        [Tooltip("The cell-by-cell renderer feature (RasterCellsRendererFeature), one per URP renderer asset. Left empty, every one URP has loaded is used.")]
        [SerializeField] RasterCellsRendererFeature[] cellsFeatures = new RasterCellsRendererFeature[0];

        [Tooltip("Draw with the cell-by-cell feature; off, with the old Full Screen Pass features, to compare the two.")]
        [SerializeField] bool useCellsFeature = true;

        [Tooltip("The renderer on when this component is enabled.")]
        [SerializeField] RasterMode startMode = RasterMode.None;

        [Tooltip("Switch with the 1, 2, 3 and 0 keys while playing.")]
        [SerializeField] bool numberKeys = true;

        [Tooltip("Left empty, the pixel renderer draws as the renderer asset sets it. Given, a material of a cell shader (passes CellAverage, CellMap, Expand) the cells feature draws instead on this camera alone, with its own grid width and palette.")]
        [SerializeField] Material pixelOverride;

        RasterMode current = RasterMode.None;

        // How many loaded cells features the last Apply saw, to apply again when URP makes one later.
        int appliedLoadedCount = -1;

        /// <summary>The renderer on now.</summary>
        public RasterMode Current => current;

        /// <summary>This camera's own pixel material for the cells feature, or null for the renderer asset's.</summary>
        public Material PixelOverride => pixelOverride;

        /// <summary>Sets this camera's own pixel material (null for the renderer asset's) and applies the renderer on now again.</summary>
        public void SetPixelOverride(Material material)
        {
            pixelOverride = material;
            Apply(current);
        }

        /// <summary>
        /// Whether the cell-by-cell feature draws (true) or the old Full Screen Pass features do
        /// (false), so the two can be compared on the same frame; the renderer on stays on.
        /// </summary>
        public bool UseCellsFeature
        {
            get => useCellsFeature;
            set
            {
                useCellsFeature = value;
                Apply(current);
            }
        }

        /// <summary>Turns on the dither renderer.</summary>
        public void ShowDither() => Show(RasterMode.Dither);

        /// <summary>Turns on the pixel renderer.</summary>
        public void ShowPixel() => Show(RasterMode.Pixel);

        /// <summary>Turns on the clay ASCII renderer.</summary>
        public void ShowClayAscii() => Show(RasterMode.ClayAscii);

        /// <summary>Turns all three off.</summary>
        public void ShowNone() => Show(RasterMode.None);

        /// <summary>Turns on renderer number 1 (dither), 2 (pixel) or 3 (clay ASCII), or none for 0.</summary>
        public void ShowNumber(int number)
        {
            Show(number >= 1 && number <= 3 ? (RasterMode)number : RasterMode.None);
        }

        /// <summary>Turns on the given renderer and the other two off.</summary>
        public void Show(RasterMode mode)
        {
            current = mode;
            Apply(mode);
        }

        void OnEnable()
        {
            Show(startMode);
        }

        void OnDisable()
        {
            // The old features go off as the asset keeps them; the cells feature goes to Mode None.
            Apply(RasterMode.None);
        }

        void Update()
        {
            // URP makes a renderer's features at its first camera render, after OnEnable: a start
            // mode applied to an empty Loaded list is applied again once the list changes.
            if (startMode != RasterMode.None && RasterCellsRendererFeature.Loaded.Count != appliedLoadedCount)
                Apply(current);
            if (!numberKeys)
                return;
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
                Press(RasterMode.Dither);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
                Press(RasterMode.Pixel);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
                Press(RasterMode.ClayAscii);
            else if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame)
                Show(RasterMode.None);
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
                Press(RasterMode.Dither);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
                Press(RasterMode.Pixel);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
                Press(RasterMode.ClayAscii);
            else if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
                Show(RasterMode.None);
#endif
        }

        // A number key turns its renderer on, or off when it is the one on.
        void Press(RasterMode mode)
        {
            Show(current == mode ? RasterMode.None : mode);
        }

        void Apply(RasterMode mode)
        {
            appliedLoadedCount = RasterCellsRendererFeature.Loaded.Count;
            bool cells = useCellsFeature;
            SetActive(ditherFeatures, !cells && mode == RasterMode.Dither);
            SetActive(pixelFeatures, !cells && mode == RasterMode.Pixel);
            SetActive(clayAsciiFeatures, !cells && mode == RasterMode.ClayAscii);

            IReadOnlyList<RasterCellsRendererFeature> features =
                cellsFeatures != null && cellsFeatures.Length > 0 ? cellsFeatures : RasterCellsRendererFeature.Loaded;
            for (int i = 0; i < features.Count; i++)
            {
                RasterCellsRendererFeature feature = features[i];
                if (feature == null)
                    continue;
                // Off is Mode None, which AddRenderPasses skips, never SetActive(false): turning the
                // feature off with SetActive left the picture gone until it was set active again (428f).
                bool on = cells && mode != RasterMode.None;
                feature.Mode = on ? mode : RasterMode.None;
                if (on && !feature.isActive)
                    feature.SetActive(true);
            }
        }

        static void SetActive(ScriptableRendererFeature[] features, bool active)
        {
            if (features == null)
                return;
            foreach (ScriptableRendererFeature feature in features)
            {
                if (feature != null)
                    feature.SetActive(active);
            }
        }
    }
}
