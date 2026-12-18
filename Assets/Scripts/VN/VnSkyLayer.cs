// 배경 뒤에 까는 하늘 겹. 앞 배경 그림(하늘을 오려 낸 누끼) 뒤에 하늘 그림을 깔고 셰이더(BeforeJam/VN/SkyRipple)로 멈추지 않고 천천히 일렁이게 한다.
// VisualNovelStage.ShowBackground가 배경 목록 칸의 sky 그림이 있을 때 켜고, 없는 배경으로 바뀌면 끈다.
// 셰이더는 Assets/Art/Stage/VN/Resources/VnSkyRipple.shader 에 있고 Resources 로 불러 빌드에도 든다. 값은 VnSkyLayerSettings 한 곳에 있다.
// 화면을 흔들거나 번쩍이게 하지 않는다. 그림을 조금씩 밀기만 하고 흐리거나 밝기를 바꾸지 않는다.
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.VN
{
    // 배경 그림의 자리와 크기가 정해진 뒤(AspectRatioFitter, VisualNovelStage)에 따라간다.
    [DefaultExecutionOrder(900)]
    public sealed class VnSkyLayer : MonoBehaviour
    {
        public const string ShaderResource = "VnSkyRipple";
        public const string ShaderName = "BeforeJam/VN/SkyRipple";

        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static readonly int AmplitudeId = Shader.PropertyToID("_Amplitude");
        static readonly int FrequencyId = Shader.PropertyToID("_RippleFreq");
        static readonly int CrossId = Shader.PropertyToID("_Cross");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");

        Image background;
        Image sky;
        Material material;
        bool shown;

        /// <summary>하늘 겹 그림. 아직 만들지 않았으면 null. 시험이 읽는다.</summary>
        public Image Sky => sky;

        /// <summary>하늘 겹이 켜져 있으면 참.</summary>
        public bool Shown => shown && sky != null && sky.enabled;

        /// <summary>지금 물결의 자리(라디안). 실제 시간으로 흘러 일시정지 중에도 멈추지 않는다.</summary>
        public static float Phase => Time.unscaledTime * VnSkyLayerSettings.Speed;

        /// <summary>background 뒤에 skySprite를 깐다. skySprite가 null이면 하늘 겹을 끈다.</summary>
        public void Show(Image background, Sprite skySprite)
        {
            this.background = background;
            if (skySprite == null || background == null)
            {
                shown = false;
                if (sky != null) sky.enabled = false;
                return;
            }
            if (sky == null) sky = MakeSky(background.transform.parent);
            sky.sprite = skySprite;
            shown = true;
            Follow();
        }

        Image MakeSky(Transform parent)
        {
            var go = new GameObject("Background Sky", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent != null ? parent.gameObject.layer : gameObject.layer;
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);

            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find(ShaderName);
            if (shader != null && shader.isSupported)
            {
                material = new Material(shader) { name = "VnSkyRipple (instance)" };
                image.material = material;
            }
            else
            {
                Debug.LogWarning("VnSkyLayer: 셰이더 " + ShaderName + "가 없어 하늘 겹을 일렁임 없이 깐다", this);
            }
            return image;
        }

        void LateUpdate()
        {
            if (sky == null) return;
            Follow();
        }

        void OnDestroy()
        {
            if (sky != null) Destroy(sky.gameObject);
            if (material != null) Destroy(material);
        }

        // 배경 그림 바로 뒤 차례에, 배경 그림이 그려진 칸을 비율을 지킨 채 덮고 Overscan만큼 더 크게 둔다.
        void Follow()
        {
            bool on = shown && background != null && background.isActiveAndEnabled && sky.sprite != null;
            sky.enabled = on;
            if (!on) return;

            Transform bt = background.transform;
            if (sky.transform.parent != bt.parent) sky.transform.SetParent(bt.parent, false);
            int at = bt.GetSiblingIndex();
            int mine = sky.transform.GetSiblingIndex();
            // 앞에 있으면 빠지는 동안 배경이 한 칸 당겨지므로 at - 1에, 뒤에 있으면 at에 넣어 배경 바로 앞 차례(화면에서는 바로 뒤)에 둔다.
            if (mine != at - 1) sky.transform.SetSiblingIndex(mine < at ? at - 1 : at);

            RectTransform br = background.rectTransform;
            Rect rect = br.rect;
            Vector2 scale = br.localScale;
            float w = Mathf.Abs(rect.width * scale.x);
            float h = Mathf.Abs(rect.height * scale.y);
            Vector2 skySize = sky.sprite.rect.size;
            float skyAspect = skySize.y > 0f ? skySize.x / skySize.y : 16f / 9f;
            float over = Mathf.Max(1f, VnSkyLayerSettings.Overscan);
            Vector2 size = (h > 0f && w / h > skyAspect) ? new Vector2(w, w / skyAspect) : new Vector2(h * skyAspect, h);
            RectTransform sr = sky.rectTransform;
            sr.sizeDelta = size * over;
            sr.localScale = Vector3.one;
            sr.localRotation = br.localRotation;
            sr.localPosition = br.localPosition + (Vector3)Vector2.Scale(rect.center, scale);

            Color c = background.color;
            sky.color = new Color(1f, 1f, 1f, c.a);

            if (material != null)
            {
                Set(material, skyAspect);
                Material drawn = sky.materialForRendering;
                if (drawn != null && drawn != material) Set(drawn, skyAspect);
            }
        }

        static void Set(Material m, float aspect)
        {
            m.SetFloat(PhaseId, Phase);
            m.SetFloat(AmplitudeId, VnSkyLayerSettings.Amplitude);
            m.SetFloat(FrequencyId, VnSkyLayerSettings.RippleFrequency);
            m.SetFloat(CrossId, VnSkyLayerSettings.CrossRipple);
            m.SetFloat(AspectId, aspect);
        }
    }
}
