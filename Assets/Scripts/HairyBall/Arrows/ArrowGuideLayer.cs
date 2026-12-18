// 털난 공 표면에 붙어 보이는 픽셀 화살표 겹. 털이 아직 꼬리를 향하지 않은 자리에만 화살표가 뜨고, 꼬리 쪽 방향을 가리킨다.
// 피보나치 격자 자리마다 사각형 하나를 구 표면에 접해 눕혀 한 메시로 그린다. 그림은 코드로 만든 11x11 픽셀 화살표(Point 필터)다.
// 켜지고 꺼질 때는 색을 섞지 않고 크기만 줄였다 키운다. 정리가 끝나면(HairyBallGoal.IsCleared) 모두 사라진다.
// 씬에 SphereField가 있으면 아래 ArrowGuideBootstrap이 장 오브젝트 아래에 한 번만 붙인다. 다른 컴포넌트는 읽기만 한다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    public class ArrowGuideLayer : MonoBehaviour
    {
        // 화살표 자리 수. 너무 느슨 40(앞 반구에 20개뿐이라 빈 곳이 많다), 너무 빡빡 160(화살표끼리 닿아 털을 가린다), 중간 80(앞 반구에 40개쯤).
        public const int ArrowCount = 80;
        /// <summary>화살표 겹을 끄는 칸. 기본으로 꺼져 있다(털의 방향은 방향 획 겹이 보여 준다). 꺼져 있으면 화살표를 만들지도 그리지도 않는다.</summary>
        public static bool Enabled = false;
        // 화살표 사각형 한 변(구 반지름 1 기준). 정면 카메라 거리 4, FOV 40도, 144칸 격자에서 0.2가 7칸쯤이다.
        // 너무 느슨 0.1(3~4칸이라 화살표 모양이 뭉개진다), 너무 빡빡 0.35(이웃 화살표와 닿고 털을 가린다), 중간 0.2.
        public const float ArrowSize = 0.2f;
        // 구 표면에서 띄우는 높이(구 반지름 1 기준). 누운 털 끝(0.05쯤)보다 살짝 위다.
        public const float Lift = 0.08f;
        // 크기로 켜지고 꺼지는 데 걸리는 시간(초).
        public const float ScaleSeconds = 0.15f;
        // 화살표를 그리는 한계: 자리 법선과 카메라 쪽 방향 사이 각의 코사인. 깊이 판정 없이 털 위에 그리므로 뒤쪽 반구는 이 값으로 거른다.
        // 너무 느슨 0(가장자리에서 납작하게 누운 화살표와 뒤로 넘어가는 화살표가 비친다), 너무 빡빡 0.5(앞 반구 바깥 띠가 비어 보인다), 중간 0.2.
        public const float FacingCos = 0.2f;

        static readonly Color32 Body = new Color32(255, 255, 255, 255);
        static readonly Color32 Outline = new Color32(0x30, 0x1F, 0x32, 255);
        // 오른쪽(+u)을 가리키는 굵고 짧은 화살표. o는 흰 몸, #은 어두운 외곽선, .은 빈 곳이다.
        static readonly string[] Pattern =
        {
            "...........",
            ".....##....",
            ".....#o#...",
            ".#####oo#..",
            ".#ooooooo#.",
            ".#oooooooo#",
            ".#ooooooo#.",
            ".#####oo#..",
            ".....#o#...",
            ".....##....",
            "...........",
        };

        SphereField field;
        HairyBallGoal goal;
        Mesh mesh;
        Material material;
        Texture2D texture;
        Camera guideCamera;
        BallFaceLayer face;
        int faceLookFrame = -1000;
        Vector3[] points;
        int[] pointTriangles;
        Vector3[] pointBary;
        bool[] shown;
        float[] scales;
        Vector3[] positions;
        int builtForVertices = -1;

        public SphereField Field => field;
        /// <summary>화살표 자리(장의 로컬 단위 구 위).</summary>
        public Vector3[] Points => points;
        /// <summary>자리 i에 지금 화살표가 켜져 있는지.</summary>
        public bool IsShown(int index) => shown != null && index >= 0 && index < shown.Length && shown[index];
        /// <summary>켜진 화살표 수(구 전체).</summary>
        public int ShownCount
        {
            get
            {
                int count = 0;
                if (shown != null) for (int i = 0; i < shown.Length; i++) if (shown[i]) count++;
                return count;
            }
        }

        public void Init(SphereField field)
        {
            this.field = field;
            points = ArrowGuideLogic.FibonacciPoints(ArrowCount);
            shown = new bool[points.Length];
            scales = new float[points.Length];
            positions = new Vector3[points.Length * 4];
            builtForVertices = -1;
            BuildMesh();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }

        public static Texture2D BuildTexture()
        {
            int size = Pattern.Length;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ArrowGuide",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                string row = Pattern[size - 1 - y];
                for (int x = 0; x < size; x++)
                {
                    char c = row[x];
                    pixels[y * size + x] = c == 'o' ? Body : c == '#' ? Outline : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        void BuildMesh()
        {
            var meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null) meshFilter = gameObject.AddComponent<MeshFilter>();
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) meshRenderer = gameObject.AddComponent<MeshRenderer>();

            if (mesh != null) Destroy(mesh);
            mesh = new Mesh { name = "ArrowGuide" };
            mesh.MarkDynamic();
            int count = points.Length;
            var uvs = new Vector2[count * 4];
            var colors = new Color32[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(0f, 1f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(1f, 0f);
                for (int k = 0; k < 4; k++) colors[v + k] = Body;
                // 차례 0,2,1 / 0,3,2는 바깥(법선 쪽)에서 앞면이다(HairRenderer와 같다).
                int t = i * 6;
                indices[t] = v; indices[t + 1] = v + 2; indices[t + 2] = v + 1;
                indices[t + 3] = v; indices[t + 4] = v + 3; indices[t + 5] = v + 2;
            }
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * (1f + Lift + ArrowSize)));
            meshFilter.sharedMesh = mesh;

            if (texture == null) texture = BuildTexture();
            if (material == null)
            {
                // 알파가 0 아니면 1뿐인 그림이라 섞기 셰이더를 써도 색이 섞이지 않는다.
                // 털(불투명, 깊이를 쓴다)이 화살표보다 길어 깊이 판정을 두면 화살표가 털에 묻힌다. 그래서 깊이 판정을 끄고(UI/Default의 unity_GUIZTestMode를 Always로)
                // 털 위에 그린 뒤, 뒤쪽 반구는 LateUpdate에서 법선으로 걸러 그리지 않는다.
                Shader shader = Shader.Find("UI/Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                material = new Material(shader) { name = "ArrowGuide", mainTexture = texture };
                material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        void LateUpdate()
        {
            // 끄는 칸이 꺼져 있으면 이미 만든 겹도 그리지 않는다.
            var shownRenderer = GetComponent<MeshRenderer>();
            if (shownRenderer != null && shownRenderer.enabled != Enabled) shownRenderer.enabled = Enabled;
            if (!Enabled) return;
            if (field == null || !field.IsReady || points == null) return;
            if (builtForVertices != field.Vertices.Count) FindTriangles();
            if (goal == null) goal = FindFirstObjectByType<HairyBallGoal>();

            bool cleared = goal != null && goal.IsCleared;
            Vector3 tail = HairyBallGoal.TailOf(field.Settings);
            float mean = field.MeanLength();
            float step = ScaleSeconds > 1e-4f ? Time.deltaTime / ScaleSeconds : 1f;
            float half = ArrowSize * 0.5f;
            if (guideCamera == null) guideCamera = Camera.main;
            bool hasCamera = guideCamera != null;
            Vector3 cameraPosition = hasCamera ? guideCamera.transform.position : Vector3.zero;
            // 얼굴 구역: 씬에 얼굴 겹(BallFaceLayer)이 있으면 얼굴 둘레의 자리에는 화살표를 띄우지 않는다. 얼굴이 없는 씬(고양이)에서는 구역이 없다.
            // 얼굴 겹은 이 겹보다 늦게 붙을 수 있어 없는 동안 30프레임마다 다시 찾는다.
            if (face == null && Time.frameCount - faceLookFrame >= 30)
            {
                faceLookFrame = Time.frameCount;
                face = FindFirstObjectByType<BallFaceLayer>();
            }
            Vector3 faceCenter = Vector3.zero;
            float faceRadius = 0f;
            if (face != null && face.TryZone(out Vector3 faceWorld, out float faceDegrees))
            {
                faceCenter = transform.InverseTransformDirection(faceWorld);
                faceRadius = faceDegrees;
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                Vector3 v = field.EvaluateAt(pointTriangles[i], pointBary[i], p);
                shown[i] = !cleared && !ArrowGuideLogic.InZone(p, faceCenter, faceRadius)
                    && ArrowGuideLogic.Next(shown[i], p, v, mean, tail);

                int k = i * 4;
                Vector3 center = p * (1f + Lift);
                // 깊이 판정을 껐으므로 카메라를 등진 자리와 가장자리에 거의 누운 자리는 여기서 거른다(shown은 그대로 두고 그리는 크기만 0으로).
                bool facing = true;
                if (hasCamera)
                {
                    Vector3 world = transform.TransformPoint(center);
                    Vector3 normal = transform.TransformDirection(p).normalized;
                    facing = Vector3.Dot(normal, (cameraPosition - world).normalized) > FacingCos;
                }
                scales[i] = Mathf.MoveTowards(scales[i], shown[i] && facing ? 1f : 0f, step);
                if (scales[i] <= 0f || !ArrowGuideLogic.TryTailward(p, tail, out Vector3 forward))
                {
                    positions[k] = positions[k + 1] = positions[k + 2] = positions[k + 3] = center;
                    continue;
                }
                // 2층 고양이: 장 오브젝트에 HairSurface가 있으면 사각형을 고양이 겉의 접평면으로 옮긴다. 공에서는 아래 그대로다.
                var surface = field.GetComponent<BeforeJam.HairyCat.HairSurface>();
                if (surface != null) { surface.ArrowQuad(p, forward, half * scales[i], Lift, positions, k); continue; }
                Vector3 f = forward * (half * scales[i]);
                Vector3 s = Vector3.Cross(p, forward).normalized * (half * scales[i]);
                positions[k] = center - f - s;
                positions[k + 1] = center - f + s;
                positions[k + 2] = center + f + s;
                positions[k + 3] = center + f - s;
            }
            mesh.SetVertices(positions);
        }

        void FindTriangles()
        {
            pointTriangles = new int[points.Length];
            pointBary = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                field.FindTriangle(points[i], out int tri, out Vector3 bary);
                pointTriangles[i] = Mathf.Max(0, tri);
                pointBary[i] = bary;
            }
            builtForVertices = field.Vertices.Count;
        }
    }

    /// <summary>씬이 열릴 때 털난 공의 장(SphereField)마다 화살표 겹을 한 번만 붙인다.</summary>
    public static class ArrowGuideBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        public static void Attach()
        {
            if (!ArrowGuideLayer.Enabled) return;
            SphereField[] fields = Object.FindObjectsByType<SphereField>(FindObjectsSortMode.None);
            for (int i = 0; i < fields.Length; i++)
            {
                SphereField field = fields[i];
                if (field.GetComponentInChildren<ArrowGuideLayer>(true) != null) continue;
                // 화살표 정점은 장의 로컬 단위 구 좌표라 장의 transform 아래에 둔다.
                var go = new GameObject("ArrowGuide");
                go.transform.SetParent(field.transform, false);
                go.AddComponent<ArrowGuideLayer>().Init(field);
            }
        }
    }
}
