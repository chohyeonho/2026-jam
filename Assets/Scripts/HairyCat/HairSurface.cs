// 2층 고양이: 털난 공 계산은 보이지 않는 구에서 그대로 돌리고, 털만 고양이 몸 겉으로 옮긴다.
// 구 방향 n마다 몸 가운데 C에서 n 쪽 먼 점에서 C로 광선을 쏘아 고양이 파트 MeshCollider에 처음 닿는 점과 법선을 구해 둔다.
// HairRenderer가 구 위에서 셈한 털 다발(세 층 털의 가닥 정점들)을 그 표면 점으로 옮기고, n을 표면 법선으로 돌리는 회전으로 눕는 방향을 접평면에 맞춘다.
// 솟는 가닥과 동그라미(SpikeRingLayer)도 같은 광선으로 고양이 겉에 놓는다.
// 이 컴포넌트가 고양이 씬의 시작점도 맡는다: 구를 몸 가운데에 놓고, 꼬리 방향을 값에 넣어 벡터장, 털, 영점 찾기, 붓, 꼬리 목표를 잇는다.
using System.Collections.Generic;
using System.Text;
using BeforeJam.HairyBall;
using UnityEngine;

namespace BeforeJam.HairyCat
{
    [DefaultExecutionOrder(-50)]
    public class HairSurface : MonoBehaviour
    {
        [Tooltip("1층과 같은 값 에셋. 실행 때 복사해 꼬리 방향만 바꿔 쓴다.")]
        [SerializeField] HairyBallSettings settings;
        [SerializeField] Camera viewCamera;
        [SerializeField] string catName = "HairyCat";
        [SerializeField] string bodyPart = "tripo_part_0";
        [SerializeField] string tailPart = "tripo_part_1";
        [Tooltip("털을 두지 않는 파트 이름(눈, 코, 수염). 비워 두면 작거나 가는 파트를 크기로 가린다.")]
        [SerializeField] string[] hairlessParts = new string[0];
        [Tooltip("꼬리 방향(몸 가운데에서 본 방향). 0이면 꼬리 파트 메시에서 몸 가운데와 가장 먼 점 쪽으로 잡는다.")]
        [SerializeField] Vector3 tailDirection = Vector3.zero;
        [Tooltip("구 반지름 = 몸통 경계 상자의 가장 긴 반쪽 길이 x 이 값.")]
        [SerializeField] float radiusScale = 1f;
        [Tooltip("털 크기 배율(구 반지름 1 기준 털에 곱한다).")]
        [SerializeField] float hairScale = 1f;
        [Tooltip("뿌리를 몸 겉에서 띄우는 높이(구 반지름 1 기준).")]
        [SerializeField] float surfaceLift = 0.01f;
        [Tooltip("표면 법선을 구 방향 쪽으로 섞는 몫 0~1. 삼각형마다 튀는 법선을 고르게 한다.")]
        [Range(0f, 1f)] [SerializeField] float normalRound = 0.35f;
        [Tooltip("구 방향 광선이 비스듬히 닿거나 몸 가운데에서 먼 겉(귀, 꼬리)은 뿌리가 성기다. 그런 뿌리의 털 다발을 이 배율까지 키워 빈 곳을 덮는다. 1이면 키우지 않는다.")]
        [Min(1f)] [SerializeField] float sparseScaleMax = 1.8f;
        [Tooltip("털 없는 얼굴 파트(눈, 코, 수염)의 경계 상자에 더하는 여유(월드). 뿌리가 그 안에 놓이는 다발은 그리지 않는다.")]
        [Min(0f)] [SerializeField] float faceMargin = 0.02f;
        [Tooltip("얼굴 파트에서 이 거리(월드) 안의 다발은 가까울수록 짧게 한다. 털끝이 눈을 덮지 않게 한다.")]
        [Min(0f)] [SerializeField] float faceNear = 0.05f;
        [Tooltip("얼굴 파트에 바로 붙은 다발의 길이 배율. faceNear 거리에서 1이 된다.")]
        [Range(0f, 1f)] [SerializeField] float faceMinScale = 0.5f;
        [Tooltip("다발 길이가 몸 반지름의 이 몫을 넘으면 longHairScale을 곱한다. 고양이 몸은 공보다 작아서다.")]
        [Min(0f)] [SerializeField] float longHairThreshold = 0.3333f;
        [Range(0.1f, 1f)] [SerializeField] float longHairScale = 0.6f;
        [Tooltip("어느 다발도(성긴 곳 키우기와 끝난 뒤 부풀림이 겹쳐도) 몸 반지름의 이 몫보다 길어지지 않는다.")]
        [Min(0.05f)] [SerializeField] float maxHairLength = 0.5f;
        [Tooltip("끝난 뒤 꼬리 둘레 털 부풀림 배율의 한도.")]
        [Min(1f)] [SerializeField] float tailFluffMax = 1.3f;
        [Tooltip("몸 가운데에서 본 방향이 꼬리 메시 쪽에서 이 각(도) 안인 뿌리를 꼬리 메시의 정점에 붙인다. 0이면 붙이지 않는다.")]
        [Range(0f, 60f)] [SerializeField] float tailSnapDegrees = 25f;
        [Tooltip("그 각 안의 뿌리 가운데 꼬리로 옮기는 몫. 나머지는 몸에 남아 꼬리 뿌리 둘레가 벗겨지지 않는다.")]
        [Range(0f, 1f)] [SerializeField] float tailSnapShare = 0.75f;
        [Tooltip("꼬리 정점에 붙인 다발의 크기 배율.")]
        [Min(0.1f)] [SerializeField] float tailHairSize = 1.8f;
        [Tooltip("이 고양이 씬의 꼬리 목표 반경(도). 0이면 값 에셋의 goalRadiusDegrees를 그대로 쓴다.")]
        [Range(0f, 90f)] [SerializeField] float goalRadiusDegrees = 22f;
        [Tooltip("공용 RasterPixel(픽셀 렌더러)을 켠다.")]
        [SerializeField] bool rasterPixel = true;
        [Tooltip("픽셀 렌더러가 이 씬에서 쓰는 재질(칸 너비와 팔레트). 비우면 렌더러 에셋의 것을 쓴다.")]
        [SerializeField] Material pixelMaterial;

