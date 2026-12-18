// 꼬리가 다 자란 순간(HairyBallGoal.TailPopped) 꼬리 둘레가 한 번 짧게 반짝이고(작은 흰 픽셀 별 몇 개), '꼬리를 잡아당겨 보세요!' 글이 꼬리 가까이에 뜬다.
// 별과 글은 화면 좌표로 꼬리를 따라간다(TailPullLayer.TryGetTailOnScreen). 처음 꼬리를 잡으면(TailPullLayer.IsGrabbing) 글이 사라지고 다시 뜨지 않는다.
// 화면 전체를 번쩍이거나 흔들지 않는다. 입력을 막지 않는다(레이캐스터 없음). 값은 TailRevealSettings(Resources)에서 읽는다.
// BallCatBootstrap이 꼬리 당기기 층(TailPullLayer)과 함께 공에 붙인다. 씬 파일은 고치지 않는다.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    public sealed class TailReveal : MonoBehaviour
    {
        public const string CanvasName = "Tail Reveal Canvas";
        public const string LabelName = "Tail Reveal Label";
        public const string StarName = "Tail Reveal Star";
        static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

        HairyBallGoal goal;
        TailPullLayer pull;
        TailRevealSettings settings;
        Canvas canvas;
        RectTransform[] stars;
        Image[] starImages;
        TextMeshProUGUI label;
        Texture2D starTexture;
        Sprite starSprite;
        bool revealed;
        bool dismissed;
        float flashElapsed = -1f;

        /// <summary>꼬리가 다 자라 연출이 시작됐는지.</summary>
        public bool IsRevealed => revealed;
        /// <summary>처음 꼬리를 잡아 글이 거둬졌는지.</summary>
        public bool IsDismissed => dismissed;
        /// <summary>지금 반짝이는 중인지.</summary>
        public bool IsFlashing => settings != null && flashElapsed >= 0f && flashElapsed < settings.FlashSeconds;
        /// <summary>글이 지금 화면에 떠 있는지.</summary>
        public bool IsLabelShown => label != null && label.gameObject.activeSelf;
        /// <summary>안내 글. 아직 만들지 않았으면 null.</summary>
        public TMP_Text Label => label;

        /// <summary>반짝임의 크기 몫 0~1: elapsed(초)가 0에서 duration까지 갈 때 0에서 1로 올랐다가 0으로 내린다(반 사인). 그 밖은 0.</summary>
        public static float FlashScale(float elapsed, float duration)
        {
            if (duration <= 0f || elapsed < 0f || elapsed >= duration) return 0f;
            return Mathf.Sin(Mathf.PI * elapsed / duration);
        }

        /// <summary>반짝임의 불투명도: 크기 몫에 세기를 곱한 값.</summary>
        public static float FlashAlpha(float elapsed, float duration, float intensity) => Mathf.Clamp01(intensity) * FlashScale(elapsed, duration);

        /// <summary>글 한가운데의 화면 자리(픽셀). 가로는 꼬리 뿌리와 끝의 가운데, 세로는 둘 가운데 높은 쪽 위에 글 밑변을 두고 offset만큼 옮긴다.
        /// 글(반 크기 halfSize)이 화면 screen 안에 머물게 옆과 아래는 edge, 위는 top만큼 안쪽으로 자른다. 모두 화면 픽셀이다.</summary>
        public static Vector2 LabelPoint(Vector2 root, Vector2 tip, Vector2 offset, Vector2 halfSize, Vector2 screen, float top, float edge)
        {
            float x = (root.x + tip.x) * 0.5f + offset.x;
            float y = Mathf.Max(root.y, tip.y) + offset.y + halfSize.y;
            x = ClampInside(x, edge + halfSize.x, screen.x - edge - halfSize.x, screen.x * 0.5f);
            y = ClampInside(y, edge + halfSize.y, screen.y - top - halfSize.y, screen.y * 0.5f);
            return new Vector2(x, y);
        }

        static float ClampInside(float value, float min, float max, float middle) => min > max ? middle : Mathf.Clamp(value, min, max);

        void Start()
        {
            Find();
        }

        void Find()
        {
            if (settings == null) settings = TailRevealSettings.Current;
            if (pull == null) pull = GetComponent<TailPullLayer>();
            if (goal != null) return;
            goal = GetComponent<HairyBallGoal>();
            if (goal == null) goal = FindAnyObjectByType<HairyBallGoal>();
            if (goal != null) goal.TailPopped += OnTailPopped;
        }

        void OnDestroy()
        {
            if (goal != null) goal.TailPopped -= OnTailPopped;
            if (canvas != null) Destroy(canvas.gameObject);
            if (starSprite != null) Destroy(starSprite);
            if (starTexture != null) Destroy(starTexture);
        }

        void OnTailPopped(Vector3 position, Vector3 direction) => Reveal();

        /// <summary>꼬리가 다 자란 순간과 같다: 한 번 반짝이고 글을 띄운다. TailPopped가 부르고, 확인할 때는 직접 부른다.</summary>
        public void Reveal()
        {
            Find();
            if (revealed) return;
            revealed = true;
            Build();
            flashElapsed = 0f;
            Show();
        }

        void Update()
        {
            if (!revealed) return;
            if (flashElapsed >= 0f) flashElapsed += Time.unscaledDeltaTime;
            Show();
        }

        // 이번 프레임의 꼬리 자리에 별과 글을 놓는다. 꼬리가 화면에 없으면 둘 다 숨긴다.
        void Show()
        {
            if (pull != null && (pull.IsGrabbing || pull.IsOut)) dismissed = true;
            bool onScreen = pull != null && pull.TryGetTailOnScreen(out _, out _);
            Vector2 root = Vector2.zero, tip = Vector2.zero;
            if (onScreen) pull.TryGetTailOnScreen(out root, out tip);
            float scale = CanvasScale();

            bool flashing = onScreen && IsFlashing;
            if (stars != null)
            {
                float t = settings.FlashSeconds > 0f ? Mathf.Clamp01(flashElapsed / settings.FlashSeconds) : 1f;
                float size = settings.StarSize * FlashScale(flashElapsed, settings.FlashSeconds);
                float alpha = FlashAlpha(flashElapsed, settings.FlashSeconds, settings.FlashIntensity);
                Vector2 center = (root + tip) * 0.5f;
                float radius = (tip - root).magnitude * 0.5f + settings.RingPadding * scale;
                for (int i = 0; i < stars.Length; i++)
                {
                    stars[i].gameObject.SetActive(flashing);
                    if (!flashing) continue;
                    float angle = (360f * i / stars.Length + settings.SpinDegrees * t) * Mathf.Deg2Rad;
                    Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    stars[i].anchoredPosition = at / scale;
                    stars[i].sizeDelta = Vector2.one * size;
                    starImages[i].color = new Color(1f, 1f, 1f, alpha);
                }
            }

            bool labelOn = onScreen && !dismissed && pull.IsActive;
            if (label != null)
            {
                label.gameObject.SetActive(labelOn);
                if (labelOn)
                {
                    Vector2 preferred = label.GetPreferredValues(label.text);
                    label.rectTransform.sizeDelta = preferred;
                    Vector2 screen = new Vector2(Screen.width, Screen.height);
                    Vector2 at = LabelPoint(root, tip, settings.LabelOffset * scale, preferred * scale * 0.5f, screen,
                        settings.LabelTopMargin * scale, settings.LabelEdgeMargin * scale);
                    label.rectTransform.anchoredPosition = at / scale;
                }
            }
        }

        // 캔버스의 픽셀 배율(화면 픽셀 / 1920x1080 기준 픽셀). 캔버스가 아직 셈하지 않았으면 화면 크기로 낸다.
        float CanvasScale()
        {
            if (canvas != null && canvas.scaleFactor > 0f && Application.isPlaying) return canvas.scaleFactor;
            float w = Screen.width / ReferenceResolution.x, h = Screen.height / ReferenceResolution.y;
            float s = Mathf.Sqrt(Mathf.Max(w, 1e-4f) * Mathf.Max(h, 1e-4f));
            return s > 0f ? s : 1f;
        }

        void Build()
        {
            if (canvas != null) return;
            var root = new GameObject(CanvasName, typeof(RectTransform));
            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = settings.SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            starTexture = MakeStarTexture();
            starSprite = Sprite.Create(starTexture, new Rect(0f, 0f, starTexture.width, starTexture.height), new Vector2(0.5f, 0.5f), 100f);
            int count = Mathf.Max(1, settings.StarCount);
            stars = new RectTransform[count];
            starImages = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(StarName, typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                var image = go.AddComponent<Image>();
                image.sprite = starSprite;
                image.raycastTarget = false;
                image.preserveAspect = true;
                go.SetActive(false);
                stars[i] = rect;
                starImages[i] = image;
            }

            var labelObject = new GameObject(LabelName, typeof(RectTransform));
            labelObject.transform.SetParent(root.transform, false);
            label = labelObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = JamFont();
            if (font != null) label.font = font;
            label.text = settings.LabelText;
            label.fontSize = settings.LabelFontSize;
            label.color = settings.LabelColor;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            if (Application.isPlaying && settings.LabelOutlineWidth > 0f)
            {
                label.outlineWidth = settings.LabelOutlineWidth;
                label.outlineColor = settings.LabelOutlineColor;
            }
            var labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = Vector2.zero;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelObject.SetActive(false);
        }

        // 설정에 글꼴이 없으면 미니게임 화면의 조작 안내 줄과 같은 글꼴(잼 글꼴)을 쓴다.
        TMP_FontAsset JamFont()
        {
            if (settings.Font != null) return settings.Font;
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text.name == TailPullLayer.ControlsLabelName && text.font != null) return text.font;
            return TMP_Settings.defaultFontAsset;
        }

        // 7x7 픽셀의 흰 별(가운데 3x3과 네 갈래). 점 거르기로 픽셀이 뭉개지지 않는다.
        static Texture2D MakeStarTexture()
        {
            const int n = 7, c = 3;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = StarName };
            texture.hideFlags = HideFlags.DontSave;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool on = x == c || y == c || (Mathf.Abs(x - c) <= 1 && Mathf.Abs(y - c) <= 1);
                pixels[y * n + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
