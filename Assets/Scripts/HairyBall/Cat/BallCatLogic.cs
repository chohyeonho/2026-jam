// 공 모양 고양이의 귀와 꼬리 셈. 순수 함수만 둔다: 귀 방향, 귀 원뿔 메시, 꼬리 대롱 메시, 꼬리가 '뿅' 나오는 배율.
// 자리는 모두 공 로컬(반지름 1, 위 +y, 얼굴과 카메라 쪽 -z)이다. 메시는 배열 묶음(BallCatMeshData)으로 돌려줘 편집기 없이도 확인한다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>정점, 법선, 삼각형 번호. Mesh로 옮기기 전의 값이다.</summary>
    public struct BallCatMeshData
    {
        public Vector3[] vertices;
        public Vector3[] normals;
        public int[] triangles;
    }

    public static class BallCatLogic
    {
        /// <summary>귀 밑면 둘레의 각 수.</summary>
        public const int EarSides = 12;
        /// <summary>귀 하나의 정점 수: 밑면 고리, 끝 아래 고리, 꼭짓점.</summary>
        public const int EarVertexCount = EarSides * 2 + 1;
        /// <summary>귀 밑면 가운데가 구 겉에서 안으로 묻히는 깊이.</summary>
        public const float EarSink = 0.08f;
        /// <summary>끝을 둥글게 하는 고리의 높이 몫과 반지름 몫.</summary>
        public const float EarTipRingHeight = 0.82f;
        public const float EarTipRingRadius = 0.22f;

        /// <summary>꼬리 마디 수와 둘레의 각 수.</summary>
        public const int TailSegments = 8;
        public const int TailSides = 8;
        /// <summary>꼬리의 정점 수: 고리 (마디+1)개와 끝 점 하나.</summary>
        public const int TailVertexCount = (TailSegments + 1) * TailSides + 1;
        /// <summary>꼬리 뿌리가 구 겉에서 안으로 묻히는 깊이.</summary>
        public const float TailSink = 0.1f;
        /// <summary>꼬리가 다 나오는 데 걸리는 시간(초).</summary>
        public const float TailPopSeconds = 0.35f;

        /// <summary>귀의 공 로컬 방향(단위 벡터). side가 음수면 왼쪽(-x), 아니면 오른쪽(+x). 꼭대기(+y)에서 좌우로 earSpread만큼 벌리고 앞(-z)으로 earTilt만큼 기울인다.</summary>
        public static Vector3 EarDirection(BallCatLook look, int side)
        {
            float spread = look.earSpreadDegrees * Mathf.Deg2Rad;
            float tilt = look.earTiltDegrees * Mathf.Deg2Rad;
            float sign = side < 0 ? -1f : 1f;
            float up = Mathf.Cos(spread);
            return new Vector3(sign * Mathf.Sin(spread), up * Mathf.Cos(tilt), -up * Mathf.Sin(tilt)).normalized;
        }

        /// <summary>두 귀를 한 메시로 만든다(공 로컬). 왼쪽 귀 정점이 먼저 온다.</summary>
        public static BallCatMeshData EarsMesh(BallCatLook look)
        {
            // 귀를 끈 본보기(BallCatLook.Ball)는 빈 메시다.
            if (!look.ears) return new BallCatMeshData { vertices = new Vector3[0], normals = new Vector3[0], triangles = new int[0] };
            var data = new BallCatMeshData
            {
                vertices = new Vector3[EarVertexCount * 2],
                normals = new Vector3[EarVertexCount * 2],
                triangles = new int[EarSides * 9 * 2],
            };
            WriteEar(look, EarDirection(look, -1), data, 0, 0);
            WriteEar(look, EarDirection(look, 1), data, EarVertexCount, EarSides * 9);
            return data;
        }

        // 축 axis를 따라 선 원뿔 하나. 밑면은 막지 않는다(구 안에 묻혀 보이지 않는다).
        static void WriteEar(BallCatLook look, Vector3 axis, BallCatMeshData data, int vertexStart, int triangleStart)
        {
            float height = Mathf.Max(look.earHeight, 1e-3f);
            float radius = Mathf.Max(look.earRadius, 1e-3f);
            Basis(axis, out Vector3 u, out Vector3 v);
            Vector3 baseCenter = axis * (1f - EarSink);
            Vector3 ringCenter = baseCenter + axis * (height * EarTipRingHeight);
            for (int i = 0; i < EarSides; i++)
            {
                float angle = i * Mathf.PI * 2f / EarSides;
                Vector3 radial = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                Vector3 normal = (radial * height + axis * radius).normalized; // 원뿔 옆면의 기울기
                data.vertices[vertexStart + i] = baseCenter + radial * radius;
                data.normals[vertexStart + i] = normal;
                data.vertices[vertexStart + EarSides + i] = ringCenter + radial * (radius * EarTipRingRadius);
                data.normals[vertexStart + EarSides + i] = (normal + axis * 0.5f).normalized; // 끝 쪽으로 조금 눕혀 둥글게 보이게
            }
            int apex = vertexStart + EarSides * 2;
            data.vertices[apex] = baseCenter + axis * height;
            data.normals[apex] = axis;

            int t = triangleStart;
            for (int i = 0; i < EarSides; i++)
            {
                int j = (i + 1) % EarSides;
                int lowI = vertexStart + i, lowJ = vertexStart + j;
                int highI = lowI + EarSides, highJ = lowJ + EarSides;
                data.triangles[t++] = lowI; data.triangles[t++] = lowJ; data.triangles[t++] = highI;
                data.triangles[t++] = lowJ; data.triangles[t++] = highJ; data.triangles[t++] = highI;
                data.triangles[t++] = highI; data.triangles[t++] = highJ; data.triangles[t++] = apex;
            }
        }

        /// <summary>꼬리 뿌리의 공 로컬 자리. 꼬리 방향으로 구 겉보다 TailSink만큼 안쪽이다.</summary>
        public static Vector3 TailRoot(Vector3 tailDirection) => SafeTail(tailDirection) * (1f - TailSink);

        /// <summary>꼬리가 말려 올라가는 쪽(단위 벡터). 공 로컬 +y에서 꼬리 방향 성분을 뺀 것이고, 꼬리가 위나 아래를 보면 +z(뒤)다.</summary>
        public static Vector3 TailCurlUp(Vector3 tailDirection)
        {
            Vector3 tail = SafeTail(tailDirection);
            Vector3 up = Vector3.up - tail * Vector3.Dot(Vector3.up, tail);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.forward - tail * Vector3.Dot(Vector3.forward, tail);
            return up.normalized;
        }

        /// <summary>꼬리 메시. 자리는 뿌리(TailRoot)를 원점으로 한 공 로컬 방향이다. 그래서 뿌리에서 배율을 0에서 1로 키우면 꼬리가 그 자리에서 나온다.
        /// 꼬리 방향으로 뻗다 끝이 위로 말리고, 끝으로 갈수록 가늘어지다 마지막 고리와 끝 점으로 둥글게 오므린다.</summary>
        public static BallCatMeshData TailMesh(BallCatLook look, Vector3 tailDirection)
        {
            Vector3 tail = SafeTail(tailDirection);
            Vector3 up = TailCurlUp(tail);
            Vector3 side = Vector3.Cross(tail, up).normalized;
            float length = Mathf.Max(look.tailLength, 1e-3f);
            float radius = Mathf.Max(look.tailRadius, 1e-3f);
            float curl = Mathf.Max(look.tailCurl, 0f) * 1.6f; // 끝에서 선 각(라디안)
            float step = length / TailSegments;

            var data = new BallCatMeshData
            {
                vertices = new Vector3[TailVertexCount],
                normals = new Vector3[TailVertexCount],
                triangles = new int[TailSegments * TailSides * 6 + TailSides * 3],
            };

            Vector3 center = Vector3.zero;
            Vector3 direction = tail;
            float lastRadius = radius;
            for (int k = 0; k <= TailSegments; k++)
            {
                float s = k / (float)TailSegments;
                direction = SpineDirection(tail, up, curl, s);
                if (k > 0)
                {
                    float mid = (k - 0.5f) / TailSegments;
                    center += SpineDirection(tail, up, curl, mid) * step;
                }
                float ringRadius = radius * (1f - 0.25f * s);
                if (k == TailSegments) ringRadius *= 0.6f; // 끝을 오므린다
                lastRadius = ringRadius;
                Vector3 v = Vector3.Cross(direction, side).normalized; // side x v = direction
                for (int i = 0; i < TailSides; i++)
                {
                    float angle = i * Mathf.PI * 2f / TailSides;
                    Vector3 radial = side * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                    int index = k * TailSides + i;
                    data.vertices[index] = center + radial * ringRadius;
                    data.normals[index] = k == TailSegments ? (radial + direction).normalized : radial;
                }
            }
            int tip = TailVertexCount - 1;
            data.vertices[tip] = center + direction * (lastRadius * 0.8f);
            data.normals[tip] = direction;

            int t = 0;
            for (int k = 0; k < TailSegments; k++)
            {
                for (int i = 0; i < TailSides; i++)
                {
                    int j = (i + 1) % TailSides;
                    int lowI = k * TailSides + i, lowJ = k * TailSides + j;
                    int highI = lowI + TailSides, highJ = lowJ + TailSides;
                    data.triangles[t++] = lowI; data.triangles[t++] = lowJ; data.triangles[t++] = highI;
                    data.triangles[t++] = lowJ; data.triangles[t++] = highJ; data.triangles[t++] = highI;
                }
            }
            int last = TailSegments * TailSides;
            for (int i = 0; i < TailSides; i++)
            {
                int j = (i + 1) % TailSides;
                data.triangles[t++] = last + i; data.triangles[t++] = last + j; data.triangles[t++] = tip;
            }
            return data;
        }

        // 등뼈의 s(0~1) 자리에서의 방향. 뿌리에서는 꼬리 방향이고 끝으로 갈수록 위로 선다.
        static Vector3 SpineDirection(Vector3 tail, Vector3 up, float curl, float s)
        {
            float angle = curl * s * s;
            return (tail * Mathf.Cos(angle) + up * Mathf.Sin(angle)).normalized;
        }

        /// <summary>꼬리가 나오는 배율. 지난 시간 0에서 0, TailPopSeconds(0.35초)부터 1이고, 그 사이에 1을 살짝 넘겼다 돌아온다('뿅').</summary>
        public static float TailPop(float elapsedSeconds) => TailPop(elapsedSeconds, TailPopSeconds);

        /// <summary>꼬리의 배율. 끝 조건이 차기 전(cleared가 false)에는 0이라 꼬리가 없고, 찬 뒤에는 지난 시간에 따라 TailPop대로 커져 0.35초부터 1이다.</summary>
        public static float TailScale(bool cleared, float secondsSinceCleared) => cleared ? TailPop(secondsSinceCleared) : 0f;

        public static float TailPop(float elapsedSeconds, float duration)
        {
            if (elapsedSeconds <= 0f) return 0f;
            if (duration <= 0f || elapsedSeconds >= duration) return 1f;
            const float back = 1.70158f;
            float t = elapsedSeconds / duration - 1f;
            return 1f + (back + 1f) * t * t * t + back * t * t;
        }

        static Vector3 SafeTail(Vector3 tailDirection)
        {
            return tailDirection.sqrMagnitude < 1e-8f ? Vector3.back : tailDirection.normalized;
        }

        // 축에 수직인 두 단위 벡터. u x v = axis다.
        static void Basis(Vector3 axis, out Vector3 u, out Vector3 v)
        {
            Vector3 reference = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            u = Vector3.Cross(axis, reference).normalized;
            v = Vector3.Cross(axis, u).normalized;
        }
    }
}
