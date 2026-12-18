// 털난 공 무대의 배경 판: 방 그림 한 장을 자기 재질로 그리는 사각형 하나.
// 공의 자식이 아니고 카메라 앞 먼 곳에 카메라를 마주 보게 놓여, 공을 돌려도 화면에 고정되어 있다.
// 판은 화면을 꼭 덮고, 그림은 늘이지 않고 놓인다: 화면 안에 다 들어오는 크기의 backdropZoom배로 키워 16:9 화면에 꽉 차게 하고, 세로 자리는 backdropOffsetY로 옮긴다.
// 그림 밖으로 남는 곳은 셰이더가 backdropDarkColor로 채운다. 카메라가 그리기 바로 전에 자리와 크기를 다시 맞춘다.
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
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int KeepColorId = Shader.PropertyToID("_KeepColor");

        HairyBallSettings settings;
        Camera viewCamera;
        bool hdrAtStart;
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
            backdrop.hdrAtStart = camera.allowHDR;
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
            material.SetFloat(StrengthId, settings.backdropStrength);
            // 켜면 배경 판이 알파 0을 남겨, 픽셀 처리(HairyBallPixelCells)가 배경뿐인 칸의 팔레트 맞춤을 건너뛴다.
            material.SetFloat(KeepColorId, settings.backdropKeepsColor ? 1f : 0f);
            // 알파가 픽셀 처리까지 가려면 카메라 그림에 알파 칸이 있어야 한다. HDR 그림(B10G11R11)에는 없어, 켜 둔 동안 이 카메라만 HDR을 끈다.
            if (viewCamera != null) viewCamera.allowHDR = settings.backdropKeepsColor ? false : hdrAtStart;
        }

        // 카메라 앞 backdropDistance에, 화면을 꼭 덮는 크기로 놓고, 그림이 판 안에 놓일 자리(_MainTex_ST)를 넣는다.
        void Place()
        {
            if (viewCamera == null || settings == null || settings.backdropTexture == null) return;
            float distance = Mathf.Clamp(settings.backdropDistance, viewCamera.nearClipPlane * 1.5f, viewCamera.farClipPlane * 0.9f);
            float viewHeight = viewCamera.orthographic
                ? viewCamera.orthographicSize * 2f
                : 2f * distance * Mathf.Tan(viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float viewWidth = viewHeight * viewCamera.aspect;
            Texture texture = settings.backdropTexture;
            float pictureAspect = (float)texture.width / Mathf.Max(1, texture.height);
            Vector4 st = PictureUv(viewWidth / Mathf.Max(viewHeight, 0.0001f), pictureAspect, settings.backdropAnchor, settings.backdropZoom, settings.backdropOffsetY);
            if (material != null)
            {
                material.SetTextureScale(MainTexId, new Vector2(st.x, st.y));
                material.SetTextureOffset(MainTexId, new Vector2(st.z, st.w));
            }
            Transform cam = viewCamera.transform;
            transform.SetPositionAndRotation(cam.position + cam.forward * distance, cam.rotation);
            transform.localScale = new Vector3(viewWidth, viewHeight, 1f);
        }

        /// <summary>
        /// 화면을 꼭 덮는 판의 좌표(0~1)를 그림 좌표로 옮기는 값: 그림 좌표 = 판 좌표 * xy + zw.
        /// 그림은 비율(가로/세로)을 지키며 화면 안에 다 들어오는 가장 큰 크기다. 화면이 그림보다 넓으면 그림의 세로가 화면 세로를 채우고
        /// 좌우가 남으며(x 배율이 1보다 크다), 좁으면 가로가 채우고 위아래가 남는다. 남는 곳의 그림 좌표는 0~1 밖이다.
        /// anchor는 남는 쪽에서 그림을 둘 자리(0 왼쪽/아래, 0.5 가운데, 1 오른쪽/위)다.
        /// </summary>
        public static Vector4 PictureUv(float viewAspect, float pictureAspect, Vector2 anchor)
        {
            if (viewAspect <= 0f || pictureAspect <= 0f) return new Vector4(1f, 1f, 0f, 0f);
            float scaleX = Mathf.Max(1f, viewAspect / pictureAspect);
            float scaleY = Mathf.Max(1f, pictureAspect / viewAspect);
            return new Vector4(
                scaleX,
                scaleY,
                Mathf.Clamp01(anchor.x) * (1f - scaleX),
                Mathf.Clamp01(anchor.y) * (1f - scaleY));
        }

        /// <summary>
        /// PictureUv에 키우는 배율과 세로 자리를 더한 것. zoom은 '화면 안에 다 들어오는 크기'의 몇 배로 키울지(1이면 위와 같다. 비율은 지킨다)이고,
        /// offsetY는 화면 가운데에 오는 그림의 세로 자리를 그림 높이의 몫으로 옮긴다(양수면 그림의 더 위쪽이 보인다).
        /// 키워서 그림이 화면보다 커진 쪽은 화면이 그림 밖을 보지 않게 자리를 그림 안으로 묶는다.
        /// </summary>
        public static Vector4 PictureUv(float viewAspect, float pictureAspect, Vector2 anchor, float zoom, float offsetY)
        {
            Vector4 fit = PictureUv(viewAspect, pictureAspect, anchor);
            if (viewAspect <= 0f || pictureAspect <= 0f) return fit;
            float z = Mathf.Max(zoom, 0.01f);
            float scaleX = fit.x / z;
            float scaleY = fit.y / z;
            float x = Mathf.Clamp01(anchor.x) * (1f - scaleX);
            float y = Mathf.Clamp01(anchor.y) * (1f - scaleY) + offsetY;
            if (scaleX <= 1f) x = Mathf.Clamp(x, 0f, 1f - scaleX);
            if (scaleY <= 1f) y = Mathf.Clamp(y, 0f, 1f - scaleY);
            return new Vector4(scaleX, scaleY, x, y);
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
