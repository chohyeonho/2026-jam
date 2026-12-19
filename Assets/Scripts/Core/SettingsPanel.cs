using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BeforeJam.Core
{
    /// <summary>
    /// 설정 창. 코드로 만든다(1920x1080 기준). 화면 왼쪽의 어두운 판 위에 제목 '설정',
    /// 슬라이드 셋(전체 소리, 배경음, 효과음. 0~200%, 100% 가 막대 한가운데), '전체 화면' 토글과 그 옆의 안내 글 'F: 전체 화면', '닫기' 단추.
    /// 판은 메인화면의 제목 끝까지 덮는다(너비 BoardWidth).
    /// 슬라이드를 움직이면 곧바로 GameSettings 에 쓴다. 토글은 GameSettings.IsFullscreen 을 보이고 SetFullscreen 을 부른다.
    /// GameSettings.Changed 를 들어 단축키로 화면 모드가 바뀌어도 같은 상태를 보인다.
    /// 닫을 때 GameSettings.Save 를 부른다. Esc 로는 닫히지 않는다.
    /// 글꼴은 메인화면과 같은 FadePauseSettings 의 제목 글꼴이다.
    /// SettingsPanel.Open() 으로 열고 Close() 로 닫는다. 떠 있는 동안 뒤의 화면은 눌리지 않는다.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        const int SortingOrder = 20100; // 메인화면(20000) 위

        // 판의 너비. 왼쪽 변이 x 100 이라 오른쪽 변은 x 950: 메인화면 제목의 끝(x 940 쯤)까지 덮고, 그림의 고양이(x 950 부터)는 덮지 않는다.
        const float BoardWidth = 850f;

        // 전체 화면을 켜고 끄는 키의 이름. 안내 글에만 쓴다. 키를 듣는 쪽(GameSettingsRunner)에 키 상수가 생기면 그것에서 읽는다.
        const string FullscreenKeyName = "F";

        static readonly Color CreamColor = new Color(1f, 0.95f, 0.8f, 1f);
        static readonly Color BoardColor = new Color(0.13f, 0.11f, 0.2f, 1f); // 불투명: 뒤의 제목과 단추가 비치지 않게
        static readonly Color SelectedFill = new Color(0.3f, 0.22f, 0.5f, 0.97f);
        static readonly Color TrackColor = new Color(0.2f, 0.16f, 0.34f, 1f);
        static readonly Color FillColor = new Color(0.62f, 0.5f, 0.9f, 1f);

        static SettingsPanel instance;

        readonly Slider[] sliders = new Slider[3];
        readonly TextMeshProUGUI[] values = new TextMeshProUGUI[3];
        Toggle fullscreenToggle;

        /// <summary>설정 창이 떠 있으면 참.</summary>
        public static bool IsOpen => instance != null;

        /// <summary>떠 있는 설정 창. 없으면 null.</summary>
        public static SettingsPanel Current => instance;

        /// <summary>그 소리 크기의 슬라이드(0~200).</summary>
        public Slider SliderFor(SoundChannel channel) => sliders[(int)channel];

        /// <summary>그 슬라이드 옆의 숫자 글(예: 100%).</summary>
        public TMP_Text ValueLabelFor(SoundChannel channel) => values[(int)channel];

        /// <summary>'전체 화면' 토글.</summary>
        public Toggle FullscreenToggle => fullscreenToggle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
        }

        public static void Open()
        {
            if (instance != null)
            {
                return;
            }

            var go = new GameObject("[SettingsPanel]", typeof(RectTransform));
            instance = go.AddComponent<SettingsPanel>();
            instance.Build();
        }

        /// <summary>창을 닫고 설정을 디스크에 쓴다.</summary>
        public static void Close()
        {
            if (instance == null)
            {
                return;
            }

            GameSettings.Save();
            Destroy(instance.gameObject);
            instance = null;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= Refresh;
            if (instance == this)
            {
                instance = null;
            }
        }

        void Refresh()
        {
            if (this == null || fullscreenToggle == null)
            {
                return;
            }

            SetRow(SoundChannel.Master, GameSettings.MasterPercent);
            SetRow(SoundChannel.Bgm, GameSettings.BgmPercent);
            SetRow(SoundChannel.Sfx, GameSettings.SfxPercent);
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.IsFullscreen);
        }

        void SetRow(SoundChannel channel, int percent)
        {
            sliders[(int)channel].SetValueWithoutNotify(percent);
            values[(int)channel].text = percent + "%";
        }

        void Build()
        {
            FadePauseSettings settings = FadePauseSettings.Current;
            TMP_FontAsset font = settings != null ? settings.TitleFont : null;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            // 뒤의 화면을 누르지 못하게 하는 보이지 않는 막.
            var blockGo = new GameObject("Block", typeof(RectTransform));
            blockGo.transform.SetParent(transform, false);
            Stretch((RectTransform)blockGo.transform);
            var block = blockGo.AddComponent<Image>();
            block.color = new Color(0f, 0f, 0f, 0f);
            block.raycastTarget = true;

            // 왼쪽의 어두운 판. 오른쪽의 그림은 가리지 않는다.
            // 아래 끝(위에서 1000)은 메인화면의 마지막 단추가 내려올 수 있는 가장 아래(화면 높이의 92%, 약 994)보다 낮아, 뒤의 단추 끝이 판 밑으로 비치지 않는다.
            var boardGo = new GameObject("Board", typeof(RectTransform));
            boardGo.transform.SetParent(transform, false);
            var board = (RectTransform)boardGo.transform;
            TopLeft(board, new Vector2(100f, -100f), new Vector2(BoardWidth, 900f));
            boardGo.AddComponent<Image>().color = Color.Lerp(BoardColor, CreamColor, 0.6f);
            var innerGo = new GameObject("Inner", typeof(RectTransform));
            innerGo.transform.SetParent(board, false);
            var inner = (RectTransform)innerGo.transform;
            Stretch(inner);
            inner.offsetMin = new Vector2(5f, 5f);
            inner.offsetMax = new Vector2(-5f, -5f);
            var innerImage = innerGo.AddComponent<Image>();
            innerImage.color = BoardColor;
            innerImage.raycastTarget = false;

            MakeText(board, "Title", "설정", font, 84f, CreamColor, new Vector2(40f, -30f), new Vector2(720f, 120f), TextAlignmentOptions.MidlineLeft);

            MakeRow(board, SoundChannel.Master, "전체 소리", -190f, font);
            MakeRow(board, SoundChannel.Bgm, "배경음", -310f, font);
            MakeRow(board, SoundChannel.Sfx, "효과음", -430f, font);

            MakeText(board, "Fullscreen Label", "전체 화면", font, 44f, CreamColor, new Vector2(40f, -550f), new Vector2(240f, 70f), TextAlignmentOptions.MidlineLeft);
            fullscreenToggle = MakeToggle(board, new Vector2(290f, -553f));
            // 토글 옆의 작은 안내 글: 같은 글꼴, 작은 크기, 흐린 색.
            MakeText(board, "Fullscreen Hint", FullscreenKeyName + ": 전체 화면", font, 30f, WithAlpha(CreamColor, 0.6f),
                new Vector2(390f, -550f), new Vector2(380f, 70f), TextAlignmentOptions.MidlineLeft);
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.IsFullscreen);
            fullscreenToggle.onValueChanged.AddListener(on =>
            {
                if (on != GameSettings.IsFullscreen)
                {
                    GameSettings.SetFullscreen(on);
                }
            });

            MakeCloseButton(board, new Vector2(40f, -710f), font);

            GameSettings.Changed += Refresh;
            EnsureEventSystem();
        }

        void MakeRow(RectTransform board, SoundChannel channel, string label, float y, TMP_FontAsset font)
        {
            MakeText(board, label + " Label", label, font, 44f, CreamColor, new Vector2(40f, y), new Vector2(240f, 70f), TextAlignmentOptions.MidlineLeft);

            GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.name = label + " Slider";
            var rect = (RectTransform)go.transform;
            rect.SetParent(board, false);
            TopLeft(rect, new Vector2(290f, y - 13f), new Vector2(330f, 44f));
            Tint(go.transform, "Background", TrackColor);
            Tint(go.transform, "Fill Area/Fill", FillColor);
            Tint(go.transform, "Handle Slide Area/Handle", CreamColor);
            var handle = go.transform.Find("Handle Slide Area/Handle") as RectTransform;
            if (handle != null)
            {
                handle.sizeDelta = new Vector2(28f, 0f);
            }

            var slider = go.GetComponent<Slider>();
            slider.minValue = GameSettings.MinPercent;
            slider.maxValue = GameSettings.MaxPercent;
            slider.wholeNumbers = true;
            int percent = GameSettings.GetPercent(channel);
            slider.SetValueWithoutNotify(percent);

            TextMeshProUGUI value = MakeText(board, label + " Value", percent + "%", font, 44f, Color.white,
                new Vector2(630f, y), new Vector2(135f, 70f), TextAlignmentOptions.MidlineRight);

            sliders[(int)channel] = slider;
            values[(int)channel] = value;
            slider.onValueChanged.AddListener(v =>
            {
                int p = Mathf.RoundToInt(v);
                value.text = p + "%";
                GameSettings.SetPercent(channel, p);
            });
        }

        static Toggle MakeToggle(RectTransform board, Vector2 position)
        {
            var go = new GameObject("Fullscreen Toggle", typeof(RectTransform));
            go.transform.SetParent(board, false);
            TopLeft((RectTransform)go.transform, position, new Vector2(76f, 76f));
            var frame = go.AddComponent<Image>();
            frame.color = CreamColor;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(go.transform, false);
            var fillRect = (RectTransform)fillGo.transform;
            Stretch(fillRect);
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            var fill = fillGo.AddComponent<Image>();
            fill.color = TrackColor;
            fill.raycastTarget = false;

            var checkGo = new GameObject("Check", typeof(RectTransform));
            checkGo.transform.SetParent(go.transform, false);
            var checkRect = (RectTransform)checkGo.transform;
            Stretch(checkRect);
            checkRect.offsetMin = new Vector2(16f, 16f);
            checkRect.offsetMax = new Vector2(-16f, -16f);
            var check = checkGo.AddComponent<Image>();
            check.color = CreamColor;
            check.raycastTarget = false;

            var toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = frame;
            toggle.graphic = check;
            toggle.transition = Selectable.Transition.None;
            return toggle;
        }

        static void MakeCloseButton(RectTransform board, Vector2 position, TMP_FontAsset font)
        {
            // 메인화면의 고른 단추와 같은 모양: 밝은 테두리 안에 보라 바탕.
            var go = new GameObject("닫기", typeof(RectTransform));
            go.transform.SetParent(board, false);
            TopLeft((RectTransform)go.transform, position, new Vector2(460f, 110f));
            var frame = go.AddComponent<Image>();
            frame.color = CreamColor;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(go.transform, false);
            var fillRect = (RectTransform)fillGo.transform;
            Stretch(fillRect);
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            var fill = fillGo.AddComponent<Image>();
            fill.color = SelectedFill;
            fill.raycastTarget = false;

            var button = go.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(SoundManager.PlayUiClick);
            button.onClick.AddListener(Close);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = "닫기";
            text.fontSize = 60f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
        }

        // 자리는 판의 왼쪽 위에서 잰다(오른쪽으로 +x, 아래로 -y).
        static TextMeshProUGUI MakeText(Transform parent, string name, string content, TMP_FontAsset font, float size,
            Color color, Vector2 position, Vector2 area, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TopLeft((RectTransform)go.transform, position, area);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void Tint(Transform sliderRoot, string path, Color color)
        {
            Transform child = sliderRoot.Find(path);
            Image image = child != null ? child.GetComponent<Image>() : null;
            if (image != null)
            {
                image.color = color;
            }
        }

        /// <summary>씬의 EventSystem 을 쓴다. 없으면 하나 만든다(씬과 함께 사라진다).</summary>
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem (SettingsPanel)", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null)
            {
                module.AssignDefaultActions();
            }
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
