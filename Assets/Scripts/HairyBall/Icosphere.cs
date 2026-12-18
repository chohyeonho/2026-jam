// 정점을 공유하는 단위 구 아이코스피어를 만든다. 정이십면체를 모서리 가운데 점으로 나누고 구 위로 민다.
// 삼각형 차례는 Cross(b-a, c-a)가 바깥을 향하는 차례(오른손 좌표로 보면 바깥에서 반시계, Unity 화면에서는 앞면)다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class Icosphere
    {
        static readonly int[] BaseTriangles =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        public static (Vector3[] vertices, int[] triangles) Build(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var vertices = new List<Vector3>
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            for (int i = 0; i < vertices.Count; i++) vertices[i] = vertices[i].normalized;

            var triangles = new List<int>(BaseTriangles);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                if (!IsOutward(vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]))
                {
                    int swap = triangles[i + 1];
                    triangles[i + 1] = triangles[i + 2];
                    triangles[i + 2] = swap;
                }
            }

            for (int s = 0; s < Mathf.Max(0, subdivisions); s++)
            {
                var middles = new Dictionary<long, int>();
                var next = new List<int>(triangles.Count * 4);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    int ab = Middle(a, b, vertices, middles);
                    int bc = Middle(b, c, vertices, middles);
                    int ca = Middle(c, a, vertices, middles);
                    next.Add(a); next.Add(ab); next.Add(ca);
                    next.Add(b); next.Add(bc); next.Add(ab);
                    next.Add(c); next.Add(ca); next.Add(bc);
                    next.Add(ab); next.Add(bc); next.Add(ca);
                }
                triangles = next;
            }

            return (vertices.ToArray(), triangles.ToArray());
        }

        /// <summary>Cross(b-a, c-a)가 삼각형 가운데에서 바깥을 향하면 참.</summary>
        public static bool IsOutward(Vector3 a, Vector3 b, Vector3 c)
        {
            return Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) > 0f;
        }

        static int Middle(int a, int b, List<Vector3> vertices, Dictionary<long, int> middles)
        {
            long low = Mathf.Min(a, b), high = Mathf.Max(a, b);
            long key = (low << 32) | high;
            if (middles.TryGetValue(key, out int index)) return index;
            index = vertices.Count;
            vertices.Add(((vertices[a] + vertices[b]) * 0.5f).normalized);
            middles.Add(key, index);
            return index;
        }
    }
}
