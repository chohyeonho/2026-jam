// 구 표면의 벡터장(털 방향)을 아이코스피어 정점마다 접평면 위 Vector3 하나로 가진다.
// 삼각형 안은 무게중심 보간한 뒤 그 자리 접평면에 다시 투영해 읽는다. 계산은 로컬 단위 구, 반지름은 transform의 스케일을 따른다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class SphereField : MonoBehaviour
    {
        Vector3[] vertices;
        int[] triangles;
        Vector3[] vectors;
        Vector3[] triangleCenters;
        float searchCos;
        float meanLength;
        bool meanDirty = true;

        public IReadOnlyList<Vector3> Vertices => vertices;
        public IReadOnlyList<int> Triangles => triangles;
        public IReadOnlyList<Vector3> Vectors => vectors;
        public bool IsReady => vectors != null;
        public HairyBallSettings Settings { get; private set; }

        public event Action Changed;

        public void Init(HairyBallSettings settings)
        {
            Settings = settings;
            var built = Icosphere.Build(settings != null ? settings.icosphereSubdivisions : 3);
            vertices = built.vertices;
            triangles = built.triangles;

            Vector3 axis = settings != null && settings.fieldAxis.sqrMagnitude > 1e-8f ? settings.fieldAxis.normalized : Vector3.up;
            vectors = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) vectors[i] = Vector3.Cross(axis, vertices[i]);

            int triangleCount = triangles.Length / 3;
            triangleCenters = new Vector3[triangleCount];
            for (int t = 0; t < triangleCount; t++)
                triangleCenters[t] = (vertices[triangles[t * 3]] + vertices[triangles[t * 3 + 1]] + vertices[triangles[t * 3 + 2]]).normalized;

            float edgeAngle = triangleCount > 0 ? Vector3.Angle(vertices[triangles[0]], vertices[triangles[1]]) * Mathf.Deg2Rad : 1f;
            searchCos = Mathf.Cos(Mathf.Min(2f * edgeAngle, 1.5f));
            meanDirty = true;
            NotifyChanged();
        }

        public void SetVector(int vertex, Vector3 value)
        {
            vectors[vertex] = value;
            meanDirty = true;
        }

        /// <summary>정점 벡터 길이의 평균. 털 길이와 붓 세기를 맞추는 기준이다.</summary>
        public float MeanLength()
        {
            if (!meanDirty || vectors == null) return meanLength;
            float sum = 0f;
            for (int i = 0; i < vectors.Length; i++) sum += vectors[i].magnitude;
            meanLength = vectors.Length > 0 ? sum / vectors.Length : 0f;
            meanDirty = false;
            return meanLength;
        }

        public void NotifyChanged()
        {
            meanDirty = true;
            Changed?.Invoke();
        }

        /// <summary>로컬 단위 구 위 방향에서 장을 읽는다. 결과는 그 자리 접평면 위에 있다.</summary>
        public Vector3 Evaluate(Vector3 dirOnSphere)
        {
            if (!FindTriangle(dirOnSphere, out int tri, out Vector3 bary)) return Vector3.zero;
            return EvaluateAt(tri, bary, dirOnSphere);
        }

        /// <summary>담는 삼각형을 이미 알 때 읽는다. dir은 그 삼각형이 덮는 쪽이어야 한다.</summary>
        public Vector3 EvaluateInTriangle(int tri, Vector3 dirOnSphere)
        {
            Vector3 bary = Barycentric(vertices[triangles[tri * 3]], vertices[triangles[tri * 3 + 1]], vertices[triangles[tri * 3 + 2]], dirOnSphere);
            return EvaluateAt(tri, bary, dirOnSphere);
        }

        public Vector3 EvaluateAt(int tri, Vector3 bary, Vector3 dirOnSphere)
        {
            Vector3 v = vectors[triangles[tri * 3]] * bary.x
                      + vectors[triangles[tri * 3 + 1]] * bary.y
                      + vectors[triangles[tri * 3 + 2]] * bary.z;
            return Vector3.ProjectOnPlane(v, dirOnSphere.normalized);
        }

        /// <summary>방향을 담는 삼각형과 무게중심 좌표를 찾는다. 가운데가 그 방향 쪽인 삼각형만 보고, 좌표가 모두 0 이상이면 바로 고른다.</summary>
        public bool FindTriangle(Vector3 dirOnSphere, out int tri, out Vector3 bary)
        {
            tri = -1;
            bary = new Vector3(1f / 3f, 1f / 3f, 1f / 3f);
            if (triangles == null) return false;
            Vector3 d = dirOnSphere.normalized;
            float best = float.NegativeInfinity;
            for (int t = 0; t < triangleCenters.Length; t++)
            {
                if (Vector3.Dot(triangleCenters[t], d) < searchCos) continue;
                Vector3 b = Barycentric(vertices[triangles[t * 3]], vertices[triangles[t * 3 + 1]], vertices[triangles[t * 3 + 2]], d);
                float smallest = Mathf.Min(b.x, Mathf.Min(b.y, b.z));
                if (smallest <= best) continue;
                best = smallest;
                tri = t;
                bary = b;
                if (smallest >= 0f) return true;
            }
            return tri >= 0;
        }

        /// <summary>원점에서 dir 쪽으로 낸 반직선이 삼각형 abc 평면과 만나는 점의 무게중심 좌표.</summary>
        public static Vector3 Barycentric(Vector3 a, Vector3 b, Vector3 c, Vector3 dir)
        {
            float u = Vector3.Dot(dir, Vector3.Cross(b, c));
            float v = Vector3.Dot(dir, Vector3.Cross(c, a));
            float w = Vector3.Dot(dir, Vector3.Cross(a, b));
            float sum = u + v + w;
            if (Mathf.Abs(sum) < 1e-12f) return new Vector3(1f / 3f, 1f / 3f, 1f / 3f);
            return new Vector3(u, v, w) / sum;
        }
    }
}
