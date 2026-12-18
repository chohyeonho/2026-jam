using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 배경이 세서 인물이 묻히지 않게 한다. VisualNovelStage가 Awake에서 붙인다. 값은 모두 VnBackdropSettings에 있다.
    /// 1. 가운데 인물 그림 바로 뒤에 같은 모양(그림의 알파)의 짙은 보라 그림자를 깐다. 오른쪽 아래로 조금 밀고,
    ///    조금씩 키운 겹을 포개 가장자리를 부드럽게 한다. 매 프레임 인물 그림의 그림, 자리, 크기, 뒤집기, 투명도를 그대로 따르므로
    ///    인물이 바뀌거나 내려가거나 스며 오르거나 떨려도 같이 움직인다. 인물 그림과 같은 자르는 칸 안에 있어 대사 창 뒤로 비치지 않는다.
    /// 2. 대사 창(또는 선택지 창)이 떠 있는 동안 배경 위에 검은 막(밝기)과 회색 막(채도)을 얇게 덮어 배경을 낮춘다.
    ///    배경 그림의 색은 건드리지 않으므로 다른 연출이 배경 색을 바꿔도 부딪히지 않는다.
    ///    대사 창이 사라지는 연출(미니게임, 차원문 전환, 엔딩 화면, 메인화면)에서는 막이 걷혀 원래대로 보인다.
    /// </summary>
    // 인물이 나오는 움직임(DOTween)과 VisualNovelStage의 떨림(LateUpdate)이 자리를 쓴 뒤에 따라간다.
    [DefaultExecutionOrder(1000)]
    public sealed class VnPortraitBackdrop : MonoBehaviour
    {
        Image portrait;
        RectTransform portraitRect;
        Image background;
        // 0번이 가장 안쪽(가장 작은) 겹이다. 화면 순서로는 바깥 겹이 먼저, 그다음 안쪽 겹, 그다음 인물이다.
        readonly List<Image> shadows = new List<Image>();
        Image dimOverlay;
        Image greyOverlay;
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
                int layers = Mathf.Max(1, VnBackdropSettings.ShadowLayers);
                for (int i = 0; i < layers; i++) shadows.Add(NewImage("Portrait Shadow " + i, portraitRect.parent));
                PlaceShadows();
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

        // 그림자를 인물 그림과 같은 부모에, 인물 바로 앞 차례(화면에서는 바로 뒤)에 둔다. 바깥 겹이 가장 뒤다.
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
        }

        void SyncShadows()
        {
            if (portraitRect == null || shadows.Count == 0) return;
            Transform first = shadows[shadows.Count - 1].transform;
            if (first.parent != portraitRect.parent
                || shadows[0].transform.GetSiblingIndex() + 1 != portraitRect.GetSiblingIndex())
                PlaceShadows();

            bool on = portrait.isActiveAndEnabled && portrait.sprite != null && portrait.color.a > 0.001f;
            int n = shadows.Count;
            float height = Mathf.Abs(portraitRect.rect.height * portraitRect.localScale.y);
            Vector2 offset = new Vector2(1f, -1f) * (height * VnBackdropSettings.ShadowOffset);
            // 겹이 모두 포개진 한가운데의 불투명이 ShadowOpacity가 되게 한 겹의 불투명을 정한다.
            float layerAlpha = 1f - Mathf.Pow(1f - Mathf.Clamp01(VnBackdropSettings.ShadowOpacity), 1f / n);
            Color color = VnBackdropSettings.ShadowColor;
            color.a = layerAlpha * portrait.color.a;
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
                r.anchoredPosition = portraitRect.anchoredPosition + offset;
                r.localRotation = portraitRect.localRotation;
                float grow = 1f + VnBackdropSettings.ShadowSpread * (n > 1 ? i / (float)(n - 1) : 0f);
                r.localScale = Vector3.Scale(portraitRect.localScale, new Vector3(grow, grow, 1f));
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
            if (!on) return;

            FitToDrawnPicture(dimOverlay.rectTransform);
            FitToDrawnPicture(greyOverlay.rectTransform);
            float amount = dim * background.color.a;
            float brightness = Mathf.Clamp01(VnBackdropSettings.BackgroundBrightness);
            // 검은 막: 배경 * 밝기. 회색 막: 그 위에 밝기만큼 낮춘 회색을 섞어 채도를 낮춘다.
            dimOverlay.color = new Color(0f, 0f, 0f, (1f - brightness) * amount);
            float grey = brightness * VnBackdropSettings.BackgroundGreyLevel;
            greyOverlay.color = new Color(grey, grey, grey, Mathf.Clamp01(VnBackdropSettings.BackgroundDesaturate) * amount);
        }

        // 막을 배경 그림이 실제로 그려진 칸에 맞춘다. 높이 맞춤(preserveAspect)이면 그림 밖의 빈 곳은 덮지 않는다.
        void FitToDrawnPicture(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.localScale = Vector3.one;
            r.localRotation = Quaternion.identity;
            Vector2 min = Vector2.zero;
            Vector2 max = Vector2.zero;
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
            r.offsetMin = min;
            r.offsetMax = max;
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