        readonly List<MeshCollider> colliders = new List<MeshCollider>();
        readonly List<bool> colliderHairless = new List<bool>();
        readonly StringBuilder report = new StringBuilder();
        Vector3[] points = new Vector3[0];
        Vector3[] normals = new Vector3[0];
        float[] tailWeights = new float[0];
        float[] sizes = new float[0];
        float[] faceScales = new float[0];
        readonly List<Bounds> faceBounds = new List<Bounds>();
        Vector3[] tailPoints = new Vector3[0];   // 꼬리 메시 정점(장의 로컬 좌표)
        Vector3[] tailNormals = new Vector3[0];  // 그 정점의 법선(월드 방향)
        Vector3[] tailDirs = new Vector3[0];     // 몸 가운데에서 그 정점 쪽 단위 방향
        Vector3 tailAxis = Vector3.back;
        float tailFootprint = 1f;
        int tailIndex = -1;
        int tailSnapped;
        byte[] states = new byte[0]; // 0 아직 안 구함, 1 털 있음, 2 털 없음
        Vector3 tail = Vector3.back;
        float tailRadius = 35f;
        float tailFluff = 1f;
        float reach = 10f;
        HairyBallGoal goal;

        /// <summary>몸 가운데(월드).</summary>
        public Vector3 Center => transform.position;
        /// <summary>보이지 않는 구의 반지름(월드).</summary>
        public float Radius => transform.lossyScale.x;
        /// <summary>꼬리 방향(구 위 단위 벡터).</summary>
        public Vector3 Tail => tail;
        public HairyBallGoal Goal => goal;
        /// <summary>파트마다 경계 상자와 털 유무를 적은 글. 확인용이다.</summary>
        public string Report => report.ToString();

