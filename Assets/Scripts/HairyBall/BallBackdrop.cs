// 털난 공 무대의 배경 판: 방 그림 한 장을 자기 재질로 그리는 사각형 하나.
// 공의 자식이 아니고 카메라 앞 먼 곳에 카메라를 마주 보게 놓여, 공을 돌려도 화면에 고정되어 있다.
// 그림 비율을 지키며 화면을 가득 채우고(넘치는 쪽은 잘린다), 카메라가 그리기 바로 전에 자리와 크기를 다시 맞춘다.
// 재질은 값 에셋의 backdropMaterial을 복사해 쓰고, 그림은 재질의 _MainTex 칸에 넣는다. 그 재질의 셰이더만 바꾸면 그림을 휘게 할 수 있다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    public class BallBackdrop : MonoBehaviour
    {
        /// <summary>배경 재질의 셰이더가 방 그림을 읽는 칸 이름.</summary>
        public const string TextureProperty = "_MainTex";
        public const string FallbackShader = "BeforeJam/HairyBall/Backdrop";

        static readonly int MainTexId = Shader.PropertyToID(TextureProperty);
        static readonly int DarkColorId = Shader.PropertyToID("_DarkColor");
        static readonly int LightColorId = Shader.PropertyToID("_LightColor");
        static readonly int LineColorId = Shader.PropertyToID("_LineColor");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int LineSpreadId = Shader.PropertyToID("_LineSpread");

        HairyBallSettings settings;
        Camera viewCamera;
        Material material;
        Mesh mesh;

        /// <summary>실행 때 쓰는 재질(값 에셋 재질의 복사본).</summary>
        public Material Material => material;

        /// <summary>배경 판을 만든다. 꺼져 있거나 그림, 카메라, 셰이더가 없으면 만들지 않고 null을 돌려준다.</summary>
        public static BallBackdrop Create(HairyBallSettings settings, Camera camera, Scene scene)
        {
            if (settings == null || !settings.backdropEnabled || settings.backdropTexture == null || camera == null) return null;
            Material source = settings.backdropMaterial;
            Material made;
            if (source != null)
            {
                made = new Material(source);
            }
            else
            {
                Shader shader = Shader.Find(FallbackShader);
                if (shader == null) return null;
                made = new Material(shader);
            }
            made.name = "BallBackdrop (runtime)";

            var go = new GameObject("Ball Backdrop");
            if (scene.IsValid() && go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
            go.layer = camera.gameObject.layer;
            var backdrop = go.AddComponent<BallBackdrop>();
            backdrop.settings = settings;
            backdrop.viewCamera = camera;
            backdrop.material = made;
            backdrop.mesh = QuadMesh();
            go.AddComponent<MeshFilter>().sharedMesh = backdrop.mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = made;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            backdrop.Apply();
            backdrop.Place();
            return backdrop;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }

        void LateUpdate()
        {
            Apply();
            Place();
        }

        void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == viewCamera) Place();
        }

        // 값 에셋의 그림과 색을 재질에 넣는다. 실행 중에 값을 바꿔도 바로 보인다.
        void Apply()
        {
            if (material == null || settings == null) return;
            material.SetTexture(MainTexId, settings.backdropTexture);
            material.SetColor(DarkColorId, settings.backdropDarkColor);
            material.SetColor(LightColorId, settings.backdropLightColor);
            material.SetColor(LineColorId, settings.backdropLineColor);
            material.SetFloat(StrengthId, settings.backdropStrength);
            material.SetFloat(LineSpreadId, settings.backdropLineSpread);
        }

        // 카메라 앞 backdropDistance에, 화면을 가득 덮는 크기로 놓는다.
        void Place()
        {
            if (viewCamera == null || settings == null || settings.backdropTexture == null) return;
            float distance = Mathf.Clamp(settings.backdropDistance, viewCamera.nearClipPlane * 1.5f, viewCamera.farClipPlane * 0.9f);
            float viewHeight = viewCamera.orthographic
                ? viewCamera.orthographicSize * 2f
                : 2f * distance * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float viewWidth = viewHeight * viewCamera.aspect;
            Texture texture = settings.backdropTexture;
            Vector2 size = CoverSize(viewWidth, viewHeight, (float)texture.width / Mathf.Max(1, texture.height));
            Vector2 anchor = settings.backdropAnchor;
            float offsetX = (0.5f - Mathf.Clamp01(anchor.x)) * (size.x - viewWidth);
            float offsetY = (0.5f - Mathf.Clamp01(anchor.y)) * (size.y - viewHeight);
            Transform cam = viewCamera.transform;
            transform.SetPositionAndRotation(
                cam.position + cam.forward * distance + cam.right * offsetX + cam.up * offsetY,
                cam.rotation);
            transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        /// <summary>그림 비율(가로/세로)을 지키며 보이는 넓이를 가득 덮는 가장 작은 판의 크기. 넘치는 쪽은 화면 밖으로 잘린다.</summary>
        public static Vector2 CoverSize(float viewWidth, float viewHeight, float pictureAspect)
        {
            if (pictureAspect <= 0f) return new Vector2(viewWidth, viewHeight);
            float height = Mathf.Max(viewHeight, viewWidth / pictureAspect);
            return new Vector2(height * pictureAspect, height);
        }

        static Mesh QuadMesh()
        {
            var quad = new Mesh { name = "BallBackdrop" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateBounds();
            return quad;
        }
    }
}
