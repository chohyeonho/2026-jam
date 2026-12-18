using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace BeforeJam.Core
{
    /// <summary>
    /// 코드로 만드는 작은 소리 설정 창. 막대 셋(전체, 배경음, 효과음).
    /// F2로 열고 닫는다. 다른 UI(일시 정지 메뉴 등)에서는 SoundSettingsPanel.Open() / Close() / Toggle()을 부른다.
    /// SoundManager가 같은 물체에 붙인다.
    /// </summary>
    public sealed class SoundSettingsPanel : MonoBehaviour
    {
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        static TMP_FontAsset cachedFont;
        static bool fontSearched;

        GameObject root;
        Slider masterSlider;
        Slider bgmSlider;
        Slider sfxSlider;
        TextMeshProUGUI masterValue;
        TextMeshProUGUI bgmValue;
        TextMeshProUGUI sfxValue;
        GameObject ownEventSystem;
        float lastPreviewTime = -10f;

        public static bool IsOpen
        {
            get
            {
                var p = Find();
                return p != null && p.root != null && p.root.activeSelf;
            }
        }

        public static void Open()
        {
            var p = Find();
            if (p != null)
            {
                p.SetOpen(true);
            }
        }

        public static void Close()
        {
            var p = Find();
            if (p != null)
            {
                p.SetOpen(false);
            }
        }

        public static void Toggle()
        {
            var p = Find();
            if (p != null)
            {
                p.SetOpen(!IsOpen);
            }
        }

        static SoundSettingsPanel Find()
        {
            var m = SoundManager.Instance;
            return m != null ? m.GetComponent<SoundSettingsPanel>() : null;
        }

        void Update()
        {
            if (ToggleKeyPressed())
            {
                Toggle();
            }
        }

        static bool ToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard.f2Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F2);
#else
            return false;
#endif
        }

        void SetOpen(bool open)
        {
            if (open && root == null)
            {
                Build();
            }

            if (root == null)
            {
                return;
            }

            if (open)
            {
                Refresh();
                EnsureEventSystem();
            }
            else
            {
                SoundManager.SaveVolumes();
                if (ownEventSystem != null)
                {
                    Destroy(ownEventSystem);
                    ownEventSystem = null;
                }
            }

            root.SetActive(open);
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            ownEventSystem = new GameObject("SoundSettingsEventSystem");
            ownEventSystem.transform.SetParent(transform, false);
            ownEventSystem.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            ownEventSystem.AddComponent<InputSystemUIInputModule>();
#else
            ownEventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        void Refresh()
        {
            SetRow(masterSlider, masterValue, SoundManager.GetVolume(SoundChannel.Master));
            SetRow(bgmSlider, bgmValue, SoundManager.GetVolume(SoundChannel.Bgm));
            SetRow(sfxSlider, sfxValue, SoundManager.GetVolume(SoundChannel.Sfx));
        }

        static void SetRow(Slider slider, TextMeshProUGUI value, float volume)
        {
            slider.SetValueWithoutNotify(volume);
            value.text = Percent(volume);
        }

        static string Percent(float volume)
        {
            return Mathf.RoundToInt(volume * 100f) + "%";
        }

        // ---------- 만들기 ----------

        void Build()
        {
            root = new GameObject("SoundSettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;

            var dim = MakeRect("Dim", root.transform, Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var window = MakeRect("Window", root.transform, new Vector2(760f, 460f), Vector2.zero);
            window.gameObject.AddComponent<Image>().color = new Color(0.10f, 0.10f, 0.14f, 0.96f);

            MakeText("Title", window, "소리 설정", 44f, new Vector2(680f, 70f), new Vector2(0f, 170f), TextAlignmentOptions.Center);

            masterSlider = MakeRow(window, "전체", 80f, SoundChannel.Master, out masterValue);
            bgmSlider = MakeRow(window, "배경음", -10f, SoundChannel.Bgm, out bgmValue);
            sfxSlider = MakeRow(window, "효과음", -100f, SoundChannel.Sfx, out sfxValue);

            MakeText("Hint", window, "F2로 닫기", 24f, new Vector2(680f, 40f), new Vector2(0f, -185f), TextAlignmentOptions.Center)
                .color = new Color(1f, 1f, 1f, 0.6f);

            root.SetActive(false);
        }

        Slider MakeRow(RectTransform parent, string label, float y, SoundChannel channel, out TextMeshProUGUI valueText)
        {
            MakeText(label + "Label", parent, label, 32f, new Vector2(160f, 50f), new Vector2(-250f, y), TextAlignmentOptions.MidlineLeft);

            var sliderGo = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderGo.name = label + "Slider";
            var rect = sliderGo.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(400f, 36f);
            rect.anchoredPosition = new Vector2(30f, y);
            Tint(sliderGo.transform, "Background", new Color(0.25f, 0.25f, 0.32f, 1f));
            Tint(sliderGo.transform, "Fill Area/Fill", new Color(0.55f, 0.80f, 1f, 1f));
            Tint(sliderGo.transform, "Handle Slide Area/Handle", Color.white);

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            var value = MakeText(label + "Value", parent, Percent(1f), 30f, new Vector2(120f, 50f), new Vector2(305f, y), TextAlignmentOptions.MidlineRight);
            valueText = value;
            slider.onValueChanged.AddListener(v =>
            {
                SoundManager.SetVolume(channel, v);
                value.text = Percent(v);
                if (channel != SoundChannel.Bgm && Time.unscaledTime - lastPreviewTime > 0.15f)
                {
                    lastPreviewTime = Time.unscaledTime;
                    SoundManager.PlayPreviewSfx();
                }
            });
            return slider;
        }

        static void Tint(Transform sliderRoot, string path, Color color)
        {
            var child = sliderRoot.Find(path);
            if (child == null)
            {
                return;
            }

            var image = child.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        static RectTransform MakeRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        static TextMeshProUGUI MakeText(string name, Transform parent, string text, float size, Vector2 box, Vector2 position, TextAlignmentOptions alignment)
        {
            var rect = MakeRect(name, parent, box, position);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            var font = FindFont();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>Galmuri11 글꼴(TMP 기본 글꼴이 그것이면 그것, 아니면 Resources에서 이름으로), 없으면 TMP 기본 글꼴.</summary>
        static TMP_FontAsset FindFont()
        {
            if (fontSearched)
            {
                return cachedFont;
            }

            fontSearched = true;
            var fallback = TMP_Settings.defaultFontAsset;
            if (fallback != null && fallback.name.Contains("Galmuri11"))
            {
                cachedFont = fallback;
                return cachedFont;
            }

            foreach (var candidate in Resources.LoadAll<TMP_FontAsset>(string.Empty))
            {
                if (candidate != null && candidate.name.Contains("Galmuri11"))
                {
                    cachedFont = candidate;
                    return cachedFont;
                }
            }

            cachedFont = fallback;
            return cachedFont;
        }
    }
}
