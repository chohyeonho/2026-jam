using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 배경이 세서 인물이 묻히지 않게 한다. VisualNovelStage가 Awake에서 붙인다. 값은 모두 VnBackdropSettings에 있다.
    /// 쌓는 차례는 배경 → 딤 → 그러데이션 → 그림자 → 초상 → 대사창이다.
    /// 1. 대사 창(또는 선택지 창)이 떠 있는 동안 배경 위에 검은 막(딤)과 회색 막(채도)을 얇게 덮어 배경을 낮춘다.
    ///    배경 그림의 색은 건드리지 않으므로 다른 연출이 배경 색을 바꿔도 부딪히지 않는다.
    ///    대사 창이 사라지는 연출(미니게임, 차원문 전환, 엔딩 화면, 메인화면)에서는 막이 걷혀 원래대로 보인다.
    /// 2. 같은 동안, 인물 그림이 떠 있으면 그 인물이 있는 쪽(왼쪽이면 왼쪽, 오른쪽이면 오른쪽) 화면 끝에서
    ///    가운데 쪽으로 옅어지는 짙은 보라 그러데이션을 배경 막 위에 깐다. 그러데이션 그림은 코드에서 한 번 만든 텍스처다.
    ///    인물 그림이 없으면 깔지 않는다.
    /// 3. 인물 그림 바로 뒤에 같은 모양(그림의 알파)의 옅은 보라 그림자를 깐다. 오른쪽 아래로 몇 픽셀 밀고,
    ///    같은 그림을 둥근 고리 위 여러 자리에 옅게 겹쳐 찍어 부드러운 흐림을 흉내 낸다. 매 프레임 인물 그림의 그림, 자리, 크기,
    ///    뒤집기, 투명도를 그대로 따르므로 인물이 바뀌거나 내려가거나 스며 오르거나 떨려도 같이 움직인다.
    ///    인물 그림과 같은 자르는 칸 안에 있어 대사 창 뒤로 비치지 않는다.
    /// 장식 그림은 모두 누름을 받지 않는다(Raycast Target 끔).
    /// </summary>
    // 인물이 나오는 움직임(DOTween)과 VisualNovelStage의 떨림(LateUpdate)이 자리를 쓴 뒤에 따라간다.
    [DefaultExecutionOrder(1000)]
    public sealed class VnPortraitBackdrop : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;

        Image portrait;
        RectTransform portraitRect;
        Image background;
        // 그림자 겹. 0번이 가운데 한 장이고, 화면 순서로는 모두 인물 바로 뒤다.
        readonly List<Image> shadows = new List<Image>();
        readonly List<Vector2> shadowSpots = new List<Vector2>();
        Image dimOverlay;
        Image greyOverlay;
        Image sideGradient;
        Texture2D gradientTexture;
        Sprite gradientSprite;
        // 배경이 낮아진 정도. 0이면 원래대로, 1이면 다 낮아짐.
        float dim;
        float shownUntil;
        Transform lineBox;
        CanvasGroup lineGroup;
        Transform optionsBox;
        CanvasGroup optionsGroup;
        float nextSearch;

        /// <summary>지금 배경이 낮아진 정도(0~1). 시험이 읽는다.</summary>
        public float Dim => dim;

        public void Init(Image portrait, Image background)
        {
            this.portrait = portrait;
            this.background = background;
            if (portrait != null)
            {
                portraitRect = portrait.rectTransform;
                if (VnBackdropSettings.ShadowEnabled)
                {
                    MakeShadowSpots();
                    for (int i = 0; i < shadowSpots.Count; i++) shadows.Add(NewImage("Portrait Shadow " + i, portraitRect.parent));
                    PlaceShadows();
                }
            }
            if (background != null)
            {
                dimOverlay = NewImage("Background Dim", background.transform);
                greyOverlay = NewImage("Background Desaturate", background.transform);
                // 배경 그림 바로 위, 배경의 다른 자식보다 앞에 둔다.
                dimOverlay.transform.SetSiblingIndex(0);
                greyOverlay.transform.SetSiblingIndex(1);
                dimOverlay.enabled = false;
                greyOverlay.enabled = false;
                if (portrait != null)
                {
                    sideGradient = NewImage("Speaker Side Gradient", background.transform);
                    sideGradient.transform.SetSiblingIndex(2);
                    gradientTexture = MakeGradientTexture();
                    gradientSprite = Sprite.Create(gradientTexture, new Rect(0f, 0f, gradientTexture.width, gradientTexture.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    sideGradient.sprite = gradientSprite;
                    sideGradient.type = Image.Type.Simple;
                    sideGradient.preserveAspect = false;
                    sideGradient.enabled = false;
                }
            }
            SyncShadows();
        }

        Image NewImage(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent != null ? parent.gameObject.layer : gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        // 흐림을 흉내 내는 찍는 자리(1080 기준 픽셀). 가운데 한 장과, 반지름을 고르게 나눈 고리마다 고르게 돌린 장들.
        // 고리마다 반 칸씩 돌려 놓아 자리가 한 줄로 늘어서지 않게 한다.
        void MakeShadowSpots()
        {
            shadowSpots.Add(Vector2.zero);
            int rings = Mathf.Max(0, VnBackdropSettings.ShadowRings);
            int samples = Mathf.Max(1, VnBackdropSettings.ShadowRingSamples);
            float radius = Mathf.Max(0f, VnBackdropSettings.ShadowBlurPixels);
            if (radius <= 0f) return;
            for (int r = 1; r <= rings; r++)
            {
                float ringRadius = radius * r / rings;
                float turn = (r % 2 == 0 ? 0.5f : 0f) * Mathf.PI * 2f / samples;
                for (int s = 0; s < samples; s++)
                {
                    float a = turn + s * Mathf.PI * 2f / samples;
                    shadowSpots.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ringRadius);
                }
            }
        }

        // 가로는 초상 쪽 화면 끝(왼쪽 열)에서 가운데(오른쪽 열)로, 세로는 아래에서 위로. 흰색에 알파만 담는다(색은 Image.color가 정한다).
        static Texture2D MakeGradientTexture()
        {
            const int width = 256;
            const int height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Speaker Side Gradient";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float start = Mathf.Clamp01(VnBackdropSettings.GradientFadeStart);
            float end = Mathf.Clamp(VnBackdropSettings.GradientFadeEnd, start + 0.001f, 1f);
            float bottom = Mathf.Clamp01(VnBackdropSettings.GradientBottomFade);
            float top = Mathf.Clamp01(VnBackdropSettings.GradientTopFade);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = (y + 0.5f) / height;
                float v = 1f;
                if (bottom > 0f && t < bottom) v = Mathf.SmoothStep(0f, 1f, t / bottom);
                if (top > 0f && t > 1f - top) v = Mathf.Min(v, Mathf.SmoothStep(0f, 1f, (1f - t) / top));
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float h = u <= start ? 1f : u >= end ? 0f : 1f - Mathf.SmoothStep(0f, 1f, (u - start) / (end - start));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * h * v));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // 그림자를 인물 그림과 같은 부모에, 인물 바로 앞 차례(화면에서는 바로 뒤)에 둔다.
        void PlaceShadows()
        {
            for (int i = shadows.Count - 1; i >= 0; i--)
            {
                Transform t = shadows[i].transform;
                if (t.parent != portraitRect.parent) t.SetParent(portraitRect.parent, false);
                t.SetSiblingIndex(portraitRect.GetSiblingIndex());
            }
        }

        void LateUpdate()
        {
            SyncShadows();
            SyncBackground();
        }

        void OnDestroy()
        {
            foreach (Image s in shadows) if (s != null) Destroy(s.gameObject);
            if (dimOverlay != null) Destroy(dimOverlay.gameObject);
            if (greyOverlay != null) Destroy(greyOverlay.gameObject);
            if (sideGradient != null) Destroy(sideGradient.gameObject);
            if (gradientSprite != null) Destroy(gradientSprite);
            if (gradientTexture != null) Destroy(gradientTexture);
        }

        bool PortraitShown()
        {
            return portrait != null && portrait.isActiveAndEnabled && portrait.sprite != null && portrait.color.a > 0.001f;
        }

        // 1080 기준 1픽셀이 인물 그림 부모 안에서 몇 단위인지.
        float UnitsPerReferencePixel()
        {
            Canvas canvas = portrait.canvas;
            Transform parent = portraitRect.parent;
            if (canvas == null || parent == null) return 1f;
            var root = canvas.rootCanvas.transform as RectTransform;
            float parentScale = Mathf.Abs(parent.lossyScale.y);
            if (root == null || parentScale < 1e-6f) return 1f;
            float world = Mathf.Abs(root.rect.height * root.lossyScale.y) / ReferenceHeight;
            return world / parentScale;
        }

        void SyncShadows()
        {
            if (portraitRect == null || shadows.Count == 0) return;
            Transform first = shadows[shadows.Count - 1].transform;
            if (first.parent != portraitRect.parent
                || shadows[0].transform.GetSiblingIndex() + 1 != portraitRect.GetSiblingIndex())
                PlaceShadows();

            bool on = PortraitShown();
            int n = shadows.Count;
            float unit = on ? UnitsPerReferencePixel() : 1f;
            Vector2 offset = new Vector2(1f, -1f) * (VnBackdropSettings.ShadowDistancePixels * 0.70710678f * unit);
            // 모든 겹이 포개진 한가운데의 불투명이 ShadowOpacity가 되게 한 겹의 불투명을 정한다.
            float layerAlpha = 1f - Mathf.Pow(1f - Mathf.Clamp01(VnBackdropSettings.ShadowOpacity), 1f / n);
            Color color = VnBackdropSettings.ShadowColor;
            color.a = on ? layerAlpha * portrait.color.a : 0f;
            for (int i = 0; i < n; i++)
            {
                Image s = shadows[i];
                if (s.enabled != on) s.enabled = on;
                if (!on) continue;
                s.sprite = portrait.sprite;
                s.type = portrait.type;
                s.preserveAspect = portrait.preserveAspect;
                s.useSpriteMesh = portrait.useSpriteMesh;
                s.color = color;
                RectTransform r = s.rectTransform;
                r.anchorMin = portraitRect.anchorMin;
                r.anchorMax = portraitRect.anchorMax;
                r.pivot = portraitRect.pivot;
                r.sizeDelta = portraitRect.sizeDelta;
                r.anchoredPosition = portraitRect.anchoredPosition + offset + shadowSpots[i] * unit;
                r.localRotation = portraitRect.localRotation;
                r.localScale = portraitRect.localScale;
            }
        }

        void SyncBackground()
        {
            if (dimOverlay == null || greyOverlay == null) return;
            if (DialogueShown()) shownUntil = Time.unscaledTime + VnBackdropSettings.DimHoldSeconds;
            float target = Time.unscaledTime < shownUntil ? 1f : 0f;
            float fade = VnBackdropSettings.DimFadeSeconds;
            dim = fade > 0f ? Mathf.MoveTowards(dim, target, Time.unscaledDeltaTime / fade) : target;

            bool on = dim > 0.001f && background.isActiveAndEnabled && background.sprite != null;
            if (dimOverlay.enabled != on) dimOverlay.enabled = on;
            if (greyOverlay.enabled != on) greyOverlay.enabled = on;
            bool gradientOn = on && sideGradient != null && PortraitShown();
            if (sideGradient != null && sideGradient.enabled != gradientOn) sideGradient.enabled = gradientOn;
            if (!on) return;

            DrawnInsets(out Vector2 min, out Vector2 max);
            Fit(dimOverlay.rectTransform, min, max, 1f);
            Fit(greyOverlay.rectTransform, min, max, 1f);
            float amount = dim * background.color.a;
            float dimAlpha = Mathf.Clamp01(VnBackdropSettings.BackgroundDimAlpha);
            // 검은 막: 배경을 dimAlpha만큼 어둡게. 회색 막: 그 위에 같은 만큼 낮춘 회색을 섞어 채도를 낮춘다.
            dimOverlay.color = new Color(0f, 0f, 0f, dimAlpha * amount);
            float grey = (1f - dimAlpha) * VnBackdropSettings.BackgroundGreyLevel;
            greyOverlay.color = new Color(grey, grey, grey, Mathf.Clamp01(VnBackdropSettings.BackgroundDesaturate) * amount);

            if (!gradientOn) return;
            // 인물이 화면 가운데의 어느 쪽에 있는지 본다. 그림의 가운데 점을 배경 칸 안의 자리로 옮겨 잰다.
            RectTransform bg = background.rectTransform;
            Vector3 center = bg.InverseTransformPoint(portraitRect.TransformPoint(portraitRect.rect.center));
            bool left = center.x < bg.rect.center.x;
            // 그러데이션은 그려진 배경의 반쪽(인물 쪽 끝에서 가운데까지)만 덮는다. 오른쪽이면 좌우를 뒤집어 짙은 끝이 화면 끝에 오게 한다.
            float half = (bg.rect.width - min.x + max.x) * 0.5f;
            if (left) Fit(sideGradient.rectTransform, min, new Vector2(max.x - half, max.y), 1f);
            else Fit(sideGradient.rectTransform, new Vector2(min.x + half, min.y), max, -1f);
            Color g = VnBackdropSettings.GradientColor;
            g.a = Mathf.Clamp01(VnBackdropSettings.GradientMaxAlpha) * amount * portrait.color.a;
            sideGradient.color = g;
        }

        static void Fit(RectTransform r, Vector2 min, Vector2 max, float flipX)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.localScale = new Vector3(flipX, 1f, 1f);
            r.localRotation = Quaternion.identity;
            r.offsetMin = min;
            r.offsetMax = max;
        }

        // 배경 그림이 실제로 그려진 칸의 안쪽 여백. 높이 맞춤(preserveAspect)이면 그림 밖의 빈 곳은 덮지 않는다.
        void DrawnInsets(out Vector2 min, out Vector2 max)
        {
            min = Vector2.zero;
            max = Vector2.zero;
            // 누끼 차원문 그림은 화면 전체에 깐 원형 빛 위에 있다. 그림 칸은 높이 맞춤이라 화면보다 좁으니(양옆 약 95px),
            // 막을 그림 칸에만 덮으면 양옆 띠가 짙게 남아 세로 경계가 보인다. 그림 칸 밖, 부모(화면) 칸 전체로 늘여 덮는다.
            if (background.sprite != null && VisualNovelStage.IsCutoutPortal(background.sprite.name))
            {
                RectTransform self = background.rectTransform;
                var screen = self.parent as RectTransform;
                if (screen == null) return;
                Rect own = self.rect;
                Rect whole = screen.rect;
                Vector3 lo = self.InverseTransformPoint(screen.TransformPoint(new Vector3(whole.xMin, whole.yMin, 0f)));
                Vector3 hi = self.InverseTransformPoint(screen.TransformPoint(new Vector3(whole.xMax, whole.yMax, 0f)));
                min = new Vector2(Mathf.Min(0f, lo.x - own.xMin), Mathf.Min(0f, lo.y - own.yMin));
                max = new Vector2(Mathf.Max(0f, hi.x - own.xMax), Mathf.Max(0f, hi.y - own.yMax));
                return;
            }
            Rect rect = background.rectTransform.rect;
            if (background.preserveAspect && background.type == Image.Type.Simple && rect.width > 0f && rect.height > 0f)
            {
                Vector2 size = background.sprite.rect.size;
                Vector2 pivot = background.rectTransform.pivot;
                float spriteRatio = size.x / size.y;
                if (spriteRatio > rect.width / rect.height)
                {
                    float spare = rect.height - rect.width / spriteRatio;
                    min.y = spare * pivot.y;
                    max.y = -spare * (1f - pivot.y);
                }
                else
                {
                    float spare = rect.width - rect.height * spriteRatio;
                    min.x = spare * pivot.x;
                    max.x = -spare * (1f - pivot.x);
                }
            }
        }

        bool DialogueShown()
        {
            if (lineBox == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                LinePresenter line = FindAnyObjectByType<LinePresenter>(FindObjectsInactive.Include);
                if (line != null)
                {
                    lineGroup = line.canvasGroup;
                    lineBox = lineGroup != null ? lineGroup.transform : line.transform;
                }
                if (optionsBox == null)
                {
                    OptionsPresenter options = FindAnyObjectByType<OptionsPresenter>(FindObjectsInactive.Include);
                    if (options != null)
                    {
                        optionsGroup = options.GetComponentInChildren<CanvasGroup>(true);
                        optionsBox = optionsGroup != null ? optionsGroup.transform : options.transform;
                    }
                }
            }
            return Shown(lineBox, lineGroup) || Shown(optionsBox, optionsGroup);
        }

        static bool Shown(Transform box, CanvasGroup group)
        {
            return box != null && box.gameObject.activeInHierarchy && (group == null || group.alpha > 0.001f);
        }
    }
}
