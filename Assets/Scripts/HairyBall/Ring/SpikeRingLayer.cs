// 털이 모여 뾰족하게 솟는 지점 가운데 털이 가장 많이 모인 한 곳에만 픽셀 동그라미(흰 고리에 어두운 외곽선, 속은 투명)를 띄운다. 그 지점이 공 뒤쪽이면 띄우지 않는다. 플레이어가 끌어야 할 자리를 한눈에 찾게 하는 늘 보이는 표시다.
// F1로 켜고 끄는 확인용 점(DebugMarkersToggle)과는 따로다. 자리는 SpikeRingLogic이 세고, 여기서는 카메라를 보는 사각형을 한 메시로 매 프레임 다시 놓는다.
// 씬 파일은 고치지 않는다. SpikeRingBootstrap이 씬이 열릴 때 ZeroFinder를 찾아 붙인다.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    [DefaultExecutionOrder(1000)] // ZeroFinder가 LateUpdate에서 영점을 다시 센 뒤에 따라간다
    public class SpikeRingLayer : MonoBehaviour
    {
        /// <summary>화살표 겹보다 뒤에 그려 그 위에 온다.</summary>
        public const int RenderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 20;
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        static readonly Color32 Outline = new Color32(0x30, 0x1F, 0x32, 255);
        static readonly Color32 Clear = new Color32(0x30, 0x1F, 0x32, 0);

        ZeroFinder finder;
        HairyBallBrush brush;
        HairyBallGoal goal;
        // 2층 고양이: 같은 오브젝트나 부모에 HairSurface가 있으면 동그라미를 구 위가 아닌 고양이 겉에 띄운다. 없으면(공) 그대로다.
        BeforeJam.HairyCat.HairSurface surface;
        int goalLookFrame = -1000;
        Mesh mesh;
        Material material;
        Texture2D texture;
        readonly List<SpikeRing> rings = new List<SpikeRing>();
        // 가장 털이 모인 한 지점 고르기: 장을 읽는 함수는 Init에서 한 번만 만들어 두고, 모인 정도 목록과 지난 프레임에 고른 자리를 기억한다.
        SphereField field;
        System.Func<Vector3, Vector3> readField;
        readonly List<float> gathering = new List<float>();
        readonly List<float> facing = new List<float>();
        bool hasPicked;
        Vector3 pickedLocal;
        int pickedZero = -1;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();

        public ZeroFinder Finder => finder;
        /// <summary>지금 그리는 동그라미 목록.</summary>
        public IReadOnlyList<SpikeRing> Rings => rings;
        /// <summary>지금 고른(가장 털이 모인) 지점의 영점 목록 차례. 없으면 -1. 공 뒤쪽이라 동그라미가 없을 때도 차례는 있다.</summary>
        public int PickedZero => pickedZero;
        /// <summary>영점마다의 모인 정도(SpikeRingLogic.Gathering). 확인용이다.</summary>
        public IReadOnlyList<float> GatheringValues => gathering;
        /// <summary>재질이 쓰는 셰이더 이름. 확인용이다.</summary>
        public string ShaderName => material != null && material.shader != null ? material.shader.name : string.Empty;

        public void Init(ZeroFinder finder)
        {
            this.finder = finder;
            brush = finder != null ? finder.GetComponent<HairyBallBrush>() : null;
            surface = finder != null ? finder.GetComponentInParent<BeforeJam.HairyCat.HairSurface>() : null;
            field = finder != null ? finder.GetComponent<SphereField>() : null;
            if (field == null && finder != null) field = finder.GetComponentInParent<SphereField>();
            if (field == null && finder != null) field = finder.GetComponentInChildren<SphereField>();
            readField = field != null ? ReadField : (System.Func<Vector3, Vector3>)null;
            hasPicked = false;
            pickedZero = -1;
            goal = null;
            goalLookFrame = -1000;
            Build();
        }

        // 장이 아직 준비되지 않았으면 털결이 없는 것으로 읽는다.
        Vector3 ReadField(Vector3 dirOnSphere)
        {
            return field != null && field.IsReady ? field.Evaluate(dirOnSphere) : Vector3.zero;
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

        /// <summary>흰 고리에 어두운(#301F32) 외곽선, 속과 바깥은 투명한 그림. 필터는 Point다.</summary>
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
                    pixels[y * size + x] = kind == 2 ? White : kind == 1 ? Outline : Clear;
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

        /// <summary>지금 영점 목록과 카메라로 동그라미를 다시 놓는다. LateUpdate가 매 프레임 부른다.</summary>
        public void Refresh(Camera cam)
        {
            if (mesh == null || finder == null || cam == null) return;
            Transform ball = finder.transform;
            float radius = ball.lossyScale.x;
            Transform view = cam.transform;
            bool cleared = goal != null && goal.IsCleared;
            int grabbed = brush != null ? SpikeRingLogic.GrabbedIndex(finder.Zeros, brush.IsGrabbing, brush.GrabbedZero) : -1;
            // 지점마다 모인 정도를 재어 가장 모인 한 곳을 고른다. 고른 자리를 기억해 근소한 차이로는 옮기지 않는다.
            SpikeRingLogic.Gathering(finder.Zeros, readField, gathering);
            // 모인 정도가 비기면 앞에서 보이는 지점을 고르게, 지점마다 카메라 쪽을 보는 정도도 잰다.
            SpikeRingLogic.Facing(finder.Zeros, ball.position, ball.rotation, radius, view.position, view.forward, cam.orthographic, facing);
            pickedZero = SpikeRingLogic.Pick(finder.Zeros, gathering, hasPicked, pickedLocal, facing);
            hasPicked = pickedZero >= 0;
            if (hasPicked) pickedLocal = finder.Zeros[pickedZero].position;
            SpikeRingLogic.Visible(finder.Zeros, ball.position, ball.rotation, radius, view.position, view.forward,
                cam.orthographic, cleared, grabbed, pickedZero, rings);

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
                float h = half * rings[i].scale;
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
