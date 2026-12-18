// 공 모양 고양이의 귀와 꼬리 셈. 순수 함수만 둔다: 귀 방향, 귀 원뿔 메시, 꼬리 대롱 메시, 달성도에 따른 꼬리 길이와 그 길이를 부드럽게 따라가기.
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
        /// <summary>보이는 꼬리 길이가 달성도를 따라가는 시간 상수(초). 이 시간마다 남은 차이가 약 37%로 준다. 너무 굼뜸 0.6, 너무 빠름(떨림) 0.05, 중간 0.25.</summary>
        public const float TailFollowSeconds = 0.25f;
        /// <summary>보이는 길이와 목표의 차이가 이보다 작으면 목표에 닿은 것으로 맞춘다.</summary>
        public const float TailFollowSnap = 0.002f;
        /// <summary>아주 짧은 꼬리의 굵기 몫. 길이 몫이 0일 때 이 굵기에서 시작해 TailThickAt에서 제 굵기가 된다.</summary>
        public const float TailThinShare = 0.6f;
        public const float TailThickAt = 0.3f;
        /// <summary>몸통 대롱의 끝 점이 마지막 고리에서 나가는 거리(마지막 고리 반지름의 배). 끝이 둥글지 않고 뾰족하다.</summary>
        public const float TailTipReach = 2.5f;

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

        /// <summary>달성도(0 아무것도 안 됨, 1 다 됨)에서의 꼬리 길이. 달성도에 비례한다: 0이면 0, 0.5면 절반, 1이면 look.tailLength.</summary>
        public static float TailLength(BallCatLook look, float achievement) => Mathf.Max(look.tailLength, 0f) * Mathf.Clamp01(achievement);

        /// <summary>길이 몫 grow(0~1)에서의 굵기 몫. 아주 짧을 때 넓적한 원반으로 보이지 않게 TailThinShare에서 시작해 TailThickAt부터 1이다.</summary>
        public static float TailThickness(float grow)
        {
            float t = Mathf.Clamp01(Mathf.Clamp01(grow) / TailThickAt);
            return Mathf.Lerp(TailThinShare, 1f, t * t * (3f - 2f * t));
        }

        /// <summary>보이는 길이 몫 current가 목표 target을 부드럽게 따라간 다음 값. 지수 따라가기라 목표를 넘지 않고, 차이가 TailFollowSnap보다 작아지면 목표가 된다.</summary>
        public static float TailFollow(float current, float target, float deltaSeconds) => TailFollow(current, target, deltaSeconds, TailFollowSeconds);

        public static float TailFollow(float current, float target, float deltaSeconds, float timeConstant)
        {
            if (deltaSeconds <= 0f) return current;
            if (timeConstant <= 0f) return target;
            float next = target + (current - target) * Mathf.Exp(-deltaSeconds / timeConstant);
            return Mathf.Abs(next - target) < TailFollowSnap ? target : next;
        }

        /// <summary>다 자란 꼬리 메시(길이 몫 1).</summary>
        public static BallCatMeshData TailMesh(BallCatLook look, Vector3 tailDirection) => TailMesh(look, tailDirection, 1f);

        /// <summary>꼬리 메시. 자리는 뿌리(TailRoot)를 원점으로 한 공 로컬 방향이다. grow(0~1)는 보이는 길이 몫이고, 길이가 그만큼만 뿌리에서 밖으로 자란다.
        /// 꼬리 방향으로 뻗다 끝이 위로 말리고, 굵기는 TailFurLogic의 윤곽을 따른다: 뿌리는 넓게 퍼지고 가운데는 굵고 끝은 뾰족하다.</summary>
        public static BallCatMeshData TailMesh(BallCatLook look, Vector3 tailDirection, float grow) => TailMesh(look, tailDirection, grow, TailFurTuning.Default);

        /// <summary>굵기 윤곽 값(fur)을 준 꼬리 메시. 이 대롱은 털 올 속에 숨는 몸통이라 윤곽(TailFurLogic.Width)보다 가늘다(TailFurLogic.CoreWidth).</summary>
        public static BallCatMeshData TailMesh(BallCatLook look, Vector3 tailDirection, float grow, TailFurTuning fur)
        {
            grow = Mathf.Clamp01(grow);
            Vector3 tail = SafeTail(tailDirection);
            Vector3 up = TailCurlUp(tail);
            Vector3 side = Vector3.Cross(tail, up).normalized;
            float length = Mathf.Max(TailLength(look, grow), 1e-3f);
            float radius = Mathf.Max(look.tailRadius * TailThickness(grow), 1e-3f);
            float curl = Mathf.Max(look.tailCurl, 0f) * 1.6f * grow; // 끝에서 선 각(라디안). 짧을 때는 덜 말린다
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
                float ringRadius = radius * TailFurLogic.CoreWidth(fur, s); // 뿌리는 넓고 가운데는 굵고 끝은 가늘다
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
            data.vertices[tip] = center + direction * (lastRadius * TailTipReach);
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

        /// <summary>꼬리 사슬의 쉬는 자세: 마디 자리를 points에 채운다(뿌리를 원점으로 한 공 로컬, points[0]은 원점). 마디 수는 points.Length - 1이다.
        /// TailMesh의 등뼈와 같은 모양(꼬리 방향으로 뻗다 끝이 위로 말림)이고, 마디 사이 길이는 모두 TailLength(look, grow)를 마디 수로 나눈 값이다.</summary>
        public static void TailRestPoints(BallCatLook look, Vector3 tailDirection, float grow, Vector3[] points)
        {
            if (points == null || points.Length == 0) return;
            grow = Mathf.Clamp01(grow);
            Vector3 tail = SafeTail(tailDirection);
            Vector3 up = TailCurlUp(tail);
            int links = points.Length - 1;
            float curl = Mathf.Max(look.tailCurl, 0f) * 1.6f * grow;
            float step = links > 0 ? Mathf.Max(TailLength(look, grow), 1e-3f) / links : 0f;
            points[0] = Vector3.zero;
            for (int i = 1; i <= links; i++)
                points[i] = points[i - 1] + SpineDirection(tail, up, curl, (i - 0.5f) / links) * step;
        }

        /// <summary>꼬리 메시의 삼각형 번호. 정점 수와 차례는 TailMesh와 같아, 마디 자리가 바뀌어도 그대로 쓴다.</summary>
        public static int[] TailTriangles() => TailMesh(BallCatLook.Default, Vector3.back).triangles;

        /// <summary>마디 자리 points(뿌리를 원점으로 한 공 로컬, 뿌리 포함)를 따라 꼬리 대롱의 정점과 법선을 data에 다시 쓴다. data의 두 배열 길이는 TailVertexCount여야 한다.
        /// 마디 사이를 부드러운 곡선(Catmull-Rom)으로 이어 고리 TailSegments + 1개를 놓는다. 굵기는 TailMesh와 같다.</summary>
        public static void WriteTailAlong(BallCatLook look, Vector3 tailDirection, Vector3[] points, float grow, BallCatMeshData data) => WriteTailAlong(look, tailDirection, points, grow, TailFurTuning.Default, data);

        /// <summary>굵기 윤곽 값(fur)을 준 WriteTailAlong.</summary>
        public static void WriteTailAlong(BallCatLook look, Vector3 tailDirection, Vector3[] points, float grow, TailFurTuning fur, BallCatMeshData data)
        {
            Vector3 tail = SafeTail(tailDirection);
            Vector3 side = Vector3.Cross(tail, TailCurlUp(tail)).normalized;
            float radius = Mathf.Max(look.tailRadius * TailThickness(grow), 1e-3f);
            Vector3 center = Vector3.zero;
            Vector3 direction = tail;
            float lastRadius = radius;
            for (int k = 0; k <= TailSegments; k++)
            {
                float s = k / (float)TailSegments;
                SpineAlong(points, s, out center, out Vector3 tangent);
                if (tangent.sqrMagnitude > 1e-10f) direction = tangent.normalized;
                // 둘레의 기준 축을 앞 고리에서 이어받아 방향에 수직으로 다시 세운다. 꼬리가 휘어도 대롱이 꼬이지 않는다.
                Vector3 carried = side - direction * Vector3.Dot(side, direction);
                if (carried.sqrMagnitude < 1e-8f) Basis(direction, out carried, out _);
                side = carried.normalized;
                Vector3 v = Vector3.Cross(direction, side).normalized;
                float ringRadius = radius * TailFurLogic.CoreWidth(fur, s); // 뿌리는 넓고 가운데는 굵고 끝은 가늘다
                lastRadius = ringRadius;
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
            data.vertices[tip] = center + direction * (lastRadius * TailTipReach);
            data.normals[tip] = direction;
        }

        // 마디 자리를 잇는 곡선(Catmull-Rom)의 s(0~1) 자리와 그 자리의 접선. 두 끝 밖의 마디는 끝 마디를 건너 비춘 점으로 둔다.
        public static void SpineAlong(Vector3[] points, float s, out Vector3 position, out Vector3 tangent)
        {
            int links = points.Length - 1;
            if (links < 1)
            {
                position = points.Length > 0 ? points[0] : Vector3.zero;
                tangent = Vector3.zero;
                return;
            }
            float f = Mathf.Clamp01(s) * links;
            int i = Mathf.Min(Mathf.FloorToInt(f), links - 1);
            float t = f - i;
            Vector3 p1 = points[i], p2 = points[i + 1];
            Vector3 p0 = i > 0 ? points[i - 1] : p1 * 2f - p2;
            Vector3 p3 = i + 2 <= links ? points[i + 2] : p2 * 2f - p1;
            Vector3 a = p2 - p0;
            Vector3 b = p0 * 2f - p1 * 5f + p2 * 4f - p3;
            Vector3 c = p1 * 3f - p0 - p2 * 3f + p3;
            position = 0.5f * (p1 * 2f + a * t + b * (t * t) + c * (t * t * t));
            tangent = 0.5f * (a + b * (2f * t) + c * (3f * t * t));
        }

        // 등뼈의 s(0~1) 자리에서의 방향. 뿌리에서는 꼬리 방향이고 끝으로 갈수록 위로 선다.
        static Vector3 SpineDirection(Vector3 tail, Vector3 up, float curl, float s)
        {
            float angle = curl * s * s;
            return (tail * Mathf.Cos(angle) + up * Mathf.Sin(angle)).normalized;
        }

        public static Vector3 SafeTail(Vector3 tailDirection)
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
