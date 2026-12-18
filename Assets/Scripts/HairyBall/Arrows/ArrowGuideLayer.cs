// 털난 공 위에 뜨는 픽셀 화살표 겹. 털이 아직 꼬리를 향하지 않은 자리에만 화살표가 뜨고, 꼬리 쪽 방향을 가리킨다.
// 피보나치 격자 자리마다 사각형 하나를 카메라를 정면으로 보게 세워(빌보드) 한 메시로 그린다.
// 그림은 코드로 만든 13x13칸 픽셀 화살표 8장(45도마다 한 장, 한 줄 아틀라스, Point 필터)이고, 화면에서 본 꼬리 쪽 방향에 가장 가까운 한 장을 골라 돌리지 않고 쓴다.
// 사각형 한 변은 화면의 픽셀화 격자 13칸에 맞추고 자리도 격자 칸에 맞춰, 그림 한 칸이 화면 한 칸에 떨어진다.
// 켜지고 꺼질 때는 색을 섞지 않고 크기만 줄였다 키운다. 정리가 끝나면(HairyBallGoal.IsCleared) 모두 사라진다.
// 씬에 SphereField가 있으면 아래 ArrowGuideBootstrap이 장 오브젝트 아래에 한 번만 붙인다. 다른 컴포넌트는 읽기만 한다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeforeJam.HairyBall
{
    public class ArrowGuideLayer : MonoBehaviour
    {
        // 화살표 자리 수. 너무 느슨 20(앞쪽에 서넛뿐이라 어디를 빗을지 알려 주지 못한다), 너무 빡빡 80(13칸 화살표끼리 닿아 흰 얼룩이 되고 털을 가린다), 중간 36(앞쪽 65도 안에 열 개쯤).
        public const int ArrowCount = 36;
        // 화살표 그림 한 장의 한 변(칸). 몸통 3칸 폭, 머리 7칸 폭에 어두운 테두리 한 칸을 두른다.
        public const int ArrowCells = 13;
        // 화면 픽셀화 격자의 가로 칸 수. 화살표 한 변은 이 격자의 ArrowCells칸이 된다.
        // 너무 느슨 120(화살표가 공 지름의 4분의 1을 넘는다), 너무 빡빡 480(그림 한 칸이 격자 반 칸이라 다시 뭉개진다), 중간 240(지금 화면 격자).
        public const int GridColumns = 240;
        // 카메라가 없을 때와 고양이 겉에 눕힐 때 쓰는 사각형 한 변(구 반지름 1 기준). 격자 13칸이 공 위에서 0.3쯤이다.
        // 너무 느슨 0.1(3~4칸이라 화살표 모양이 뭉개진다), 너무 빡빡 0.5(이웃 화살표와 닿고 털을 가린다), 중간 0.3.
        public const float ArrowSize = 0.3f;
        // 구 표면에서 띄우는 높이(구 반지름 1 기준). 누운 털 끝(0.05쯤)보다 살짝 위다.
        public const float Lift = 0.08f;
        // 크기로 켜지고 꺼지는 데 걸리는 시간(초).
        public const float ScaleSeconds = 0.15f;
        // 공에서 화살표를 그리는 한계: 자리 법선이 카메라 쪽에서 벌어진 각(도). 이보다 벌어진 가장자리 자리는 띄우지 않는다.
        // 너무 느슨 85(가장자리 화살표가 공 윤곽 밖으로 삐져나오고 서로 겹친다), 너무 빡빡 40(한가운데 서넛만 남는다), 중간 65.
        public const float EdgeAngleDegrees = 65f;
        // 고양이 겉에 눕힌 화살표를 그리는 한계(법선과 카메라 쪽 방향 사이 각의 코사인). 깊이 판정 없이 그리므로 뒤쪽은 이 값으로 거른다.
        // 너무 느슨 0(납작하게 누운 화살표와 뒤로 넘어가는 화살표가 비친다), 너무 빡빡 0.5(바깥 띠가 비어 보인다), 중간 0.2.
        public const float FacingCos = 0.2f;

        static readonly Color32 Body = new Color32(255, 255, 255, 255);
        static readonly Color32 Outline = new Color32(0x30, 0x1F, 0x32, 255);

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
        Vector2[] uvs;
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
            uvs = new Vector2[points.Length * 4];
            builtForVertices = -1;
            BuildMesh();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (texture != null) Destroy(texture);
        }

        /// <summary>오른쪽을 가리키는 화살표의 흰 몸인지(칸 좌표, y는 위쪽). 몸통 3칸 폭, 머리 7칸 폭.</summary>
        static bool BodyRight(int x, int y)
        {
            int off = Mathf.Abs(y - 6);
            if (x >= 1 && x <= 7) return off <= 1;
            if (x >= 8 && x <= 11) return off <= 11 - x;
            return false;
        }

        /// <summary>오른쪽 위를 가리키는 화살표의 흰 몸인지(칸 좌표, y는 위쪽). 머리는 오른쪽 위 구석의 세모, 몸통은 대각선 띠다.</summary>
        static bool BodyUpRight(int x, int y)
        {
            if (x < 1 || x > 11 || y < 1 || y > 11) return false;
            int along = x + y;
            if (along >= 16) return true;
            return along >= 5 && Mathf.Abs(x - y) <= 2;
        }

        /// <summary>방향 번호 direction(0 오른쪽, 반시계로 45도씩)의 화살표 그림에서 칸 (x, y)가 흰 몸인지.</summary>
        public static bool IsBody(int direction, int x, int y)
        {
            if (x < 0 || y < 0 || x >= ArrowCells || y >= ArrowCells) return false;
            int quarter = (direction & 7) / 2;
            // 그림을 반시계로 90도씩 quarter번 돌린 것이므로, 칸은 거꾸로(시계 쪽으로) 돌려 바탕 그림에서 읽는다.
            for (int i = 0; i < quarter; i++)
            {
                int nx = y;
                int ny = ArrowCells - 1 - x;
                x = nx; y = ny;
            }
            return (direction & 1) == 0 ? BodyRight(x, y) : BodyUpRight(x, y);
        }

        /// <summary>8방향 화살표를 가로로 늘어놓은 아틀라스(가로 8 x ArrowCells, 세로 ArrowCells). 흰 몸 둘레 한 칸은 어두운 테두리다.</summary>
        public static Texture2D BuildTexture()
        {
            int size = ArrowCells;
            int width = size * ArrowGuideLogic.DirectionCount;
            var tex = new Texture2D(width, size, TextureFormat.RGBA32, false)
            {
                name = "ArrowGuide",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * size];
            for (int d = 0; d < ArrowGuideLogic.DirectionCount; d++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Color32 c = new Color32(0, 0, 0, 0);
                        if (IsBody(d, x, y)) c = Body;
                        else
                        {
                            bool near = false;
                            for (int dy = -1; dy <= 1 && !near; dy++)
                                for (int dx = -1; dx <= 1 && !near; dx++)
                                    near = IsBody(d, x + dx, y + dy);
                            if (near) c = Outline;
                        }
                        pixels[y * width + d * size + x] = c;
                    }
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
            var colors = new Color32[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                SetUvs(v, 0);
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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * (1f + Lift + ArrowSize * 2f)));
            meshFilter.sharedMesh = mesh;

            if (texture == null) texture = BuildTexture();
            if (material == null)
            {
                // 알파가 0 아니면 1뿐인 그림이라 섞기 셰이더를 써도 색이 섞이지 않는다.
                // 털(불투명, 깊이를 쓴다)이 화살표보다 길어 깊이 판정을 두면 화살표가 털에 묻힌다. 그래서 깊이 판정을 끄고(UI/Default의 unity_GUIZTestMode를 Always로)
                // 털 위에 그린 뒤, 뒤쪽 반구와 가장자리는 LateUpdate에서 법선으로 걸러 그리지 않는다.
                Shader shader = Shader.Find("UI/Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                material = new Material(shader) { name = "ArrowGuide", mainTexture = texture };
                material.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            }
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        /// <summary>사각형 v(정점 넷)의 UV를 아틀라스의 방향 번호 direction 칸으로 둔다. u는 정점 0,1에서 2,3 쪽으로, v는 0,3에서 1,2 쪽으로 간다.</summary>
        void SetUvs(int v, int direction)
        {
            float u0 = (float)direction / ArrowGuideLogic.DirectionCount;
            float u1 = (float)(direction + 1) / ArrowGuideLogic.DirectionCount;
            uvs[v] = new Vector2(u0, 0f);
            uvs[v + 1] = new Vector2(u0, 1f);
            uvs[v + 2] = new Vector2(u1, 1f);
            uvs[v + 3] = new Vector2(u1, 0f);
        }

        void LateUpdate()
        {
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
            Transform cameraTransform = hasCamera ? guideCamera.transform : null;
            Vector3 cameraPosition = hasCamera ? cameraTransform.position : Vector3.zero;
            // 2층 고양이: 장 오브젝트에 HairSurface가 있으면 사각형을 고양이 겉의 접평면에 눕힌다(예전 그대로). 공에서는 카메라를 보게 세운다.
            var surface = field.GetComponent<BeforeJam.HairyCat.HairSurface>();
            bool billboard = hasCamera && surface == null;
            // 화면 픽셀화 격자 한 칸의 화면 픽셀 수.
            float cellPixels = hasCamera ? Mathf.Max(1e-3f, guideCamera.pixelWidth / (float)GridColumns) : 1f;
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
                Vector3 world = transform.TransformPoint(center);
                // 깊이 판정을 껐으므로 카메라를 등진 자리와 가장자리 자리는 여기서 거른다(shown은 그대로 두고 그리는 크기만 0으로).
                bool facing = true;
                if (hasCamera)
                {
                    Vector3 normal = transform.TransformDirection(p).normalized;
                    Vector3 toCamera = cameraPosition - world;
                    facing = billboard
                        ? ArrowGuideLogic.FacesCamera(normal, toCamera, EdgeAngleDegrees)
                        : Vector3.Dot(normal, toCamera.normalized) > FacingCos;
                }
                scales[i] = Mathf.MoveTowards(scales[i], shown[i] && facing ? 1f : 0f, step);
                if (scales[i] <= 0f || !ArrowGuideLogic.TryTailward(p, tail, out Vector3 forward))
                {
                    positions[k] = positions[k + 1] = positions[k + 2] = positions[k + 3] = center;
                    continue;
                }
                if (surface != null)
                {
                    SetUvs(k, 0);
                    surface.ArrowQuad(p, forward, half * scales[i], Lift, positions, k);
                    continue;
                }
                if (!billboard)
                {
                    SetUvs(k, 0);
                    Vector3 f = forward * (half * scales[i]);
                    Vector3 s = Vector3.Cross(p, forward).normalized * (half * scales[i]);
                    positions[k] = center - f - s;
                    positions[k + 1] = center - f + s;
                    positions[k + 2] = center + f + s;
                    positions[k + 3] = center + f - s;
                    continue;
                }

                // 화면에서 본 꼬리 쪽 방향을 45도 단위로 맞춰 그림 한 장을 고른다.
                Vector3 worldForward = transform.TransformDirection(forward);
                Vector3 right = cameraTransform.right;
                Vector3 up = cameraTransform.up;
                var screenDirection = new Vector2(Vector3.Dot(worldForward, right), Vector3.Dot(worldForward, up));
                SetUvs(k, ArrowGuideLogic.ScreenDirectionIndex(screenDirection));

                // 자리를 화면 격자 칸 한가운데에 맞추고(한 변이 홀수 칸이라 그림 칸과 격자 칸이 겹친다), 한 변을 격자 ArrowCells칸으로 잡는다.
                Vector3 screen = guideCamera.WorldToScreenPoint(world);
                screen.x = ArrowGuideLogic.SnapToCellCenter(screen.x, cellPixels);
                screen.y = ArrowGuideLogic.SnapToCellCenter(screen.y, cellPixels);
                Vector3 snapped = guideCamera.ScreenToWorldPoint(screen);
                float viewHeight = guideCamera.orthographic
                    ? 2f * guideCamera.orthographicSize
                    : 2f * screen.z * Mathf.Tan(guideCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float cellWorld = viewHeight / Mathf.Max(1, guideCamera.pixelHeight) * cellPixels;
                float halfWorld = ArrowCells * 0.5f * cellWorld * scales[i];
                Vector3 r = right * halfWorld;
                Vector3 u = up * halfWorld;
                positions[k] = transform.InverseTransformPoint(snapped - r - u);
                positions[k + 1] = transform.InverseTransformPoint(snapped - r + u);
                positions[k + 2] = transform.InverseTransformPoint(snapped + r + u);
                positions[k + 3] = transform.InverseTransformPoint(snapped + r - u);
            }
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uvs);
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
