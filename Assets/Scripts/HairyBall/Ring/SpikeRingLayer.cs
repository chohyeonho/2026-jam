// 털을 모을 곳(꼬리 자리, HairyBallGoal.TailDirection)에 픽셀 동그라미(가는 흰 선 한 줄, 속은 투명) 하나를 고정해 띄운다. 공 겉에 붙어 공과 함께 돌고, 그 자리가 공 뒤쪽이면 띄우지 않는다.
// 털이 뾰족하게 솟는 지점을 어디로 모아야 하는지 처음부터 끝까지 보이는 표시이고, 꼬리가 이 동그라미 속에서 나온다.
// F1로 켜고 끄는 확인용 점(DebugMarkersToggle)과는 따로다. 자리는 SpikeRingLogic이 세고, 여기서는 카메라를 보는 사각형을 한 메시로 매 프레임 다시 놓는다.
// 씬 파일은 고치지 않는다. SpikeRingBootstrap이 씬이 열릴 때 ZeroFinder를 찾아 붙인다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // 공 돌리기가 끝난 뒤의 자리에 놓는다
    public class SpikeRingLayer : MonoBehaviour
    {
        /// <summary>화살표 겹보다 뒤에 그려 그 위에 온다.</summary>
        public const int RenderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 20;
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Clear = new Color32(255, 255, 255, 0);

        ZeroFinder finder;
        HairyBallGoal goal;
        // 2층 고양이: 같은 오브젝트나 부모에 HairSurface가 있으면 동그라미를 구 위가 아닌 고양이 겉에 띄운다. 없으면(공) 그대로다.
        BeforeJam.HairyCat.HairSurface surface;
        int goalLookFrame = -1000;
        Mesh mesh;
        Material material;
        Texture2D texture;
        readonly List<SpikeRing> rings = new List<SpikeRing>();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        public ZeroFinder Finder => finder;
        /// <summary>지금 그리는 동그라미 목록. 0개(털을 모을 곳이 공 뒤쪽이거나 목표가 아직 없다) 또는 1개다.</summary>
        public IReadOnlyList<SpikeRing> Rings => rings;
        /// <summary>재질이 쓰는 셰이더 이름. 확인용이다.</summary>
        public string ShaderName => material != null && material.shader != null ? material.shader.name : string.Empty;

        public void Init(ZeroFinder finder)
        {
            this.finder = finder;
            surface = finder != null ? finder.GetComponentInParent<BeforeJam.HairyCat.HairSurface>() : null;
            goal = null;
            goalLookFrame = -1000;
            Build();
        }

        void Build()
        {
            if (mesh != null) return;
            texture = BuildTexture();
            mesh = new Mesh { name = "SpikeRings" };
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

        /// <summary>가는 흰 선 한 줄의 고리, 속과 바깥은 투명한 그림. 필터는 Point다.</summary>
        public static Texture2D BuildTexture()
        {
            int size = SpikeRingLogic.TextureSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SpikeRing",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int kind = SpikeRingLogic.RingPixel(x, y);
                    pixels[y * size + x] = kind == 2 ? White : Clear;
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
            var mat = new Material(shader) { name = "SpikeRing", mainTexture = tex };
            mat.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            mat.renderQueue = RenderQueue;
            return mat;
        }

        void LateUpdate()
        {
            if (mesh == null) return;
            if (finder == null)
            {
                Destroy(gameObject); // 공이 사라졌다
                return;
            }
            if (goal == null && Time.frameCount - goalLookFrame >= 30)
            {
                goalLookFrame = Time.frameCount;
                goal = finder.GetComponent<HairyBallGoal>();
                if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();
            }
            Camera cam = ViewCamera();
            if (cam == null)
            {
                rings.Clear();
                mesh.Clear();
                return;
            }
            Refresh(cam);
        }

        /// <summary>지금 공의 돌림과 카메라로 동그라미를 털을 모을 곳에 다시 놓는다. LateUpdate가 매 프레임 부른다. 목표(HairyBallGoal)를 아직 찾지 못했으면 동그라미가 없다.</summary>
        public void Refresh(Camera cam)
        {
            if (mesh == null || finder == null || cam == null) return;
            Transform ball = finder.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            // 털을 모을 곳은 공의 로컬 방향 하나다. 솟는 지점이 어디에 있든 자리는 그대로다.
            // 털난 공에서 정리가 끝난 뒤(진행률 100%, 꼬리 당기기가 켜진 뒤)에는 동그라미를 숨겨 꼬리 밑동을 가리지 않는다. 2층 고양이(surface)는 그대로 둔다.
            if (goal != null && !(goal.IsCleared && surface == null))
                SpikeRingLogic.Visible(goal.TailDirection, ball.position, ball.rotation, radius, view.position, view.forward, cam.orthographic, rings);
            else
                rings.Clear();

            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            float half = SpikeRingLogic.QuadSize(radius) * 0.5f;
            Vector3 right = view.right, up = view.up;
            for (int i = 0; i < rings.Count; i++)
            {
                Vector3 c = rings[i].world;
                if (surface != null) c = surface.RingPoint(c);
                float h = half;
                int start = vertices.Count;
                vertices.Add(c - right * h - up * h);
                vertices.Add(c - right * h + up * h);
                vertices.Add(c + right * h + up * h);
                vertices.Add(c + right * h - up * h);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(0f, 1f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(1f, 0f));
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
            Scene scene = finder.gameObject.scene;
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

    /// <summary>씬이 열릴 때 ZeroFinder가 있으면 동그라미 겹을 만들어 붙인다. 같은 ZeroFinder에 두 번 붙이지 않는다.</summary>
    public static class SpikeRingBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void OnLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        /// <summary>씬의 ZeroFinder에 동그라미 겹이 없으면 붙인다. 붙였거나 이미 있으면 그 겹을, ZeroFinder가 없으면 null을 돌려준다.</summary>
        public static SpikeRingLayer Attach()
        {
            ZeroFinder finder = Object.FindFirstObjectByType<ZeroFinder>();
            if (finder == null) return null;
            SpikeRingLayer existing = Object.FindFirstObjectByType<SpikeRingLayer>();
            if (existing != null && existing.Finder == finder) return existing;
            var go = new GameObject("Spike Rings");
            SceneManager.MoveGameObjectToScene(go, finder.gameObject.scene);
            var layer = go.AddComponent<SpikeRingLayer>();
            layer.Init(finder);
            return layer;
        }
    }
}
