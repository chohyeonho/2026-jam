// 털난 공 무대의 바닥: 공 아래를 지나는 가는 수평선 하나와 공 바로 아래 납작한 타원 그림자.
// 수평선은 값 에셋의 stageFloorLine이 켜져 있을 때만 보인다(방 그림 배경과 어긋나 기본은 끔). 그림자는 늘 보인다.
// 레퍼런스 영상처럼 바닥면은 그리지 않고 선과 그림자로만 바닥을 알린다.
// 공의 자식이 아니라 따로 있어서 공을 돌려도 그림자는 돌지 않는다. 메시는 실행 때 만든다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class BallStageFloor : MonoBehaviour
    {
        [Tooltip("그림자와 선이 놓일 공. 위치만 따르고 회전은 따르지 않는다.")]
        [SerializeField] Transform ball;
        [Tooltip("공 반지름(월드 단위)")]
        [SerializeField] float ballRadius = 1f;
        [Tooltip("수평선 색. 배경 #1A2035보다 조금 밝게 둔다.")]
        [SerializeField] Color lineColor = new Color(0.17f, 0.2f, 0.3f, 1f);
        [SerializeField] float lineWidth = 40f;
        [SerializeField] float lineThickness = 0.014f;
        [Tooltip("수평선이 공 중심보다 얼마나 뒤에 있는지. 공이 선의 가운데를 가린다.")]
        [SerializeField] float lineDepth = 0.3f;
        [SerializeField] Color shadowColor = new Color(0f, 0f, 0f, 0.4f);
        [Tooltip("그림자 타원의 가로, 세로 반지름(공 반지름 배)")]
        [SerializeField] Vector2 shadowRadius = new Vector2(1.1f, 0.5f);
        [Tooltip("그림자 가장자리가 흐려지기 시작하는 곳(반지름 비)")]
        [SerializeField] float shadowSolid = 0.7f;
        [SerializeField] int shadowSegments = 48;

        Transform line;
        Transform shadow;
        HairyBallSettings settings;

        /// <summary>값 에셋을 받는다. 가로 줄은 값 에셋의 stageFloorLine이 켜져 있을 때만 보이고, 받지 않으면 보이지 않는다. 그림자는 늘 보인다.</summary>
        public void Init(HairyBallSettings source)
        {
            settings = source;
            ShowLine();
        }

        void ShowLine()
        {
            if (line == null) return;
            bool on = settings != null && settings.stageFloorLine;
            if (line.gameObject.activeSelf != on) line.gameObject.SetActive(on);
        }

        void Awake()
        {
            Material material = MakeMaterial();
            line = MakePart("FloorLine", LineMesh(), material, 1);
            shadow = MakePart("BallShadow", ShadowMesh(), MakeShadowMaterial(material), 0);
            ShowLine();
            Follow();
        }

        void LateUpdate()
        {
            ShowLine();
            Follow();
        }

        void Follow()
        {
            Vector3 center = ball != null ? ball.position : Vector3.zero;
            float floorY = center.y - ballRadius;
            if (shadow != null) shadow.SetPositionAndRotation(new Vector3(center.x, floorY - 0.005f, center.z), Quaternion.identity);
            if (line != null) line.SetPositionAndRotation(new Vector3(center.x, floorY, center.z + lineDepth), Quaternion.identity);
        }

        static Material MakeMaterial()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            return new Material(shader) { name = "BallStageFloor" };
        }

        // 그림자는 아래 그림에 곱해 어둡게만 하고 알파를 쓰지 않는 셰이더(Assets/Resources/BallStageShadow.shader)로 그린다.
        // 방 그림 배경의 '색을 지키는 칸' 표시(알파 0)가 그림자 아래에서도 남아, 그림자가 점무늬가 아니라 어두운 타원으로 보인다.
        // 셰이더를 못 읽으면 선과 같은 재질로 그린다.
        static Material MakeShadowMaterial(Material fallback)
        {
            Shader shader = Resources.Load<Shader>("BallStageShadow");
            if (shader == null) return fallback;
            return new Material(shader) { name = "BallStageShadow" };
        }

        Transform MakePart(string partName, Mesh mesh, Material material, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;
            return go.transform;
        }

        Mesh LineMesh()
        {
            float w = lineWidth * 0.5f;
            float h = lineThickness * 0.5f;
            var mesh = new Mesh { name = "FloorLine" };
            mesh.vertices = new[] { new Vector3(-w, -h, 0f), new Vector3(w, -h, 0f), new Vector3(w, h, 0f), new Vector3(-w, h, 0f) };
            mesh.colors = new[] { lineColor, lineColor, lineColor, lineColor };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            return mesh;
        }

        // 바닥(xz) 위 타원. 가운데부터 shadowSolid까지는 진하고, 그 밖은 가장자리로 가며 투명해진다.
        Mesh ShadowMesh()
        {
            int n = Mathf.Max(8, shadowSegments);
            float rx = shadowRadius.x * ballRadius;
            float rz = shadowRadius.y * ballRadius;
            Color edge = new Color(shadowColor.r, shadowColor.g, shadowColor.b, 0f);
            var vertices = new Vector3[1 + n * 2];
            var colors = new Color[vertices.Length];
            vertices[0] = Vector3.zero;
            colors[0] = shadowColor;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var dir = new Vector3(Mathf.Cos(a) * rx, 0f, Mathf.Sin(a) * rz);
                vertices[1 + i] = dir * shadowSolid;
                colors[1 + i] = shadowColor;
                vertices[1 + n + i] = dir;
                colors[1 + n + i] = edge;
            }
            var triangles = new int[n * 9];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int t = i * 9;
                triangles[t] = 0; triangles[t + 1] = 1 + j; triangles[t + 2] = 1 + i;
                triangles[t + 3] = 1 + i; triangles[t + 4] = 1 + j; triangles[t + 5] = 1 + n + i;
                triangles[t + 6] = 1 + j; triangles[t + 7] = 1 + n + j; triangles[t + 8] = 1 + n + i;
            }
            var mesh = new Mesh { name = "BallShadow" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
