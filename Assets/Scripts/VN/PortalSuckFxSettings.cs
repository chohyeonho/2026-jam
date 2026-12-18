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
        public Vector2 center = new Vector2(0.502f, 0.474f);
        [Tooltip("타원의 반지름. x 는 그림 너비에 대한, y 는 그림 높이에 대한 비율")]
        public Vector2 radius = new Vector2(0.295f, 0.296f);
        [Tooltip("타원이 기운 각도, 도. 시계 반대 방향이 +")]
        public float tiltDegrees = -2f;
        [Tooltip("둘레 가까이에서 효과가 흐려지는 폭. 0에 가까우면 칼같이 잘리고, 크면 둘레에서 일찍 흐려진다")]
        [Range(0.001f, 1f)] public float feather = 0.15f;

        [Header("효과")]
        [Tooltip("프레임을 쓸 pixelfx 효과")]
        public PixelFxAsset effect;
        [Tooltip("타원 안에만 그리는 UI 셰이더(BeforeJam/VN/PortalSuckFx)")]
        public Shader shader;
        [Tooltip("한꺼번에 떠 있는 빛의 수")]
        [Range(1, 64)] public int count = 14;
        [Tooltip("빛 하나가 둘레에서 가운데까지 가는 데 걸리는 초")]
        [Min(0.05f)] public float travelSeconds = 1.8f;
        [Tooltip("가운데로 가는 동안 도는 바퀴 수. 0이면 곧게 들어간다")]
        public float swirlTurns = 0.4f;
        [Tooltip("빛이 나타나는 자리. 1이 타원 둘레, 0이 가운데")]
        [Range(0f, 1.5f)] public float startRadius = 0.95f;
        [Tooltip("빛이 사라지는 자리. 1이 타원 둘레, 0이 가운데")]
        [Range(0f, 1f)] public float endRadius = 0.04f;
        [Tooltip("빛 하나의 그림 높이. 타원 높이에 대한 비율")]
        [Min(0.01f)] public float moteSize = 0.4f;
        [Tooltip("가운데에 닿을 때의 크기 배율. 1보다 작으면 들어가며 작아진다")]
        [Range(0.05f, 1f)] public float endScale = 0.3f;
        [Tooltip("효과의 어느 프레임부터 쓸지(0은 첫 프레임, 1은 마지막)")]
        [Range(0f, 1f)] public float frameFrom = 0f;
        [Tooltip("효과의 어느 프레임까지 쓸지. 둘레에서 가운데로 가며 frameFrom 에서 여기까지 넘어간다")]
        [Range(0f, 1f)] public float frameTo = 0.6f;
        [Tooltip("그림의 오른쪽을 가는 길의 뒤쪽에 맞춘 뒤 더 돌리는 각도, 도")]
        public float spriteAngleOffset = 0f;
        [Tooltip("나타날 때 서서히 켜지는 구간(가는 길의 비율)")]
        [Range(0f, 0.5f)] public float fadeIn = 0.12f;
        [Tooltip("가운데에서 서서히 꺼지는 구간(가는 길의 비율)")]
        [Range(0f, 0.5f)] public float fadeOut = 0.2f;
        [Tooltip("색상환에서 돌리는 각도, 도")]
        [Range(-180f, 180f)] public float hueShift = 150f;
        [Tooltip("밝기")]
        [Min(0f)] public float intensity = 1f;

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
        static readonly int EllipseCenterId = Shader.PropertyToID("_EllipseCenter");
        static readonly int EllipseAxisXId = Shader.PropertyToID("_EllipseAxisX");
        static readonly int EllipseAxisYId = Shader.PropertyToID("_EllipseAxisY");
        static readonly int FeatherId = Shader.PropertyToID("_Feather");
        static readonly int HueShiftId = Shader.PropertyToID("_HueShift");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        static PortalSuckFxSettings loaded;
        static bool looked;

        PortalSuckFxSettings settings;
        RectTransform rect;
        Image[] motes = new Image[0];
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
            if (motes.Length != want)
            {
                for (int i = 0; i < motes.Length; i++)
                    if (motes[i] != null) Remove(motes[i].gameObject);
                motes = new Image[want];
                for (int i = 0; i < want; i++)
                {
                    var go = new GameObject("Mote", typeof(RectTransform));
                    go.layer = gameObject.layer;
                    go.transform.SetParent(transform, false);
                    var r = (RectTransform)go.transform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    Image image = go.AddComponent<Image>();
                    image.raycastTarget = false;
                    image.material = material;
                    motes[i] = image;
                }
            }
            Apply();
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
            if (motes.Length != Mathf.Clamp(settings.count, 1, 64)) Build(settings);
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
        }

        // 가는 길: 갈수록 빨라지며(p 제곱) 둘레에서 가운데로, 돌면서 들어간다.
        Vector2 Point(float p, float angle, float halfW, float halfH)
        {
            float eased = p * p;
            float radius = Mathf.Lerp(settings.startRadius, settings.endRadius, eased);
            float a = angle + settings.swirlTurns * Mathf.PI * 2f * eased;
            return new Vector2(Mathf.Cos(a) * radius * halfW, Mathf.Sin(a) * radius * halfH);
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.5453f, 1f);
    }
}