        void Awake()
        {
            GameObject cat = GameObject.Find(catName);
            if (cat == null)
            {
                Debug.LogError("HairSurface: 고양이 오브젝트를 찾지 못했다: " + catName, this);
                return;
            }
            MeshFilter[] filters = cat.GetComponentsInChildren<MeshFilter>();
            Bounds all = new Bounds();
            bool any = false;
            MeshFilter body = null;
            MeshFilter tailFilter = null;
            foreach (MeshFilter f in filters)
            {
                Renderer r = f.GetComponent<Renderer>();
                if (r == null || f.sharedMesh == null) continue;
                if (!any) { all = r.bounds; any = true; }
                else all.Encapsulate(r.bounds);
                if (f.name == bodyPart) body = f;
                if (f.name == tailPart) tailFilter = f;
            }
            if (!any)
            {
                Debug.LogError("HairSurface: 고양이 메시가 없다.", this);
                return;
            }

            Bounds bodyBounds = body != null ? body.GetComponent<Renderer>().bounds : all;
            Vector3 c = bodyBounds.center;
            Vector3 e = bodyBounds.extents;
            float radius = Mathf.Max(e.x, Mathf.Max(e.y, e.z)) * Mathf.Max(0.1f, radiusScale);
            // 장의 로컬 단위 구가 몸 가운데의 반지름 radius 구가 되게 한다. 회전은 두지 않아 구 방향이 곧 월드 방향이다.
            transform.SetPositionAndRotation(c, Quaternion.identity);
            transform.localScale = Vector3.one * radius;
            reach = (all.extents.magnitude + Vector3.Distance(all.center, c)) * 2f + radius;

            report.AppendLine("center " + c.ToString("F3") + " radius " + radius.ToString("F3") + " all " + all.size.ToString("F3"));
            foreach (MeshFilter f in filters)
            {
                Renderer r = f.GetComponent<Renderer>();
                if (r == null || f.sharedMesh == null) continue;
                MeshCollider col = f.GetComponent<MeshCollider>();
                if (col == null) col = f.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = f.sharedMesh;
                // 붓의 광선(Physics.Raycast)이 보이지 않는 구만 맞도록 고양이 파트는 Ignore Raycast 층에 둔다.
                f.gameObject.layer = 2;
                bool hairless = IsHairless(f.name, r.bounds, all, f == body || f == tailFilter);
                if (f == tailFilter) tailIndex = colliders.Count;
                if (hairless)
                {
                    Bounds face = r.bounds;
                    face.Expand(2f * faceMargin);
                    faceBounds.Add(face);
                }
                colliders.Add(col);
                colliderHairless.Add(hairless);
                report.AppendLine(f.name + " center " + r.bounds.center.ToString("F3") + " size " + r.bounds.size.ToString("F3")
                    + " readable " + f.sharedMesh.isReadable + " hairless " + hairless);
            }
            Physics.SyncTransforms();

            if (tailDirection.sqrMagnitude > 1e-8f) tail = tailDirection.normalized;
            else if (tailFilter != null)
            {
                Vector3 toTip = TailTip(tailFilter, c) - c;
                if (toTip.sqrMagnitude > 1e-10f) tail = toTip.normalized;
            }
            report.AppendLine("tail " + tail.ToString("F3"));
            ReadTail(tailFilter, c);
        }

        // 꼬리 메시의 정점을 읽어 둔다. 몸 가운데에서 쏜 선은 꼬리에 거의 닿지 않으므로, 꼬리 쪽 뿌리를 이 정점들에 붙여 꼬리에 털을 입힌다.
        void ReadTail(MeshFilter tailFilter, Vector3 c)
        {
            if (tailFilter == null || tailSnapDegrees <= 0f) return;
            Mesh mesh = tailFilter.sharedMesh;
            if (mesh == null || !mesh.isReadable)
            {
                report.AppendLine("tailSnap off: tail mesh not readable");
                return;
            }
            Vector3[] vertices = mesh.vertices;
            Vector3[] meshNormals = mesh.normals;
            Transform t = tailFilter.transform;
            int count = vertices.Length;
            if (count == 0) return;
            tailPoints = new Vector3[count];
            tailNormals = new Vector3[count];
            tailDirs = new Vector3[count];
            Vector3 sum = Vector3.zero;
            for (int v = 0; v < count; v++)
            {
                Vector3 world = t.TransformPoint(vertices[v]);
                Vector3 dir = (world - c).normalized;
                tailPoints[v] = transform.InverseTransformPoint(world);
                tailDirs[v] = dir;
                Vector3 nrm = meshNormals != null && meshNormals.Length == count ? t.TransformDirection(meshNormals[v]) : dir;
                tailNormals[v] = nrm.sqrMagnitude > 1e-10f ? nrm.normalized : dir;
                sum += dir;
            }
            tailAxis = sum.sqrMagnitude > 1e-10f ? sum.normalized : tail;
            tailFootprint = 1f;
            for (int v = 0; v < count; v++) tailFootprint = Mathf.Max(tailFootprint, Vector3.Angle(tailAxis, tailDirs[v]));
            report.AppendLine("tailSnap vertices " + count + " axis " + tailAxis.ToString("F3") + " footprint " + tailFootprint.ToString("F1"));
        }

