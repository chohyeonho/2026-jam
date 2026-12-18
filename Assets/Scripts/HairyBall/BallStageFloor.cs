// 털난 공 무대의 바닥: 공 아래를 지나는 가는 수평선 하나와 공 바로 아래 납작한 타원 그림자.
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
        [Tooltip("수평선을 가로로 나눈 토막 수. 배경 휨이 토막마다 줄을 굽힌다. 적으면 굽은 줄이 꺾여 보인다.")]
        [SerializeField] int lineSegments = 400;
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

        void Awake()
        {
            Material material = MakeMaterial();
            line = MakePart("FloorLine", LineMesh(), material, 1);
            shadow = MakePart("BallShadow", ShadowMesh(), material, 0);
            Follow();
        }

        void LateUpdate() => Follow();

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

        /// <summary>줄과 그림자를 그리는 재질을 바꾼다. 배경 휨(HairyBallBackgroundWarp)이 미는 재질을 건넬 때 쓴다.</summary>
        public void UseMaterial(Material material)
        {
            if (material == null) return;
            SetMaterial(line, material);
            SetMaterial(shadow, material);
        }

        static void SetMaterial(Transform part, Material material)
        {
            if (part == null) return;
            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        // 가로로 lineSegments 토막 낸 띠. 곧을 때의 모습은 네모 한 장과 같고, 토막마다 정점이 있어 배경 휨이 줄을 굽힐 수 있다.
        Mesh LineMesh()
        {
            int n = Mathf.Max(1, lineSegments);
            float w = lineWidth * 0.5f;
            float h = lineThickness * 0.5f;
            var vertices = new Vector3[(n + 1) * 2];
            var colors = new Color[vertices.Length];
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-w, w, i / (float)n);
                vertices[i * 2] = new Vector3(x, -h, 0f);
                vertices[i * 2 + 1] = new Vector3(x, h, 0f);
                colors[i * 2] = lineColor;
                colors[i * 2 + 1] = lineColor;
            }
            var triangles = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int a = i * 2;
                int t = i * 6;
                triangles[t] = a; triangles[t + 1] = a + 3; triangles[t + 2] = a + 2;
                triangles[t + 3] = a; triangles[t + 4] = a + 1; triangles[t + 5] = a + 3;
            }
            var mesh = new Mesh { name = "FloorLine" };
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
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
