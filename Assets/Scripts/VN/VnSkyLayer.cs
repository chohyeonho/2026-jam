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
        static readonly int ZoomId = Shader.PropertyToID("_Zoom");

        Image background;
        Image sky;
        Material material;
        bool shown;

        // 배경 그림 한 장 전체를 일렁일 때(VnSkyLayerSettings.WholeRippleBackgrounds) 배경 그림에 거는 재질과, 걸기 전 그 그림의 재질.
        Material wholeMaterial;
        Image wholeOn;
        Material wholeWas;

        /// <summary>배경 그림 한 장 전체가 일렁이고 있으면 참. 시험이 읽는다.</summary>
        public bool WholeShown => wholeOn != null && wholeMaterial != null && wholeOn.material == wholeMaterial;

        /// <summary>하늘 겹 그림. 아직 만들지 않았으면 null. 시험이 읽는다.</summary>
        public Image Sky => sky;

        /// <summary>하늘 겹이 켜져 있으면 참.</summary>
        public bool Shown => shown && sky != null && sky.enabled;

        /// <summary>지금 물결의 자리(라디안). 실제 시간으로 흘러 일시정지 중에도 멈추지 않는다.</summary>
        public static float Phase => Time.unscaledTime * VnSkyLayerSettings.Speed;

        /// <summary>배경 그림 한 장 전체가 일렁일 때 물결의 자리(라디안). 하늘 겹보다 조금 빠르다(VnSkyLayerSettings.WholeSpeed).</summary>
        public static float WholePhase => Time.unscaledTime * VnSkyLayerSettings.WholeSpeed;

        /// <summary>
        /// background 뒤에 skySprite를 깐다. skySprite가 null이면 하늘 겹을 끈다.
        /// rippleWhole이 참이면 background 그림 한 장 전체에 같은 셰이더를 걸어 일렁이게 하고, 거짓이면 걸기 전 재질로 되돌린다.
        /// </summary>
        public void Show(Image background, Sprite skySprite, bool rippleWhole = false)
        {
            this.background = background;
            ShowWhole(background, rippleWhole);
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

            Shader shader = LoadShader();
            if (shader != null)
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

        static Shader LoadShader()
        {
            Shader shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find(ShaderName);
            return shader != null && shader.isSupported ? shader : null;
        }

        // 배경 그림 한 장 전체에 일렁이는 재질을 걸거나(on), 걸기 전 재질로 되돌린다.
        // 대사 중 배경 낮추기 막, 초상, 대사창은 배경 그림의 재질을 쓰지 않으므로 움직이지 않는다.
        void ShowWhole(Image target, bool on)
        {
            if (wholeOn != null && (!on || wholeOn != target))
            {
                if (wholeOn.material == wholeMaterial) wholeOn.material = wholeWas;
                wholeOn = null;
                wholeWas = null;
            }
            if (!on || target == null) return;
            if (wholeMaterial == null)
            {
                Shader shader = LoadShader();
                if (shader == null)
                {
                    Debug.LogWarning("VnSkyLayer: 셰이더 " + ShaderName + "가 없어 배경 그림을 일렁임 없이 그린다", this);
                    return;
                }
                wholeMaterial = new Material(shader) { name = "VnSkyRipple whole (instance)" };
            }
            if (wholeOn == null)
            {
                wholeOn = target;
                // 장면에 따로 건 재질이 없으면(기본 UI 재질) 되돌릴 때 null 로 둔다.
                wholeWas = target.material == target.defaultMaterial ? null : target.material;
            }
            if (target.material != wholeMaterial) target.material = wholeMaterial;
            FollowWhole();
        }

        void FollowWhole()
        {
            if (wholeOn == null || wholeMaterial == null) return;
            Sprite s = wholeOn.sprite;
            Vector2 size = s != null ? s.rect.size : Vector2.zero;
            float aspect = size.y > 0f ? size.x / size.y : 16f / 9f;
            float zoom = Mathf.Max(1f, VnSkyLayerSettings.WholeOverscan);
            float phase = WholePhase;
            float amplitude = VnSkyLayerSettings.WholeAmplitude;
            Set(wholeMaterial, aspect, zoom, phase, amplitude);
            Material drawn = wholeOn.materialForRendering;
            if (drawn != null && drawn != wholeMaterial) Set(drawn, aspect, zoom, phase, amplitude);
        }

        void LateUpdate()
        {
            FollowWhole();
            if (sky == null) return;
            Follow();
        }

        void OnDestroy()
        {
            if (wholeOn != null && wholeOn.material == wholeMaterial) wholeOn.material = wholeWas;
            if (sky != null) Destroy(sky.gameObject);
            if (material != null) Destroy(material);
            if (wholeMaterial != null) Destroy(wholeMaterial);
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
            float over = Mathf.Max(1f, VnSkyLayerSettings.SkyOverscan);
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
                SetSky(material, skyAspect);
                Material drawn = sky.materialForRendering;
                if (drawn != null && drawn != material) SetSky(drawn, skyAspect);
            }
        }

        /// <summary>밤하늘 겹의 물결 자리(라디안). 공용 Phase 와 같되 SkySpeed 로 흐른다.</summary>
        public static float SkyPhase => Time.unscaledTime * VnSkyLayerSettings.SkySpeed;

        // 밤하늘 겹만의 세기와 빠르기(SkyPhase, SkyAmplitude). 그림 한 장 전체 일렁임은 FollowWhole 이 Whole 값으로 넣는다.
        static void SetSky(Material m, float aspect)
        {
            Set(m, aspect, 1f, SkyPhase, VnSkyLayerSettings.SkyAmplitude);
        }

        static void Set(Material m, float aspect, float zoom, float phase, float amplitude)
        {
            m.SetFloat(ZoomId, zoom);
            m.SetFloat(PhaseId, phase);
            m.SetFloat(AmplitudeId, amplitude);
            m.SetFloat(FrequencyId, VnSkyLayerSettings.RippleFrequency);
            m.SetFloat(CrossId, VnSkyLayerSettings.CrossRipple);
            m.SetFloat(AspectId, aspect);
        }
    }
}