        // 뿌리 i를 꼬리 메시의 정점에 붙인다. 꼬리 둘레 넓은 각의 방향을 꼬리가 차지하는 좁은 각으로 줄여, 그 방향에 가장 가까운 정점들 가운데 하나를 뿌리 번호로 고른다.
        void SnapToTail(int i, Vector3 n)
        {
            Vector3 aim = Vector3.Slerp(tailAxis, n, Mathf.Clamp01(tailFootprint / Mathf.Max(1f, tailSnapDegrees))).normalized;
            float best = -2f;
            for (int v = 0; v < tailDirs.Length; v++)
            {
                float d = Vector3.Dot(tailDirs[v], aim);
                if (d > best) best = d;
            }
            float floor = best - 0.0015f;
            int near = 0;
            for (int v = 0; v < tailDirs.Length; v++)
                if (Vector3.Dot(tailDirs[v], aim) >= floor) near++;
            int pick = (int)(Hash(i) % (uint)Mathf.Max(1, near));
            int chosen = 0;
            for (int v = 0; v < tailDirs.Length; v++)
            {
                if (Vector3.Dot(tailDirs[v], aim) < floor) continue;
                chosen = v;
                if (pick-- == 0) break;
            }
            points[i] = tailPoints[chosen];
            normals[i] = tailNormals[chosen];
            sizes[i] = tailHairSize;
            tailSnapped++;
        }

        static uint Hash(int i)
        {
            uint h = (uint)i * 2654435761u;
            h ^= h >> 15;
            return h * 2246822519u >> 8;
        }

        // 월드 자리 p에서 얼굴 파트(여유를 더한 경계 상자)까지의 거리. 안이면 0이고, 얼굴 파트가 없으면 아주 큰 값이다.
        float FaceDistance(Vector3 p)
        {
            float best = float.MaxValue;
            for (int j = 0; j < faceBounds.Count; j++)
                best = Mathf.Min(best, faceBounds[j].SqrDistance(p));
            return best == float.MaxValue ? best : Mathf.Sqrt(best);
        }

        void Start()
        {
            if (settings == null)
            {
                Debug.LogError("HairSurface: settings가 비어 있다.", this);
                return;
            }
            // 1층 값 에셋은 그대로 두고, 복사본의 꼬리 방향과 꼬리 목표 반경만 이 고양이에 맞게 바꾼다.
            HairyBallSettings runtime = Instantiate(settings);
            runtime.tailDirection = tail;
            if (goalRadiusDegrees > 0f) runtime.goalRadiusDegrees = goalRadiusDegrees;
            tailRadius = Mathf.Max(1f, runtime.tailRadiusDegrees);
            report.AppendLine("goalRadiusDegrees " + runtime.goalRadiusDegrees.ToString("F1"));

            SphereField field = GetComponent<SphereField>();
            HairRenderer hair = GetComponent<HairRenderer>();
            ZeroFinder finder = GetComponent<ZeroFinder>();
            HairyBallBrush brush = GetComponent<HairyBallBrush>();
            SphereCollider sphere = GetComponent<SphereCollider>();
            if (field == null || hair == null || finder == null)
            {
                Debug.LogError("HairSurface: SphereField, HairRenderer, ZeroFinder가 같은 오브젝트에 있어야 한다.", this);
                return;
            }
            // HairyBallBootstrap.Build와 같은 차례다.
            field.Init(runtime);
            hair.Init(field, runtime);
            // 털이 구 밖(꼬리 끝, 귀)까지 나가니 털 메시의 경계 상자를 고양이 전체가 들게 넓힌다.
            if (hair.Mesh != null)
                hair.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * (reach / Mathf.Max(1e-4f, Radius) + 1f)));
            finder.Init(field, runtime);
            if (brush != null) brush.Init(field, runtime, sphere, viewCamera != null ? viewCamera : Camera.main);
            goal = GetComponent<HairyBallGoal>();
            if (goal == null) goal = gameObject.AddComponent<HairyBallGoal>();
            goal.Init(field, finder, hair, runtime);

