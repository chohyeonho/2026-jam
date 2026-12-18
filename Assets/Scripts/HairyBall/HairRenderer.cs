// 구의 털을 리본 하나씩(정점 4, 삼각형 2) 한 메시로 그린다. 뿌리는 피보나치 구로 고르게 두고,
// 뿌리에서 읽은 벡터 쪽으로 눕히며 길이는 벡터 크기를 따른다. 장이 바뀐 프레임에 한 번 정점을 고친다.
using UnityEngine;
using UnityEngine.Rendering;

namespace BeforeJam.HairyBall
{
    public class HairRenderer : MonoBehaviour
    {
        [Tooltip("정점 색을 쓰는 재질(URP Unlit 정점 색). 다음 단계에서 만든다.")]
        [SerializeField] Material hairMaterial;
        [SerializeField] Color rootColor = new Color(0.22f, 0.13f, 0.07f, 1f);
        [SerializeField] Color tipColor = new Color(0.96f, 0.82f, 0.56f, 1f);
        [Tooltip("뿌리를 구 표면에서 띄우는 높이(구 반지름 1 기준). 몸통 구와 겹쳐 깜박이지 않게 한다.")]
        [SerializeField] float rootLift = 0.002f;
        [SerializeField] float maxLengthScale = 1.5f;
        [SerializeField] float tipLiftRatio = 0.25f;

        SphereField field;
        HairyBallSettings settings;
        GameObject hairObject;
        Mesh mesh;
        Vector3[] roots;
        int[] rootTriangles;
        Vector3[] rootBary;
        Vector3[] positions;
        bool dirty;

        public Mesh Mesh => mesh;

        public void Init(SphereField field, HairyBallSettings settings)
        {
            if (this.field != null) this.field.Changed -= OnChanged;
            this.field = field;
            this.settings = settings;
            BuildRoots();
            BuildMesh();
            field.Changed += OnChanged;
            UpdateHair();
        }

        void OnDestroy()
        {
            if (field != null) field.Changed -= OnChanged;
            if (mesh != null) Destroy(mesh);
        }

        void OnChanged() => dirty = true;

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            UpdateHair();
        }

        void BuildRoots()
        {
            int count = Mathf.Max(1, settings.hairCount);
            roots = new Vector3[count];
            rootTriangles = new int[count];
            rootBary = new Vector3[count];
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * goldenAngle;
                roots[i] = new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
                field.FindTriangle(roots[i], out int tri, out Vector3 bary);
                rootTriangles[i] = Mathf.Max(0, tri);
                rootBary[i] = bary;
            }
        }

        void BuildMesh()
        {
            if (hairObject == null)
            {
                // 털 정점은 장의 로컬 단위 구 좌표라 장의 transform 아래에 둔다.
                hairObject = new GameObject("Hair", typeof(MeshFilter), typeof(MeshRenderer));
                hairObject.transform.SetParent(field.transform, false);
            }
            if (mesh != null) Destroy(mesh);
            mesh = new Mesh { name = "Hair", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();

            int count = roots.Length;
            positions = new Vector3[count * 4];
            var colors = new Color[count * 4];
            var indices = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                int v = i * 4;
                colors[v] = rootColor;
                colors[v + 1] = rootColor;
                colors[v + 2] = tipColor;
                colors[v + 3] = tipColor;
                // 차례 0,2,1 / 0,3,2는 바깥(법선 쪽)에서 앞면이다.
                int k = i * 6;
                indices[k] = v; indices[k + 1] = v + 2; indices[k + 2] = v + 1;
                indices[k + 3] = v; indices[k + 4] = v + 3; indices[k + 5] = v + 2;
            }
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            float reach = 1f + rootLift + settings.hairLength * maxLengthScale * 1.5f;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * reach));

            hairObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            var meshRenderer = hairObject.GetComponent<MeshRenderer>();
            if (hairMaterial != null) meshRenderer.sharedMaterial = hairMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        public void UpdateHair()
        {
            if (field == null || !field.IsReady || mesh == null) return;
            float mean = field.MeanLength();
            if (mean < 1e-6f) mean = 1f;
            float halfWidth = settings.hairWidth * 0.5f;
            for (int i = 0; i < roots.Length; i++)
            {
                Vector3 n = roots[i];
                Vector3 v = field.EvaluateAt(rootTriangles[i], rootBary[i], n);
                float magnitude = v.magnitude;
                Vector3 root = n * (1f + rootLift);
                Vector3 dir;
                float length;
                if (magnitude > 1e-6f)
                {
                    dir = v / magnitude;
                    length = settings.hairLength * Mathf.Min(magnitude / mean, maxLengthScale);
                }
                else
                {
                    dir = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
                    length = 0f;
                }
                Vector3 side = Vector3.Cross(n, dir).normalized * halfWidth;
                Vector3 tip = root + dir * length + n * (length * tipLiftRatio);
                int k = i * 4;
                positions[k] = root - side;
                positions[k + 1] = root + side;
                positions[k + 2] = tip + side;
                positions[k + 3] = tip - side;
            }
            mesh.SetVertices(positions);
        }
    }
}
