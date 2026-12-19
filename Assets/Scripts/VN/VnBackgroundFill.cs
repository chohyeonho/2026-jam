// 세로로 좁은 배경(그려진 그림의 너비가 화면보다 좁은 배경)의 양옆 빈 곳을, 같은 그림을 크게 키워 흐리고 어둡게 한 판으로 채운다.
// 흐림은 코드에서 만든다: 그림의 보이는 부분을 작은 RenderTexture 로 반씩 줄였다가 다시 키운다. 바깥 자산을 쓰지 않는다.
// 판은 두 곳에 깐다. 배경 그림 칸 바로 뒤에 화면 전체를 덮는 한 장, 그리고 그림 파일 안 양옆의 어두운 띠를 덮는 판(VisualNovelStage의
// 옆 덮개) 위에 한 장씩. 세 장 모두 같은 화면 자리에 같은 흐린 그림을 그리므로 이음매 없이 한 판으로 보인다.
// 가운데 원래 그림은 그대로 두어 아무것도 잘리지 않는다. 값은 모두 VnBackgroundFillSettings에 있다.
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.VN
{
    public sealed class VnBackgroundFill : MonoBehaviour
    {
        Image background;
        float visibleLeft;
        float visibleRight = 1f;
        bool wanted;
        Sprite builtFor;
        RenderTexture blurred;
        RawImage behind;
        readonly RawImage[] onCovers = new RawImage[2];
        readonly Vector3[] corners = new Vector3[4];

        /// <summary>지금 채움이 깔려 보이는가. 시험이 읽는다.</summary>
        public bool Shown { get; private set; }

        /// <summary>흐리게 만든 그림. 없으면 null.</summary>
        public Texture BlurredTexture => blurred;

        /// <summary>
        /// 배경이 바뀔 때 VisualNovelStage가 부른다. fitHeight(높이 맞춤으로 띄운 배경)일 때만 채움을 바라고,
        /// 실제로 까는 것은 그려진 그림(visibleLeft~visibleRight 부분)의 너비가 화면보다 좁을 때뿐이다. 다른 배경에서는 모두 걷는다.
        /// </summary>
        public void Sync(Image background, bool fitHeight, float visibleLeft, float visibleRight, Image leftCover, Image rightCover)
        {
            this.background = background;
            this.visibleLeft = Mathf.Clamp01(visibleLeft);
            this.visibleRight = Mathf.Clamp01(visibleRight);
            if (this.visibleRight <= this.visibleLeft)
            {
                this.visibleLeft = 0f;
                this.visibleRight = 1f;
            }
            wanted = VnBackgroundFillSettings.Enabled && fitHeight && background != null && background.sprite != null;
            if (wanted)
            {
                if (behind == null && background.transform.parent != null)
                {
                    behind = NewRaw("Background Fill", background.transform.parent);
                    // 배경 그림 칸 바로 뒤(어두운 바탕보다 앞)에 둔다.
                    behind.transform.SetSiblingIndex(background.transform.GetSiblingIndex());
                }
                if (onCovers[0] == null && leftCover != null) onCovers[0] = NewRaw("Background Fill", leftCover.transform);
                if (onCovers[1] == null && rightCover != null) onCovers[1] = NewRaw("Background Fill", rightCover.transform);
                if (builtFor != background.sprite || blurred == null || !blurred.IsCreated()) Build(background.sprite);
            }
            Apply();
        }

        void LateUpdate()
        {
            Apply();
        }

        void OnDestroy()
        {
            ReleaseBlurred();
        }

        static RawImage NewRaw(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            raw.enabled = false;
            return raw;
        }

        void Apply()
        {
            bool on = wanted && background != null && background.isActiveAndEnabled && background.sprite == builtFor
                && blurred != null && ContentRect(out Rect content, out Rect screen, out RectTransform _)
                && content.width < screen.width - 0.5f;
            if (on && !blurred.IsCreated())
            {
                // 그래픽 장치가 다시 만들어지면 RenderTexture의 내용이 사라진다. 다시 만든다.
                Build(builtFor);
                on = blurred != null;
            }
            Shown = on;
            SetOn(behind, on);
            SetOn(onCovers[0], on);
            SetOn(onCovers[1], on);
            if (!on) return;

            ContentRect(out Rect c, out Rect s, out RectTransform p);
            Rect fill = FillRect(c, s, VnBackgroundFillSettings.Zoom);
            float b = Mathf.Clamp01(VnBackgroundFillSettings.Brightness);
            Color color = new Color(b, b, b, background.color.a);
            Place(behind, p, fill, color);
            Place(onCovers[0], p, fill, color);
            Place(onCovers[1], p, fill, color);
        }

        static void SetOn(RawImage raw, bool on)
        {
            if (raw != null && raw.enabled != on) raw.enabled = on;
        }

        void Place(RawImage raw, RectTransform parent, Rect fill, Color color)
        {
            if (raw == null) return;
            raw.texture = blurred;
            raw.color = color;
            raw.rectTransform.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            raw.uvRect = UvRect(new Rect(min, max - min), fill);
        }

        // 화면(배경 칸의 부모) 안에서 그림의 보이는 부분이 그려진 칸과 화면 칸. 둘 다 부모의 단위다.
        bool ContentRect(out Rect content, out Rect screen, out RectTransform parent)
        {
            content = default;
            screen = default;
            parent = background != null ? background.transform.parent as RectTransform : null;
            if (parent == null) return false;
            screen = parent.rect;
            background.rectTransform.GetWorldCorners(corners);
            Vector2 b0 = parent.InverseTransformPoint(corners[0]);
            Vector2 b2 = parent.InverseTransformPoint(corners[2]);
            float w = b2.x - b0.x;
            float h = b2.y - b0.y;
            if (w <= 0f || h <= 0f || screen.width <= 0f || screen.height <= 0f) return false;
            content = new Rect(b0.x + w * visibleLeft, b0.y, w * (visibleRight - visibleLeft), h);
            return content.width > 0f;
        }

        /// <summary>
        /// 흐린 판이 화면에 그려지는 칸. 그림의 보이는 부분(content)을 비율을 지킨 채 화면(screen)을 꼭 덮게 키우고, zoom배 더 키운다.
        /// 가운데는 보이는 부분의 가운데와 같다.
        /// </summary>
        public static Rect FillRect(Rect content, Rect screen, float zoom)
        {
            float s = Mathf.Max(screen.width / content.width, screen.height / content.height) * Mathf.Max(1f, zoom);
            var fill = new Rect(0f, 0f, content.width * s, content.height * s);
            fill.center = content.center;
            return fill;
        }

        /// <summary>화면 칸 target에 흐린 판의 어느 부분이 오는지(RawImage.uvRect). fill은 FillRect의 칸이다.</summary>
        public static Rect UvRect(Rect target, Rect fill)
        {
            return new Rect((target.xMin - fill.xMin) / fill.width, (target.yMin - fill.yMin) / fill.height,
                target.width / fill.width, target.height / fill.height);
        }

        void Build(Sprite sprite)
        {
            ReleaseBlurred();
            builtFor = sprite;
            Texture src = sprite != null ? sprite.texture : null;
            if (src == null || src.width <= 0 || src.height <= 0) return;
            Rect tr = sprite.textureRect;
            float l = visibleLeft;
            float r = visibleRight;
            var scale = new Vector2(tr.width * (r - l) / src.width, tr.height / src.height);
            var offset = new Vector2((tr.x + tr.width * l) / src.width, tr.y / src.height);
            int target = Mathf.Max(2, VnBackgroundFillSettings.BlurWidth);

            // 보이는 부분만 오려 반 크기로 옮긴 뒤, 반씩 줄여 target 너비 가까이까지 작게 한다. 줄일 때마다 네 점이 한 점으로 섞여 흐려진다.
            RenderTexture cur = Temp(Mathf.Max(1, Mathf.RoundToInt(tr.width * (r - l) * 0.5f)), Mathf.Max(1, Mathf.RoundToInt(tr.height * 0.5f)));
            Graphics.Blit(src, cur, scale, offset);
            while (cur.width / 2 >= target && cur.height / 2 >= 1)
            {
                RenderTexture next = Temp(cur.width / 2, cur.height / 2);
                Graphics.Blit(cur, next);
                RenderTexture.ReleaseTemporary(cur);
                cur = next;
            }
            // 두 배씩 다시 키워 흐림을 부드럽게 편다.
            int ups = Mathf.Clamp(VnBackgroundFillSettings.UpsampleSteps, 0, 4);
            for (int i = 0; i < ups; i++)
            {
                RenderTexture next = Temp(cur.width * 2, cur.height * 2);
                Graphics.Blit(cur, next);
                RenderTexture.ReleaseTemporary(cur);
                cur = next;
            }
            blurred = new RenderTexture(cur.width, cur.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "Background Fill Blur",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            blurred.Create();
            Graphics.Blit(cur, blurred);
            RenderTexture.ReleaseTemporary(cur);
        }

        static RenderTexture Temp(int w, int h)
        {
            RenderTexture t = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void ReleaseBlurred()
        {
            if (blurred == null) return;
            blurred.Release();
            Destroy(blurred);
            blurred = null;
        }
    }
}
