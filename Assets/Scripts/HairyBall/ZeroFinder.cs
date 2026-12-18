// 구 벡터장의 영점(벡터가 0인 자리)을 감김수로 찾는다. 찾은 영점은 종류로 나눠 튀어나온 곳(Spikes)과 털 다발을 그릴 곳(Tufts)으로도 내준다.
// 확인용 색 구슬은 영점마다 종류를 가리지 않고 두지만 평소에는 보이지 않는다(DebugMarkersToggle이 숨기고 F1로만 켠다).
// 삼각형 둘레의 감김수가 0이 아니거나 아주 짧은 벡터가 있으면 네 조각으로 나눠 좁히고, 같은 자리 후보는 둘레 원으로 다시 재어 하나로 합친다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public struct Zero
    {
        public Vector3 position; // 로컬 단위 구 위 자리
        public int index;

        public Zero(Vector3 position, int index)
        {
            this.position = position;
            this.index = index;
        }
    }

    public class ZeroFinder : MonoBehaviour
    {
        [SerializeField] float markerSize = 0.08f;
        [SerializeField] float markerLift = 1.03f;
        [Tooltip("비워 두면 Primitive Sphere의 기본 재질에 색만 준다.")]
        [SerializeField] Material markerMaterial;
        [SerializeField] int circleSamples = 24;

        struct Candidate
        {
            public Vector3 position;
            public int index;
            public float minLength;
        }

        SphereField field;
        HairyBallSettings settings;
        readonly List<Zero> zeros = new List<Zero>();
        readonly List<Zero> spikes = new List<Zero>();
        readonly List<Zero> tufts = new List<Zero>();
        readonly List<Candidate> candidates = new List<Candidate>();
        readonly List<Vector3> samples = new List<Vector3>();
        readonly List<GameObject> markers = new List<GameObject>();
        MaterialPropertyBlock block;
        float topEdgeAngle = 0.3f;
        bool dirty;

        public IReadOnlyList<Zero> Zeros => zeros;
        /// <summary>튀어나온 곳: 지수가 0이 아닌 영점 가운데 털이 밖으로 퍼지거나 안으로 모여 솟는 지점만(SpikeKindLogic). 털이 빙 돌기만 하는 지점은 빠진다.
        /// 표시(둘레 어둡게 하기, 느낌표)는 이 목록만 읽는다. 판정(HairyBallGoal)과 끌기는 Zeros를 그대로 읽는다.</summary>
        public IReadOnlyList<Zero> Spikes => spikes;
        /// <summary>털 다발을 그릴 지점: Spikes에, 털이 빙 돌기만 하지만 판정이 아직 꼬리 쪽으로 보내야 한다고 세는 지점(꼬리에서 goalRadiusDegrees 밖)을 더한 것.</summary>
        public IReadOnlyList<Zero> Tufts => tufts;
        public int IndexSum { get; private set; }
        public int ZeroCount => zeros.Count;
        /// <summary>영점 표지 재질. 꼬리 목표 표지도 같은 재질을 쓴다. 비어 있으면 null.</summary>
        public Material MarkerMaterial => markerMaterial;
        public event Action Found;

        public void Init(SphereField field, HairyBallSettings settings)
        {
            if (this.field != null) this.field.Changed -= OnChanged;
            this.field = field;
            this.settings = settings;
            var v = field.Vertices;
            var t = field.Triangles;
            if (t != null && t.Count >= 3) topEdgeAngle = Vector3.Angle(v[t[0]], v[t[1]]) * Mathf.Deg2Rad;
            field.Changed += OnChanged;
            dirty = true;
        }

        void OnDestroy()
        {
            if (field != null) field.Changed -= OnChanged;
        }

        void OnChanged() => dirty = true;

        void LateUpdate()
        {
            if (!dirty || field == null || !field.IsReady) return;
            dirty = false;
            FindZeros();
        }

        /// <summary>샘플들을 normal 접평면의 2D 기저로 옮겨 이웃 쌍의 부호 있는 각을 더하고 2파이로 나눠 반올림한다. 샘플은 normal 둘레 반시계 차례다.</summary>
        public static int WindingIndex(IReadOnlyList<Vector3> samples, Vector3 normal, out bool tiny)
        {
            return WindingIndex(samples, normal, out tiny, 1e-4f);
        }

        public static int WindingIndex(IReadOnlyList<Vector3> samples, Vector3 normal, out bool tiny, float tinyLength)
        {
            tiny = false;
            int count = samples != null ? samples.Count : 0;
            if (count < 2) return 0;
            Vector3 n = normal.sqrMagnitude > 1e-12f ? normal.normalized : Vector3.up;
            Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(n, e1); // Cross(e1, e2) = n
            float total = 0f;
            Vector2 first = Vector2.zero, previous = Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Vector3.ProjectOnPlane(samples[i], n);
                var q = new Vector2(Vector3.Dot(p, e1), Vector3.Dot(p, e2));
                if (q.magnitude < tinyLength) tiny = true;
                if (i == 0) first = q;
                else total += SignedAngle(previous, q);
                previous = q;
            }
            total += SignedAngle(previous, first);
            return Mathf.RoundToInt(total / (2f * Mathf.PI));
        }

        static float SignedAngle(Vector2 u, Vector2 v)
        {
            return Mathf.Atan2(u.x * v.y - u.y * v.x, u.x * v.x + u.y * v.y);
        }

        public void FindZeros()
        {
            zeros.Clear();
            candidates.Clear();
            if (field != null && field.IsReady && settings != null)
            {
                float tinyLength = settings.smallVectorThreshold * Mathf.Max(field.MeanLength(), 1e-6f);
                var v = field.Vertices;
                var t = field.Triangles;
                for (int tri = 0; tri < t.Count / 3; tri++)
                    Refine(tri, v[t[tri * 3]], v[t[tri * 3 + 1]], v[t[tri * 3 + 2]], 0, tinyLength);
                MergeAndConfirm(tinyLength);
            }
            int sum = 0;
            for (int i = 0; i < zeros.Count; i++) sum += zeros[i].index;
            IndexSum = sum;
            SortKinds();
            UpdateMarkers();
            Found?.Invoke();
        }

        // 영점을 종류로 나눈다: 솟는 곳(Spikes)과 털 다발을 그릴 곳(Tufts). 영점 목록(Zeros)은 그대로다.
        void SortKinds()
        {
            spikes.Clear();
            tufts.Clear();
            if (field == null || !field.IsReady || settings == null) return;
            Vector3 tail = HairyBallGoal.TailOf(settings);
            for (int i = 0; i < zeros.Count; i++)
            {
                if (zeros[i].index == 0 || zeros[i].position.sqrMagnitude < 1e-12f) continue;
                bool whorl = SpikeKindLogic.IsWhorl(field.Evaluate, zeros[i].position, zeros[i].index);
                if (!whorl) spikes.Add(zeros[i]);
                if (SpikeKindLogic.DrawsTuft(whorl, Vector3.Angle(zeros[i].position, tail), settings.goalRadiusDegrees)) tufts.Add(zeros[i]);
            }
        }

        bool Refine(int tri, Vector3 a, Vector3 b, Vector3 c, int depth, float tinyLength)
        {
            int index = MeasureTriangle(tri, a, b, c, tinyLength, out bool tiny, out float minLength, out Vector3 minPosition);
            if (index == 0 && !tiny) return false;
            Vector3 center = (a + b + c).normalized;
            if (depth >= settings.refineDepth)
            {
                candidates.Add(new Candidate { position = index != 0 ? center : minPosition, index = index, minLength = minLength });
                return true;
            }
            Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
            bool found = Refine(tri, a, ab, ca, depth + 1, tinyLength);
            found |= Refine(tri, b, bc, ab, depth + 1, tinyLength);
            found |= Refine(tri, c, ca, bc, depth + 1, tinyLength);
            found |= Refine(tri, ab, bc, ca, depth + 1, tinyLength);
            if (!found && index != 0)
            {
                candidates.Add(new Candidate { position = center, index = index, minLength = minLength });
                found = true;
            }
            return found;
        }

        int MeasureTriangle(int tri, Vector3 a, Vector3 b, Vector3 c, float tinyLength, out bool tiny, out float minLength, out Vector3 minPosition)
        {
            int perEdge = Mathf.Max(1, settings.boundarySamplesPerEdge);
            samples.Clear();
            minLength = float.MaxValue;
            minPosition = a;
            AddEdge(tri, a, b, perEdge, ref minLength, ref minPosition);
            AddEdge(tri, b, c, perEdge, ref minLength, ref minPosition);
            AddEdge(tri, c, a, perEdge, ref minLength, ref minPosition);
            return WindingIndex(samples, a + b + c, out tiny, tinyLength);
        }

        void AddEdge(int tri, Vector3 from, Vector3 to, int perEdge, ref float minLength, ref Vector3 minPosition)
        {
            for (int k = 0; k < perEdge; k++)
            {
                Vector3 p = Vector3.Lerp(from, to, k / (float)perEdge).normalized;
                Vector3 value = field.EvaluateInTriangle(tri, p);
                float length = value.magnitude;
                if (length < minLength)
                {
                    minLength = length;
                    minPosition = p;
                }
                samples.Add(value);
            }
        }

        // 모서리에 걸친 영점은 두 조각 모두에서, 또는 어느 쪽에서도 안 잡힐 수 있다.
        // 그래서 후보를 자리별로 모은 뒤 이웃 조각까지 감싸는 둘레 원으로 다시 재어, 한 자리에 영점 하나만 둔다.
        void MergeAndConfirm(float tinyLength)
        {
            float pieceAngle = topEdgeAngle / (1 << Mathf.Clamp(settings.refineDepth, 0, 16));
            float sameRadius = 3f * pieceAngle;
            float clusterRadius = Mathf.Max(topEdgeAngle, sameRadius);

            var groups = new List<List<Candidate>>();
            foreach (var candidate in candidates)
            {
                if (candidate.index == 0) continue;
                List<Candidate> home = null;
                foreach (var group in groups)
                    if (Angle(group[0].position, candidate.position) < sameRadius) { home = group; break; }
                if (home == null) { home = new List<Candidate>(); groups.Add(home); }
                home.Add(candidate);
            }
            foreach (var group in groups)
            {
                Vector3 sum = Vector3.zero;
                foreach (var member in group) sum += member.position;
                Vector3 center = sum.sqrMagnitude > 1e-12f ? sum.normalized : group[0].position;
                float spread = 0f;
                foreach (var member in group) spread = Mathf.Max(spread, Angle(center, member.position));
                Confirm(center, Mathf.Max(spread + 2f * pieceAngle, sameRadius), sameRadius, tinyLength);
            }

            // 지수는 0인데 아주 짧은 벡터만 보인 후보: 지수가 잡힌 후보 곁이 아니면 가장 짧은 자리 둘레를 다시 잰다.
            var lonely = new List<Candidate>();
            foreach (var candidate in candidates)
            {
                if (candidate.index != 0) continue;
                bool nearCounted = false;
                foreach (var other in candidates)
                    if (other.index != 0 && Angle(other.position, candidate.position) < clusterRadius) { nearCounted = true; break; }
                if (nearCounted) continue;
                int match = -1;
                for (int i = 0; i < lonely.Count; i++)
                    if (Angle(lonely[i].position, candidate.position) < clusterRadius) { match = i; break; }
                if (match < 0) lonely.Add(candidate);
                else if (candidate.minLength < lonely[match].minLength) lonely[match] = candidate;
            }
            foreach (var candidate in lonely)
                Confirm(candidate.position, sameRadius, sameRadius, tinyLength);
        }

        void Confirm(Vector3 center, float radius, float sameRadius, float tinyLength)
        {
            int index = MeasureCircle(center, radius, tinyLength);
            if (index == 0) return;
            for (int i = 0; i < zeros.Count; i++)
                if (Angle(zeros[i].position, center) < radius + sameRadius) return;
            zeros.Add(new Zero(center, index));
        }

        int MeasureCircle(Vector3 center, float radius, float tinyLength)
        {
            Vector3 n = center.normalized;
            Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(n, e1);
            int count = Mathf.Max(8, circleSamples);
            samples.Clear();
            for (int k = 0; k < count; k++)
            {
                float around = 2f * Mathf.PI * k / count; // e1에서 e2 쪽, n 둘레 반시계
                Vector3 p = n * Mathf.Cos(radius) + (e1 * Mathf.Cos(around) + e2 * Mathf.Sin(around)) * Mathf.Sin(radius);
                samples.Add(field.Evaluate(p.normalized));
            }
            return WindingIndex(samples, n, out _, tinyLength);
        }

        static float Angle(Vector3 a, Vector3 b)
        {
            return Vector3.Angle(a, b) * Mathf.Deg2Rad;
        }

        public static Color ColorFor(int index)
        {
            if (index == 1) return Color.red;
            if (index == -1) return Color.blue;
            if (index >= 2) return Color.yellow;
            return Color.white;
        }

        void UpdateMarkers()
        {
            if (field == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            while (markers.Count < zeros.Count) markers.Add(CreateMarker());
            for (int i = 0; i < markers.Count; i++)
            {
                GameObject marker = markers[i];
                if (marker == null) continue;
                bool shown = i < zeros.Count;
                marker.SetActive(shown);
                if (!shown) continue;
                marker.transform.localPosition = zeros[i].position * markerLift;
                marker.transform.localScale = Vector3.one * markerSize;
                Color color = ColorFor(zeros[i].index);
                var markerRenderer = marker.GetComponent<Renderer>();
                markerRenderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                markerRenderer.SetPropertyBlock(block);
            }
        }

        GameObject CreateMarker()
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Zero Marker";
            var markerCollider = marker.GetComponent<Collider>();
            if (markerCollider != null) DestroyImmediate(markerCollider); // 붓 광선을 막지 않게 바로 지운다
            marker.transform.SetParent(field.transform, false);
            if (markerMaterial != null) marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
            return marker;
        }
    }
}