            // 확인용 점(영점 표지와 초록 꼬리 목표 표지)은 평소에 숨기고 F1로 켠다. 1층 공과 같다.
            if (GetComponent<DebugMarkersToggle>() == null) gameObject.AddComponent<DebugMarkersToggle>();

            TailFluff fluff = GetComponent<TailFluff>();
            if (fluff == null) fluff = gameObject.AddComponent<TailFluff>();
            fluff.Init(goal, hair, this);

            if (rasterPixel)
            {
                global::Core.RasterRendererSwitch raster = GetComponent<global::Core.RasterRendererSwitch>();
                if (raster == null) raster = gameObject.AddComponent<global::Core.RasterRendererSwitch>();
                if (pixelMaterial != null) raster.SetPixelOverride(pixelMaterial);
                raster.ShowPixel();
            }
        }

        bool IsHairless(string partName, Bounds b, Bounds all, bool keep)
        {
            for (int i = 0; i < hairlessParts.Length; i++)
                if (hairlessParts[i] == partName) return true;
            if (keep || hairlessParts.Length > 0) return false;
            // 이름을 주지 않았으면 크기로 가린다: 머리 꼭대기에 닿는 파트(귀)는 털을 두고, 그 밖의 작거나 가는 파트(눈, 코, 수염)는 두지 않는다.
            float whole = Mathf.Max(all.size.x, Mathf.Max(all.size.y, all.size.z));
            float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            float smallest = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
            bool reachesTop = b.max.y > all.max.y - 0.08f * all.size.y;
            if (reachesTop) return false;
            return largest < 0.2f * whole || smallest < 0.02f * whole;
        }

        static Vector3 TailTip(MeshFilter tailFilter, Vector3 c)
        {
            Mesh mesh = tailFilter.sharedMesh;
            Renderer r = tailFilter.GetComponent<Renderer>();
            Vector3 best = r != null ? r.bounds.center : tailFilter.transform.position;
            if (mesh == null || !mesh.isReadable) return best;
            Vector3[] vertices = mesh.vertices;
            Transform t = tailFilter.transform;
            float far = -1f;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = t.TransformPoint(vertices[i]);
                float d = (p - c).sqrMagnitude;
                if (d > far) { far = d; best = p; }
            }
            return best;
        }

        /// <summary>꼬리 둘레 털 크기 배율. 1이면 그대로다. 바꾼 뒤 HairRenderer.UpdateHair를 불러야 보인다.</summary>
        public void SetTailFluff(float scale)
        {
            tailFluff = Mathf.Clamp(scale, 0f, Mathf.Max(1f, tailFluffMax));
        }

        /// <summary>HairRenderer의 갈고리. 구 방향 n의 뿌리 root(구 위 자리)에서 난 가닥들의 정점이 positions[start..start+count)에 구 위 자리로 들어 있으면,
        /// 그 정점들을 고양이 겉으로 옮기고 vertexNormals도 겉의 법선 쪽으로 돌린다.
        /// i는 털 다발의 번호(0부터, 자리를 한 번만 구해 둔다)이고, 솟는 가닥처럼 자리가 움직이는 것은 -1을 주어 매번 새로 구한다.</summary>
        public void Place(int i, Vector3 n, Vector3 root, Vector3[] positions, Vector3[] vertexNormals, int start, int count)
        {
            if (colliders.Count == 0 || positions == null) return;
            Vector3 p;
            Vector3 normal;
            float scale;
            bool bare;
            if (i >= 0)
            {
                if (i >= states.Length) Grow(i + 1);
                if (states[i] == 0) Compute(i, n);
                p = points[i];
                normal = normals[i];
                bare = states[i] == 2;
                scale = hairScale * sizes[i] * faceScales[i] * (1f + (tailFluff - 1f) * tailWeights[i]);
            }
            else
            {
                // 솟는 가닥은 털 없는 파트 위라도 그린다(동그라미가 가리키는 자리라서). 아무 데도 닿지 않을 때만 접는다.
                bare = !Cast(n, out p, out normal, out _, out _);
                scale = hairScale;
            }
            int end = Mathf.Min(positions.Length, start + count);
            if (bare)
            {
                // 털 없는 파트(눈, 코, 수염)에 닿은 방향은 가닥을 한 점으로 접어 그리지 않는다.
                for (int v = start; v < end; v++) positions[v] = p;
                return;
            }
            // n을 표면 법선으로 돌리는 가장 작은 회전. 구의 접평면에 누운 털이 표면의 접평면에 눕는다.
            Quaternion turn = Quaternion.FromToRotation(n, normal);
            Vector3 basePoint = p + normal * surfaceLift;
            // 다발 길이(뿌리에서 가장 먼 정점까지, 몸 반지름 1 기준)를 재어 고양이 몸에 맞춘다.
            float length = 0f;
            for (int v = start; v < end; v++) length = Mathf.Max(length, (positions[v] - root).sqrMagnitude);
            length = Mathf.Sqrt(length);
            // 몸 반지름의 3분의 1을 넘는 긴 털은 줄인다.
            if (length * hairScale > longHairThreshold) scale *= longHairScale;
            // 성긴 곳 키우기와 끝난 뒤 부풀림이 겹쳐 곱해져도 몸 반지름의 maxHairLength 몫을 넘지 않게 한다.
            if (length * scale > maxHairLength) scale = maxHairLength / length;
            for (int v = start; v < end; v++)
            {
                positions[v] = basePoint + turn * ((positions[v] - root) * scale);
                if (vertexNormals != null) vertexNormals[v] = turn * vertexNormals[v];
            }
        }

        /// <summary>구 위 방향(월드, 단위 벡터가 아니어도 된다)을 받아 고양이 겉의 자리와 법선(월드)을 돌려준다. 아무 파트에도 닿지 않으면 false이고 구 위 자리를 돌려준다.</summary>
        public bool Project(Vector3 direction, out Vector3 worldPoint, out Vector3 worldNormal)
        {
            Vector3 n = direction.sqrMagnitude > 1e-12f ? direction.normalized : Vector3.up;
            worldPoint = Center + n * Radius;
            worldNormal = n;
            if (colliders.Count == 0 || !Cast(n, out Vector3 local, out Vector3 normal, out _, out _)) return false;
            worldPoint = transform.TransformPoint(local + normal * surfaceLift);
            worldNormal = normal;
            return true;
        }

        /// <summary>SpikeRingLayer의 갈고리. 보이지 않는 구 위(또는 그 조금 밖)의 월드 자리를, 같은 방향의 고양이 겉에서 같은 높이만큼 뜬 자리로 옮긴다.</summary>
        public Vector3 RingPoint(Vector3 sphereWorld)
        {
            Vector3 offset = sphereWorld - Center;
            if (!Project(offset, out Vector3 worldPoint, out Vector3 worldNormal)) return sphereWorld;
            float lift = Mathf.Max(0f, offset.magnitude - Radius);
            return worldPoint + worldNormal * lift;
        }

        /// <summary>ArrowGuideLayer의 갈고리. 구 방향 n의 화살표 사각형(앞 방향 forward, 반 변 half, 띄움 lift, 모두 구 반지름 1 기준)을
        /// 고양이 겉의 접평면에 눕혀 positions[k..k+4)에 장의 로컬 좌표로 넣는다. 털 없는 파트이거나 아무 데도 닿지 않으면 한 점으로 접어 그리지 않는다.</summary>
        public void ArrowQuad(Vector3 n, Vector3 forward, float half, float lift, Vector3[] positions, int k)
        {
            n = n.normalized;
            if (colliders.Count == 0 || !Cast(n, out Vector3 p, out Vector3 normal, out int part, out _) || colliderHairless[part])
            {
                positions[k] = positions[k + 1] = positions[k + 2] = positions[k + 3] = n;
                return;
            }
            Quaternion turn = Quaternion.FromToRotation(n, normal);
            Vector3 center = p + normal * lift;
            Vector3 f = turn * forward * half;
            Vector3 s = turn * Vector3.Cross(n, forward).normalized * half;
            positions[k] = center - f - s;
            positions[k + 1] = center - f + s;
            positions[k + 2] = center + f + s;
            positions[k + 3] = center + f - s;
        }

        void Grow(int count)
        {
            int size = Mathf.Max(count, states.Length * 2);
            System.Array.Resize(ref states, size);
            System.Array.Resize(ref points, size);
            System.Array.Resize(ref normals, size);
            System.Array.Resize(ref tailWeights, size);
            System.Array.Resize(ref sizes, size);
            System.Array.Resize(ref faceScales, size);
        }

        void Compute(int i, Vector3 n)
        {
            tailWeights[i] = 1f - Mathf.SmoothStep(0f, 1f, Vector3.Angle(n, tail) / tailRadius);
            faceScales[i] = 1f;
            bool hit = Cast(n, out points[i], out normals[i], out int part, out sizes[i]);
            // 꼬리 쪽 뿌리: 선이 꼬리에 닿지 않았으면 꼬리 메시의 정점에 붙여 꼬리가 맨살로 드러나지 않게 한다.
            if (tailDirs.Length > 0 && part != tailIndex && Vector3.Angle(n, tailAxis) < tailSnapDegrees
                && (Hash(i) >> 4) % 1000u < (uint)(tailSnapShare * 1000f))
            {
                SnapToTail(i, n);
                states[i] = 1;
                return;
            }
            if (!hit || colliderHairless[part])
            {
                states[i] = 2;
                return;
            }
            // 얼굴 구역: 눈, 코, 수염 파트의 경계 안에 놓인 뿌리는 그리지 않고, 가까운 뿌리는 가까울수록 짧게 한다.
            float d = FaceDistance(transform.TransformPoint(points[i]));
            if (d <= 0f)
            {
                states[i] = 2;
                return;
            }
            if (d < faceNear) faceScales[i] = Mathf.Lerp(faceMinScale, 1f, d / faceNear);
            states[i] = 1;
        }

        // 몸 가운데에서 n 쪽 먼 점에서 가운데로 광선을 쏘아 처음 닿는 겉의 점(장의 로컬 좌표)과 법선, 닿은 파트 번호를 구한다.
        // size는 그 뿌리의 털 다발 크기 배율이다: 구 방향 뿌리는 겉이 가운데에서 멀수록(거리 d), 광선이 비스듬히 닿을수록(cos) 성기게 놓이므로
        // d / sqrt(cos)만큼, sparseScaleMax까지 키워 귀와 꼬리의 빈 곳을 덮는다.
        bool Cast(Vector3 n, out Vector3 localPoint, out Vector3 normal, out int part, out float size)
        {
            Vector3 c = transform.position;
            Ray ray = new Ray(c + n * reach, -n);
            float best = float.MaxValue;
            part = -1;
            RaycastHit bestHit = default;
            for (int j = 0; j < colliders.Count; j++)
            {
                if (colliders[j] == null) continue;
                if (colliders[j].Raycast(ray, out RaycastHit hit, reach) && hit.distance < best)
                {
                    best = hit.distance;
                    part = j;
                    bestHit = hit;
                }
            }
            if (part < 0)
            {
                localPoint = n;
                normal = n;
                size = 1f;
                return false;
            }
            localPoint = transform.InverseTransformPoint(bestHit.point);
            float cos = Mathf.Max(0.2f, Vector3.Dot(bestHit.normal, n));
            size = Mathf.Clamp(localPoint.magnitude / Mathf.Sqrt(cos), 1f, Mathf.Max(1f, sparseScaleMax));
            Vector3 mixed = Vector3.Lerp(bestHit.normal, n, normalRound);
            normal = mixed.sqrMagnitude > 1e-10f ? mixed.normalized : n;
            return true;
        }
    }
}
