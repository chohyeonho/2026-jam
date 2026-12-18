// 차원문 배경 위의 빨려 드는 효과. 고양이 차원문 그림이 배경으로 떠 있는 동안, 타원 거울 안에서만 작은 빛들이 둘레에서 가운데로 돌며 빨려 든다.
// 게임에 든 pixelfx 효과에는 안으로 모여드는 것이 없어서, 든 효과 하나(hit-spark)의 프레임을 여러 개 띄워 둘레에서 가운데로 움직인다.
// VN 화면은 캔버스(Image)라 SpriteRenderer 인 PixelFxPlayer 를 그대로 쓰지 못한다. 그래서 효과의 프레임을 Image 로 그리고,
// 타원 가림은 셰이더(BeforeJam/VN/PortalSuckFx)가 한다. 조작도 대사 흐름도 건드리지 않는다.
// 켜고 끄는 곳은 VisualNovelStage.ShowBackground 한 줄이다: 배경이 차원문 그림이면 만들고, 다른 그림이면 없앤다.
// 값은 Resources 의 PortalSuckFxSettings 에셋에 있다. 에셋이 없으면 효과는 나오지 않는다.
using System;
using Jam.Core.Effects;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.VN
{
    [CreateAssetMenu(menuName = "BeforeJam/VN/Portal Suck Fx Settings", fileName = "PortalSuckFxSettings")]
    public sealed class PortalSuckFxSettings : ScriptableObject
    {
        public const string ResourcePath = "PortalSuckFxSettings";

        [Header("언제 켜나")]
        [Tooltip("이 그림이 배경이면 효과를 켠다. 그림 파일을 새로 들이면 여기에 넣는다")]
        public Sprite[] portalSprites = Array.Empty<Sprite>();
        [Tooltip("배경 그림의 이름에 이 글이 들어 있어도 켠다(대소문자 안 가림). 비우면 위 목록만 본다")]
        public string spriteNameContains = "CatPortal";

        [Header("타원 거울의 자리(배경 그림에 대한 비율)")]
        [Tooltip("타원의 가운데. 그림의 왼쪽 아래가 (0,0), 오른쪽 위가 (1,1)")]
        public Vector2 center = new Vector2(0.5f, 0.486f);
        [Tooltip("타원의 반지름. x 는 그림 너비에 대한, y 는 그림 높이에 대한 비율")]
        public Vector2 radius = new Vector2(0.126f, 0.278f);
        [Tooltip("타원이 기운 각도, 도. 시계 반대 방향이 +")]
        public float tiltDegrees = 0f;
        [Tooltip("둘레 가까이에서 효과가 흐려지는 폭. 0에 가까우면 칼같이 잘리고, 크면 둘레에서 일찍 흐려진다")]
        [Range(0.001f, 1f)] public float feather = 0.15f;

        [Header("효과")]
        [Tooltip("프레임을 쓸 pixelfx 효과")]
        public PixelFxAsset effect;
        [Tooltip("타원 안에만 그리는 UI 셰이더(BeforeJam/VN/PortalSuckFx)")]
        public Shader shader;
        [Tooltip("한꺼번에 떠 있는 빛의 수")]
        [Range(1, 64)] public int count = 24;
        [Tooltip("빛 하나가 둘레에서 가운데까지 가는 데 걸리는 초")]
        [Min(0.05f)] public float travelSeconds = 2.4f;
        [Tooltip("가운데로 가는 동안 도는 바퀴 수. 0이면 곧게 들어간다")]
        public float swirlTurns = 1.25f;
        [Tooltip("가운데로 갈수록 빨라지는 정도. 1이면 고른 빠르기, 클수록 둘레에서 느리고 가운데에서 빠르다")]
        [Range(1f, 5f)] public float accelerate = 2.5f;
        [Tooltip("빛 하나 뒤에 끌리는 꼬리의 칸 수. 0이면 꼬리가 없다")]
        [Range(0, 24)] public int tailSegments = 20;
        [Tooltip("꼬리 길이의 위쪽 끝(가는 길의 비율). 칸은 서로 닿게 놓이므로 실제 길이는 칸 수와 칸 크기로 정해지고, 이 값을 넘지 않는다")]
        [Range(0f, 0.5f)] public float tailLength = 0.1f;
        [Tooltip("꼬리 한 칸의 크기. 타원 높이에 대한 비율. 꼬리는 이 크기의 모눈에 맞춰 끊겨 놓인다")]
        [Range(0.002f, 0.05f)] public float pixelCell = 0.0095f;
        [Tooltip("빛이 나타나는 자리. 1이 타원 둘레, 0이 가운데")]
        [Range(0f, 1.5f)] public float startRadius = 0.95f;
        [Tooltip("빛이 사라지는 자리. 1이 타원 둘레, 0이 가운데")]
        [Range(0f, 1f)] public float endRadius = 0.04f;
        [Tooltip("빛 하나의 그림 높이. 타원 높이에 대한 비율")]
        [Min(0.01f)] public float moteSize = 0.22f;
        [Tooltip("가운데에 닿을 때의 크기 배율. 1보다 작으면 들어가며 작아진다")]
        [Range(0.05f, 1f)] public float endScale = 0.4f;
        [Tooltip("효과의 어느 프레임부터 쓸지(0은 첫 프레임, 1은 마지막)")]
        [Range(0f, 1f)] public float frameFrom = 0f;
        [Tooltip("효과의 어느 프레임까지 쓸지. 둘레에서 가운데로 가며 frameFrom 에서 여기까지 넘어간다")]
        [Range(0f, 1f)] public float frameTo = 0.6f;
        [Tooltip("그림의 오른쪽을 가는 길의 뒤쪽에 맞춘 뒤 더 돌리는 각도, 도")]
        public float spriteAngleOffset = 0f;
        [Tooltip("나타날 때 서서히 켜지는 구간(가는 길의 비율)")]
        [Range(0f, 0.5f)] public float fadeIn = 0.08f;
        [Tooltip("가운데에서 서서히 꺼지는 구간(가는 길의 비율)")]
        [Range(0f, 0.5f)] public float fadeOut = 0.15f;
        [Tooltip("색상환에서 돌리는 각도, 도. whiten 이 1이면 쓰이지 않는다")]
        [Range(-180f, 180f)] public float hueShift = 0f;
        [Tooltip("빛의 빛깔. 그림의 보라와 갈리게 밝은 연보라")]
        public Color glowColor = new Color(0.86f, 0.76f, 1f, 1f);
        [Tooltip("효과 그림의 제 색을 버리고 위 빛깔로 칠하는 정도. 1이면 다 그 빛깔이다")]
        [Range(0f, 1f)] public float whiten = 1f;
        [Tooltip("밝기")]
        [Min(0f)] public float intensity = 1.25f;

        public bool Matches(Sprite sprite)
        {
            if (sprite == null) return false;
            if (portalSprites != null)
            {
                for (int i = 0; i < portalSprites.Length; i++)
                    if (portalSprites[i] == sprite) return true;
            }
            return !string.IsNullOrEmpty(spriteNameContains)
                && sprite.name.IndexOf(spriteNameContains, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    /// <summary>배경 Image 의 자식으로 붙어, 타원 자리에 놓인 칸 안에서 빛들을 둘레에서 가운데로 움직인다.</summary>
    public sealed class PortalSuckFx : MonoBehaviour
    {
        public const string ObjectName = "Portal Suck Fx";
        const float GoldenAngle = 2.399963f;
        const float TailEndSize = 0.6f; // 꼬리 끝 칸의 크기(머리 쪽 칸에 대한 배율)
        const float TailFadePower = 1.5f; // 꼬리 불투명도가 끝으로 가며 주는 빠르기(1이면 고르게, 클수록 빨리 준다)
        const float TailStep = 0.9f; // 이웃 꼬리 칸 사이의 거리(칸 크기에 대한 배율). 1보다 작아 서로 닿는다
        static readonly int EllipseCenterId = Shader.PropertyToID("_EllipseCenter");
        static readonly int EllipseAxisXId = Shader.PropertyToID("_EllipseAxisX");
        static readonly int EllipseAxisYId = Shader.PropertyToID("_EllipseAxisY");
        static readonly int FeatherId = Shader.PropertyToID("_Feather");
        static readonly int HueShiftId = Shader.PropertyToID("_HueShift");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
        static readonly int WhitenId = Shader.PropertyToID("_Whiten");

        static PortalSuckFxSettings loaded;
        static bool looked;

        PortalSuckFxSettings settings;
        RectTransform rect;
        Image[] motes = new Image[0];
        Image[] tails = new Image[0]; // 빛 하나마다 tailPer 칸씩, 머리에 가까운 칸부터
        int tailPer;
        Material material;
        float clock;
        readonly Vector3[] corners = new Vector3[4];

        /// <summary>효과가 돈 시간, 초.</summary>
        public float Clock => clock;
        public int MoteCount => motes.Length;

        /// <summary>배경이 바뀔 때 부른다. 차원문 그림이면 효과를 만들고(이미 있으면 그대로 둔다), 아니면 없앤다.</summary>
        public static PortalSuckFx Sync(Image background, Sprite sprite, PortalSuckFxSettings use = null)
        {
            if (background == null) return null;
            Transform old = background.transform.Find(ObjectName);
            PortalSuckFx fx = old != null ? old.GetComponent<PortalSuckFx>() : null;
            if (use == null) use = Load();
            bool on = use != null && use.shader != null && use.effect != null && use.effect.FrameCount > 0 && use.Matches(sprite);
            if (!on)
            {
                if (old != null) Remove(old.gameObject);
                return null;
            }
            if (fx == null)
            {
                if (old != null) Remove(old.gameObject);
                var go = new GameObject(ObjectName, typeof(RectTransform));
                go.layer = background.gameObject.layer;
                go.transform.SetParent(background.transform, false);
                fx = go.AddComponent<PortalSuckFx>();
            }
            fx.Build(use);
            return fx;
        }

        static PortalSuckFxSettings Load()
        {
            if (!looked || loaded == null)
            {
                looked = true;
                loaded = Resources.Load<PortalSuckFxSettings>(PortalSuckFxSettings.ResourcePath);
            }
            return loaded;
        }

        static void Remove(GameObject go)
        {
            // 파괴는 프레임 끝에 되므로, 같은 프레임에 다시 찾지 않게 이름을 바꾸고 끈다.
            go.name = ObjectName + " (끝)";
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        void Build(PortalSuckFxSettings use)
        {
            settings = use;
            rect = (RectTransform)transform;
            if (material == null || material.shader != settings.shader)
            {
                DropMaterial();
                material = new Material(settings.shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            int want = Mathf.Clamp(settings.count, 1, 64);
            int wantTail = Mathf.Clamp(settings.tailSegments, 0, 24);
            if (motes.Length != want || tailPer != wantTail)
            {
                for (int i = 0; i < motes.Length; i++)
                    if (motes[i] != null) Remove(motes[i].gameObject);
                for (int i = 0; i < tails.Length; i++)
                    if (tails[i] != null) Remove(tails[i].gameObject);
                tailPer = wantTail;
                // 꼬리를 먼저 만들어 머리가 그 위에 그려지게 한다.
                tails = new Image[want * tailPer];
                for (int i = 0; i < tails.Length; i++) tails[i] = NewImage("Tail");
                motes = new Image[want];
                for (int i = 0; i < want; i++) motes[i] = NewImage("Mote");
            }
            for (int i = 0; i < motes.Length; i++)
                if (motes[i] != null) motes[i].material = material;
            for (int i = 0; i < tails.Length; i++)
                if (tails[i] != null) tails[i].material = material;
            Apply();
        }

        Image NewImage(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.material = material;
            return image;
        }

        void OnDestroy() => DropMaterial();

        void DropMaterial()
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
            material = null;
        }

        void Update()
        {
            if (settings == null) return;
            if (motes.Length != Mathf.Clamp(settings.count, 1, 64) || tailPer != Mathf.Clamp(settings.tailSegments, 0, 24)) Build(settings);
            clock += Time.deltaTime;
            Apply();
        }

        /// <summary>효과를 그 시간의 모습으로 놓는다. 확인용 그림을 찍을 때 쓴다.</summary>
        public void SetTime(float seconds)
        {
            clock = seconds;
            if (settings != null) Apply();
        }

        void Apply()
        {
            // 타원 칸: 배경 그림 칸에 대한 비율로 놓여, 그림이 화면에 놓이는 크기를 따라간다.
            Vector2 min = settings.center - settings.radius, max = settings.center + settings.radius;
            if (rect.anchorMin != min) rect.anchorMin = min;
            if (rect.anchorMax != max) rect.anchorMax = max;
            if (rect.offsetMin != Vector2.zero) rect.offsetMin = Vector2.zero;
            if (rect.offsetMax != Vector2.zero) rect.offsetMax = Vector2.zero;
            Quaternion tilt = Quaternion.Euler(0f, 0f, settings.tiltDegrees);
            if (rect.localRotation != tilt) rect.localRotation = tilt;

            Rect area = rect.rect;
            float halfW = area.width * 0.5f, halfH = area.height * 0.5f;
            PixelFxAsset effect = settings.effect;
            int frames = effect != null ? effect.FrameCount : 0;
            float travel = Mathf.Max(0.05f, settings.travelSeconds);
            int n = motes.Length;
            for (int i = 0; i < n; i++)
            {
                Image image = motes[i];
                if (image == null) continue;
                float p = Mathf.Repeat(clock / travel + (i + Hash(i) * 0.6f) / n, 1f);
                float angle = Hash(i + 101) * Mathf.PI * 2f + i * GoldenAngle;
                Vector2 at = Point(p, angle, halfW, halfH);
                Vector2 back = at - Point(Mathf.Min(1f, p + 0.02f), angle, halfW, halfH);
                if (back.sqrMagnitude < 1e-6f) back = at;
                int frame = frames > 0
                    ? Mathf.Clamp(Mathf.FloorToInt(Mathf.Lerp(settings.frameFrom, settings.frameTo, p) * frames), 0, frames - 1)
                    : -1;
                Sprite sprite = frame >= 0 ? effect.frames[frame] : null;
                float fade = Mathf.SmoothStep(0f, 1f, settings.fadeIn > 0f ? p / settings.fadeIn : 1f)
                    * (1f - Mathf.SmoothStep(0f, 1f, settings.fadeOut > 0f ? (p - (1f - settings.fadeOut)) / settings.fadeOut : 0f));
                // 꼬리: 머리가 지나온 길 위에 칸을 놓는다. 길이 휘므로 꼬리도 휜다. 자리는 모눈에 맞춰 끊고, 칸은 돌리지 않는다.
                float cellSize = Mathf.Max(1f, area.height * settings.pixelCell);
                // 칸 사이가 벌어지지 않게, 다음 칸은 길을 따라 그 칸의 크기만큼만 뒤에 놓는다(이웃 칸과 닿는다).
                // 그래서 꼬리의 길이는 칸 수와 칸 크기로 정해지고, tailLength 는 그 길이의 위쪽 끝(가는 길의 비율)이다.
                float snap = cellSize * 0.5f; // 줄어든 칸도 이웃과 닿게 반 칸 모눈에 맞춘다
                float q = p;
                for (int k = 0; k < tailPer; k++)
                {
                    Image seg = tails[i * tailPer + k];
                    if (seg == null) continue;
                    // 머리에서 멀수록 옅고 가늘다: 불투명도는 끝으로 갈수록 줄고, 칸은 끝에서 TailEndSize 배까지 줄어든다.
                    float along = (float)k / tailPer;
                    float fullSide = cellSize * Mathf.Lerp(1f, TailEndSize, along);
                    const float probe = 0.01f;
                    float speed = (Point(q, angle, halfW, halfH) - Point(q - probe, angle, halfW, halfH)).magnitude / probe;
                    q -= speed > 1e-3f ? Mathf.Min(fullSide * TailStep / speed, settings.tailLength) : settings.tailLength;
                    // 가운데에서 꺼지는 구간에서는 칸도 같이 줄어 사라진다(크고 옅은 칸이 가운데에 남지 않게).
                    float nearEnd = 1f - Mathf.SmoothStep(0f, 1f, settings.fadeOut > 0f ? (q - (1f - settings.fadeOut)) / settings.fadeOut : 0f);
                    float segFade = fade * Mathf.Pow(1f - along, TailFadePower) * nearEnd;
                    float side = fullSide * nearEnd;
                    bool segShow = q > 0f && p - q <= settings.tailLength && segFade > 0.001f && side >= 0.5f;
                    if (seg.enabled != segShow) seg.enabled = segShow;
                    if (!segShow) continue;
                    Vector2 where = Point(q, angle, halfW, halfH);
                    where.x = Mathf.Round(where.x / snap) * snap;
                    where.y = Mathf.Round(where.y / snap) * snap;
                    RectTransform sr = seg.rectTransform;
                    sr.sizeDelta = new Vector2(side, side);
                    sr.anchoredPosition = where;
                    seg.color = new Color(1f, 1f, 1f, segFade);
                }

                bool show = sprite != null && fade > 0.001f;
                if (image.enabled != show) image.enabled = show;
                if (!show) continue;

                if (image.sprite != sprite) image.sprite = sprite;
                Rect cell = sprite.rect;
                float height = area.height * settings.moteSize * Mathf.Lerp(1f, settings.endScale, p);
                float width = cell.height > 0f ? height * cell.width / cell.height : height;
                RectTransform r = image.rectTransform;
                r.pivot = new Vector2(cell.width > 0f ? sprite.pivot.x / cell.width : 0.5f,
                    cell.height > 0f ? sprite.pivot.y / cell.height : 0.5f);
                r.sizeDelta = new Vector2(width, height);
                r.anchoredPosition = at;
                r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg + settings.spriteAngleOffset);
                image.color = new Color(1f, 1f, 1f, fade);
            }

            if (material == null) return;
            rect.GetWorldCorners(corners); // 0 왼쪽 아래, 1 왼쪽 위, 2 오른쪽 위, 3 오른쪽 아래
            // 캔버스는 그림의 꼭짓점을 뿌리 캔버스의 좌표로 묶어 그린다(RectMask2D 의 자르기와 같다). 그래서 타원도 그 좌표로 넘긴다.
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                Transform root = canvas.rootCanvas.transform;
                for (int i = 0; i < 4; i++) corners[i] = root.InverseTransformPoint(corners[i]);
            }
            Vector3 middle = (corners[0] + corners[2]) * 0.5f;
            Vector3 right = (corners[3] - corners[0]) * 0.5f;
            Vector3 up = (corners[1] - corners[0]) * 0.5f;
            material.SetVector(EllipseCenterId, middle);
            material.SetVector(EllipseAxisXId, right / Mathf.Max(right.sqrMagnitude, 1e-12f));
            material.SetVector(EllipseAxisYId, up / Mathf.Max(up.sqrMagnitude, 1e-12f));
            material.SetFloat(FeatherId, settings.feather);
            material.SetFloat(HueShiftId, settings.hueShift);
            material.SetFloat(IntensityId, settings.intensity);
            material.SetColor(GlowColorId, settings.glowColor);
            material.SetFloat(WhitenId, settings.whiten);
        }

        // 가는 길: 갈수록 빨라지며(p 의 accelerate 제곱) 둘레에서 가운데로, 돌면서 들어간다.
        Vector2 Point(float p, float angle, float halfW, float halfH)
        {
            float eased = Mathf.Pow(Mathf.Clamp01(p), Mathf.Max(1f, settings.accelerate));
            float radius = Mathf.Lerp(settings.startRadius, settings.endRadius, eased);
            float a = angle + settings.swirlTurns * Mathf.PI * 2f * eased;
            return new Vector2(Mathf.Cos(a) * radius * halfW, Mathf.Sin(a) * radius * halfH);
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.5453f, 1f);
    }
}
