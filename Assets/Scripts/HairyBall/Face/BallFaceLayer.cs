// 털난 공 앞면에 픽셀 얼굴(눈 둘, 입, 볼 둘)을 띄운다. 자리는 BallFaceLogic이 세고, 여기서는 카메라를 보는 작은 사각형을 한 메시로 매 프레임 다시 놓는다.
// 그림은 코드로 만든 Texture2D(Point 필터)이고, 깊이 판정을 꺼 털 위에 그린다. 동그라미와 화살표보다는 먼저 그려 그 아래에 온다.
// 씬 파일은 고치지 않는다. BallFaceBootstrap이 씬이 열릴 때 털난 공을 찾아 붙인다. 고양이 씬(HairSurface가 있는 씬)에는 붙이지 않는다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 공 돌리기가 끝난 뒤에 따라간다
    public class BallFaceLayer : MonoBehaviour
    {
        /// <summary>털(불투명)보다 뒤에, 화살표와 동그라미(Transparent 3000부터, 동그라미 3020)보다 먼저 그린다.</summary>
        public const int RenderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Dark = new Color32(0x1A, 0x20, 0x35, 255);
        static readonly Color32 Pink = new Color32(0xF2, 0x8B, 0x9B, 255);
        static readonly Color32 Clear = new Color32(0x1A, 0x20, 0x35, 0);

        Transform ball;
        HairyBallGoal goal;
        int goalLookFrame = -1000;
        Mesh mesh;
        Material material;
        Texture2D texture;
        readonly BallFaceSpot[] spots = new BallFaceSpot[BallFaceLogic.PartCount];
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        /// <summary>얼굴이 붙은 공.</summary>
        public Transform Ball => ball;
        /// <summary>지금 부분마다의 자리와 보이는지.</summary>
        public IReadOnlyList<BallFaceSpot> Spots => spots;
        /// <summary>재질이 쓰는 셰이더 이름. 확인용이다.</summary>
        public string ShaderName => material != null && material.shader != null ? material.shader.name : string.Empty;

        /// <summary>얼굴 구역을 월드 방향으로 알려 준다: 공 중심에서 본 얼굴 가운데 방향(단위 벡터)과 각반경(도). 화살표 겹이 이 안에는 화살표를 띄우지 않는다.
        /// 공이 없으면 false다.</summary>
        public bool TryZone(out Vector3 worldCenter, out float radiusDegrees)
        {
            worldCenter = Vector3.zero;
            radiusDegrees = 0f;
            if (ball == null) return false;
            Vector3 tail = goal != null ? goal.TailDirection : HairyBallGoal.TailOf(null);
            BallFaceLogic.Zone(tail, out Vector3 local, out radiusDegrees);
            worldCenter = ball.rotation * local;
            return true;
        }

        public void Init(Transform ball)
        {
            this.ball = ball;
            goal = null;
            goalLookFrame = -1000;
            Build();
        }

        void Build()
        {
            if (mesh != null) return;
            texture = BuildTexture();
            mesh = new Mesh { name = "BallFace" };
            mesh.MarkDynamic();
            material = BuildMaterial(texture);
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var meshRenderer = gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.lightProbeUsage = LightProbeUsage.Off;
            meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        /// <summary>눈(모서리를 깎은 어두운 #1A2035 점에 흰 반짝이), 입(양 끝이 올라간 어두운 선), 볼(모서리를 깎은 분홍 #F28B9B 점)을 나란히 둔 그림. 나머지는 투명하고 필터는 Point다.</summary>
        public static Texture2D BuildTexture()
        {
            int w = BallFaceLogic.AtlasWidth, h = BallFaceLogic.AtlasHeight;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "BallFace",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int kind = BallFaceLogic.Texel(x, y);
                    pixels[y * w + x] = kind == 1 ? Dark : kind == 2 ? White : kind == 3 ? Pink : Clear;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        // 깊이 판정을 끈 투명 재질. UI/Default는 ZTest를 unity_GUIZTestMode로 읽으니 재질에서 Always로 준다.
        static Material BuildMaterial(Texture2D tex)
        {
            Shader shader = Shader.Find("UI/Default");
            if (shader == null) shader = Shader.Find("Hidden/Internal-GUITexture");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { name = "BallFace", mainTexture = tex };
            mat.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            mat.renderQueue = RenderQueue;
            return mat;
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            if (ball == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            if (goal == null && Time.frameCount - goalLookFrame >= 30)
            {
                goalLookFrame = Time.frameCount;
                goal = ball.GetComponent<HairyBallGoal>();
                if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            }
            Camera cam = ViewCamera();
            if (cam == null)
            {
                mesh.Clear();
                return;
            }
            Refresh(cam);
        }

        /// <summary>지금 공의 돌림과 카메라로 얼굴을 다시 놓는다. LateUpdate가 매 프레임 부른다.</summary>
        public void Refresh(Camera cam)
        {
            if (mesh == null || ball == null || cam == null) return;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 꼬리 방향은 읽기만 한다. 목표가 아직 없으면 HairyBallGoal.TailOf(null)의 기본값(로컬 -z)이다.
            Vector3 tail = goal != null ? goal.TailDirection : HairyBallGoal.TailOf(null);
            BallFaceLogic.Place(ball.position, ball.rotation, radius, tail, view.position, view.forward, cam.orthographic, spots);

            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            float texel = radius * BallFaceLogic.TexelPerRadius;
            Vector3 right = view.right, up = view.up;
            for (int i = 0; i < spots.Length; i++)
            {
                if (!spots[i].visible) continue;
                RectInt cells = BallFaceLogic.Cells(spots[i].part);
                Vector3 c = spots[i].world;
                Vector3 hx = right * (cells.width * texel * 0.5f);
                Vector3 hy = up * (cells.height * texel * 0.5f);
                float u0 = (float)cells.xMin / BallFaceLogic.AtlasWidth, u1 = (float)cells.xMax / BallFaceLogic.AtlasWidth;
                float v0 = (float)cells.yMin / BallFaceLogic.AtlasHeight, v1 = (float)cells.yMax / BallFaceLogic.AtlasHeight;
                int start = vertices.Count;
                vertices.Add(c - hx - hy);
                vertices.Add(c - hx + hy);
                vertices.Add(c + hx + hy);
                vertices.Add(c + hx - hy);
                uvs.Add(new Vector2(u0, v0));
                uvs.Add(new Vector2(u0, v1));
                uvs.Add(new Vector2(u1, v1));
                uvs.Add(new Vector2(u1, v0));
                for (int k = 0; k < 4; k++) colors.Add(White);
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        // 공과 같은 씬의 켜진 카메라를 먼저 쓴다(VN 위에 더해 열릴 때 VN 카메라를 잡지 않게). 없으면 Camera.main.
        Camera ViewCamera()
        {
            Scene scene = ball.gameObject.scene;
            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.scene == scene) return all[i];
            return Camera.main;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }
    }

    /// <summary>씬이 열릴 때 털난 공이 있고 고양이 겉(HairSurface)이 없으면 얼굴 겹을 만들어 붙인다. 같은 공에 두 번 붙이지 않는다.</summary>
    public static class BallFaceBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        /// <summary>털난 공(HairyBallBrush, 없으면 ZeroFinder가 붙은 오브젝트)에 얼굴 겹이 없으면 붙인다. 붙였거나 이미 있으면 그 겹을,
        /// 공이 없거나 씬에 HairSurface라는 이름의 컴포넌트가 있으면(고양이는 제 얼굴이 있다) null을 돌려준다.</summary>
        public static BallFaceLayer Attach()
        {
            Transform ball = FindBall();
            if (ball == null) return null;
            if (HasHairSurface()) return null;
            BallFaceLayer[] layers = Object.FindObjectsByType<BallFaceLayer>(FindObjectsSortMode.None);
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] != null && layers[i].Ball == ball) return layers[i];
            var go = new GameObject("Ball Face");
            SceneManager.MoveGameObjectToScene(go, ball.gameObject.scene);
            var layer = go.AddComponent<BallFaceLayer>();
            layer.Init(ball);
            return layer;
        }

        static Transform FindBall()
        {
            HairyBallBrush brush = Object.FindFirstObjectByType<HairyBallBrush>();
            if (brush != null) return brush.transform;
            ZeroFinder finder = Object.FindFirstObjectByType<ZeroFinder>();
            return finder != null ? finder.transform : null;
        }

        // 고양이 씬의 겉(BeforeJam.HairyCat.HairSurface)을 형 이름으로 찾는다. 그 형을 직접 가리키지 않아 고양이 쪽 코드가 바뀌어도 여기는 그대로다.
        static bool HasHairSurface()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].GetType().Name == "HairSurface") return true;
            return false;
        }
    }
}
