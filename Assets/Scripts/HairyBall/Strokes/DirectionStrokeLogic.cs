// 방향 획의 셈(순수 함수). 방향 획은 점 결 털 위에 띄엄띄엄 얹는 픽셀 획(굵기 두 칸쯤, 길이 다섯 칸에서 열세 칸쯤)으로, 올 하나하나와 털이 어디로 휘었는지를 읽히게 한다.
// 획마다 헝클어짐 m을 가진다. m = 1이면 빗지 않아 뒤섞인 획(더 짧고, 장 방향에서 제각각 돌아가 있고, 가운데서 한 번 꺾이고, 셋에 하나는 끝이 둘로 갈라지고, 끝이 들려 윤곽에서 두세 칸 나온다),
// m = 0이면 빗어 가지런한 획(장 방향으로 누워 털결을 따라 살짝 휘는 더 긴 획, 겉에 붙는다)이다. 사이 값은 각과 길이와 솟음을 부드럽게 섞는다.
// 처음의 장은 매끈한 맴돌이라 장만 따라 그리면 빗기 전에도 가지런해 보인다. 그래서 빗었는지를 획마다 따로 기억한다(Touch, TouchArc, Step).
// 획이 길지 않아(0.3 이하) 장은 마디마다가 아니라 뿌리와 가운데 마디에서 두 번만 읽는다(뒤섞인 획 m = 1은 뿌리에서 한 번). 사이 마디는 앞 방향을 그 자리 접평면에 눕혀 이어 가고,
// 가운데에서 읽은 장 쪽으로 뒤 절반을 빗은 만큼 꺾어, 빗은 획이 털결을 따라 살짝 휜다. 털이 뾰족하게 솟는 지점에 아주 가까운 마디에서 선을 끝낸다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class DirectionStrokeLogic
    {
        // 획의 뿌리 수. 뿌리 사이가 격자 여덟 칸쯤 떠서 획 하나하나가 따로 읽힌다.
        // 너무 느슨 120(획 사이가 비어 흐름이 끊긴다), 너무 빡빡 1000(획이 서로 붙어 잔 점으로 뭉개진다. 한때 이 값이었다), 중간 360.
        public const int DefaultCount = 360;
        // 줄기 마디 수와 가지 마디 수. 획 하나는 마디 TrunkNodes + BranchNodes개를 쓴다.
        public const int TrunkNodes = 6;
        public const int BranchNodes = 2;
        public const int NodesPerStroke = TrunkNodes + BranchNodes;
        // 가지가 갈라져 나오는 줄기 마디.
        public const int BranchNode = 3;
        // 장을 한 번 더 읽는 줄기 마디(획의 가운데). 이 마디 뒤의 방향을 그 자리의 장 쪽으로 꺾는다.
        public const int MidNode = (TrunkNodes - 1) / 2;
        // 뒤섞인 획의 길이(구 반지름 1 기준. 공 반지름이 가로 240칸 격자에서 45칸쯤이라 다섯 칸에서 아홉 칸쯤). 가지런한 획보다 짧다.
        // 너무 느슨 0.05~0.09(두세 칸이라 점으로 보인다. 한때 이 값이었다), 중간 0.12~0.2.
        public const float MessyLengthMin = 0.12f;
        public const float MessyLengthMax = 0.2f;
        // 가지런한 획의 길이(격자 아홉 칸에서 열세 칸쯤). 너무 느슨 0.08~0.14(뒤섞인 획과 구분이 안 되고 점으로 보인다. 한때 이 값이었다),
        // 너무 빡빡 0.45~0.6(장을 두 번만 읽는 획이 털결에서 벗어나고 정면에서 굵은 띠가 된다), 중간 0.2~0.3.
        public const float CombedLengthMin = 0.2f;
        public const float CombedLengthMax = 0.3f;
        // 뒤섞인 획이 장 방향에서 돌아가는 각의 끝(도, 양쪽으로).
        public const float MessyTurnDegrees = 110f;
        // 뒤섞인 획이 가운데서 꺾이는 각(도). 획마다 KinkMinDegrees에서 KinkDegrees 사이, 왼쪽이나 오른쪽이다.
        public const float KinkMinDegrees = 20f;
        public const float KinkDegrees = 40f;
        // 끝이 둘로 갈라지는 획의 몫(셋에 하나), 가지의 길이(격자 세 칸쯤), 가지가 줄기에서 벌어지는 각(도). 뒤섞인 획에만 있고 빗으면 사라진다.
        public const float BranchShare = 1f / 3f;
        public const float BranchLength = 0.07f;
        public const float BranchDegrees = 45f;
        // 획 전체를 겉에서 띄우는 높이. 누운 털 획의 높이 한도(0.05) 바로 위라 털 위에 오되 떠 보이지 않는다.
        // 너무 느슨 0.05(털 획과 깊이가 겹쳐 깜빡인다), 너무 빡빡 0.07(획이 공에서 떠 보인다), 중간 0.055.
        public const float SurfaceLift = 0.055f;
        // 끝이 그 위로 더 들리는 높이: 뒤섞인 획(윤곽에서 두세 칸 삐죽 나와 공의 윤곽이 삐죽삐죽하다. 너무 느슨 0.035는 가는 획과 함께 윤곽이 매끈한 원이 됐다)과
        // 가지런한 획(반 칸 안으로 내려앉아 빗은 자리의 윤곽은 매끈하다. 0~0.012).
        public const float MessyTipRise = 0.055f;
        public const float CombedTipRise = 0.006f;
        // 획의 굵기(격자 두 칸쯤)와 끝 굵기 / 뿌리 굵기. 끝도 한 칸을 넘어(0.7배면 한 칸 반쯤) 윤곽 밖에서 사라지지 않는다.
        // 굵기는 너무 느슨 0.027(한 칸 남짓이라 칸에 걸쳐 끊기고 점으로 보인다. 한때 이 값이었다), 너무 빡빡 0.055(빗은 자리가 굵은 띠가 된다), 중간 0.042.
        public const float Width = 0.042f;
        public const float TipWidthRatio = 0.7f;
        // 빗이 지난 획이 가지런해지는 데 걸리는 시간(초)과, 끝 조건이 찬 뒤 남은 획이 가지런해지는 데 걸리는 시간(초).
        public const float CombSeconds = 0.25f;
        public const float ClearSeconds = 0.6f;
        // 털이 뾰족하게 솟는 지점에서 이 각(도) 안에 든 마디에서 선을 끝낸다.
        public const float EndDegrees = 5f;
        // 빠르게 끌 때 앞 프레임의 빗 자리와 이번 자리 사이의 호를 나누는 간격(빗 반경에 대한 몫)과 나누는 수의 한도.
        public const float ArcStepShare = 0.5f;
        public const int MaxArcSteps = 24;
        // 두 자리가 이 각(라디안)보다 멀면 끌어 온 것이 아니라 건너뛴 것으로 보고 사이를 칠하지 않는다.
        public const float MaxArcRadians = 1.2f;

        /// <summary>단위 구 위에 고르게 놓인 count개의 자리(피보나치 격자).</summary>
        public static Vector3[] FibonacciPoints(int count)
        {
            count = Mathf.Max(1, count);
            var points = new Vector3[count];
            float goldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count;
                float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float phi = i * goldenAngle;
                points[i] = new Vector3(Mathf.Cos(phi) * ring, y, Mathf.Sin(phi) * ring).normalized;
            }
            return points;
        }

        /// <summary>획마다 고정된 0~1 값. salt가 다르면 다른 값이다.</summary>
        public static float Hash01(int stroke, int salt)
        {
            unchecked
            {
                uint x = (uint)stroke * 374761393u + (uint)salt * 668265263u + 2246822519u;
                x = (x ^ (x >> 15)) * 2246822519u;
                x = (x ^ (x >> 13)) * 3266489917u;
                x ^= x >> 16;
                return (x & 0xFFFFFFu) / 16777216f;
            }
        }

        /// <summary>헝클어짐 m인 획의 길이. m = 1이면 짧고 m = 0이면 길다.</summary>
        public static float Length(float m, int stroke)
        {
            float h = Hash01(stroke, 3);
            float messy = Mathf.Lerp(MessyLengthMin, MessyLengthMax, h);
            float combed = Mathf.Lerp(CombedLengthMin, CombedLengthMax, h);
            return Mathf.Lerp(combed, messy, Mathf.Clamp01(m));
        }

        /// <summary>헝클어짐 m인 획의 끝이 SurfaceLift 위로 더 들리는 높이.</summary>
        public static float TipRise(float m) => Mathf.Lerp(CombedTipRise, MessyTipRise, Mathf.Clamp01(m));

        /// <summary>획을 따라 u(뿌리 0 ~ 끝 1) 자리의 굵기의 절반.</summary>
        public static float HalfWidth(float u) => Width * 0.5f * Mathf.Lerp(1f, TipWidthRatio, Mathf.Clamp01(u));

        /// <summary>줄기 마디 k(0 ~ TrunkNodes - 1)가 뿌리 0에서 끝 1 사이 어디인지. 정점색 r에 넣어 셰이더가 뿌리는 어둡게, 끝은 밝게 그린다.</summary>
        public static float Along(int node) => Mathf.Clamp01(node / (float)(TrunkNodes - 1));

        /// <summary>획 하나의 마디를 nodes[offset .. offset + NodesPerStroke)에 쓴다. 앞의 TrunkNodes개는 줄기(끝난 뒤의 마디는 마지막 마디와 같다),
        /// 뒤의 BranchNodes개는 가지(없으면 두 마디가 같은 점)다. field는 단위 구 위 방향에서 장 벡터를 읽는 함수(뿌리에서 한 번, 빗은 데가 있는 획 m < 1은 가운데 마디에서 한 번 더 부른다), zeros는 털이 뾰족하게 솟는 지점 목록(없으면 null)이다.
        /// 실제로 나아간 줄기 마디 수를 돌려준다.</summary>
        public static int Build(int stroke, Vector3 root, float m, Func<Vector3, Vector3> field, IReadOnlyList<Zero> zeros, Vector3[] nodes, int offset)
        {
            Vector3 n = root.sqrMagnitude > 1e-12f ? root.normalized : Vector3.up;
            m = Mathf.Clamp01(m);
            float turn = (Hash01(stroke, 1) * 2f - 1f) * MessyTurnDegrees;
            float kink = (Hash01(stroke, 2) < 0.5f ? -1f : 1f) * Mathf.Lerp(KinkMinDegrees, KinkDegrees, Hash01(stroke, 5));
            float rise = TipRise(m);
            int segments = TrunkNodes - 1;
            float step = Length(m, stroke) / segments;

            // 뿌리 자리의 장 방향. 장이 없는 자리에서는 정해 둔 접선을 쓴다.
            Vector3 f = field != null ? Vector3.ProjectOnPlane(field(n), n) : Vector3.zero;
            Vector3 pos = n;
            Vector3 dir = f.sqrMagnitude > 1e-10f ? f.normalized : Fallback(n);
            nodes[offset] = n * (1f + SurfaceLift);
            int count = 1;
            Vector3 branchPos = n;
            Vector3 branchDir = dir;
            bool ended = false;
            for (int k = 1; k <= segments; k++)
            {
                if (ended)
                {
                    nodes[offset + k] = nodes[offset + k - 1];
                    continue;
                }
                // 앞 마디의 방향을 이 자리 접평면에 눕혀 이어 간다.
                Vector3 carried = Vector3.ProjectOnPlane(dir, pos);
                dir = carried.sqrMagnitude > 1e-10f ? carried.normalized : Fallback(pos);
                // 가운데 마디에서 장을 한 번 더 읽어 뒤 절반을 그쪽으로 꺾는다. 빗은 만큼(1 - m)만 따라가니 빗은 획은 털결을 따라 살짝 휘고, 뒤섞인 획은 그대로다.
                if (k == MidNode + 1 && m < 1f && field != null)
                {
                    Vector3 mid = Vector3.ProjectOnPlane(field(pos), pos);
                    if (mid.sqrMagnitude > 1e-10f)
                    {
                        Vector3 bent = Vector3.ProjectOnPlane(Vector3.Slerp(dir, mid.normalized, 1f - m), pos);
                        if (bent.sqrMagnitude > 1e-10f) dir = bent.normalized;
                    }
                }
                // 헝클어진 만큼 장 방향에서 돌린다. 가운데 마디부터는 꺾임을 더한다.
                float angle = (turn + (k > segments / 2 ? kink : 0f)) * m;
                Vector3 d = Mathf.Abs(angle) > 1e-4f ? Quaternion.AngleAxis(angle, pos) * dir : dir;
                Vector3 next = pos + d * step;
                pos = next.sqrMagnitude > 1e-12f ? next.normalized : pos;
                float u = k / (float)segments;
                nodes[offset + k] = pos * (1f + SurfaceLift + rise * u);
                count = k + 1;
                if (k == BranchNode)
                {
                    branchPos = pos;
                    branchDir = d;
                }
                if (NearZero(pos, zeros)) ended = true;
            }

            // 가지: BranchShare 몫의 획에만, 헝클어진 만큼만 길다. 가지런한 획에는 없다.
            int b = offset + TrunkNodes;
            Vector3 last = nodes[offset + count - 1];
            if (m > 1e-3f && count > BranchNode && Hash01(stroke, 4) < BranchShare)
            {
                float side = Hash01(stroke, 6) < 0.5f ? -1f : 1f;
                Vector3 bd = Vector3.ProjectOnPlane(Quaternion.AngleAxis(BranchDegrees * side, branchPos) * branchDir, branchPos);
                bd = bd.sqrMagnitude > 1e-10f ? bd.normalized : Fallback(branchPos);
                Vector3 start = nodes[offset + BranchNode];
                Vector3 end = branchPos + bd * (BranchLength * m);
                end = end.sqrMagnitude > 1e-12f ? end.normalized : branchPos;
                nodes[b] = start;
                nodes[b + 1] = end * (start.magnitude + rise * 0.3f);
            }
            else
            {
                nodes[b] = last;
                nodes[b + 1] = last;
            }
            return count;
        }

        /// <summary>빗이 point(단위 구 위) 둘레 radius(라디안) 안을 지났다: 그 안에 뿌리가 든 획을 빗은 것으로 적는다. 새로 적은 획 수를 돌려준다.</summary>
        public static int Touch(Vector3[] roots, bool[] combed, Vector3 point, float radius)
        {
            if (roots == null || combed == null || point.sqrMagnitude < 1e-12f) return 0;
            Vector3 p = point.normalized;
            float cos = Mathf.Cos(Mathf.Clamp(radius, 0f, Mathf.PI));
            int touched = 0;
            for (int i = 0; i < roots.Length; i++)
            {
                if (combed[i] || Vector3.Dot(roots[i], p) < cos) continue;
                combed[i] = true;
                touched++;
            }
            return touched;
        }

        /// <summary>빗이 from에서 to로(둘 다 단위 구 위) 끌려 왔다: 그 사이 호를 빗 반경의 ArcStepShare 간격으로 나눈 자리마다 Touch를 해, 빠르게 끌어도 사이 획을 건너뛰지 않는다.
        /// 두 자리가 MaxArcRadians보다 멀면 to만 칠한다. 새로 적은 획 수를 돌려준다.</summary>
        public static int TouchArc(Vector3[] roots, bool[] combed, Vector3 from, Vector3 to, float radius)
        {
            if (to.sqrMagnitude < 1e-12f) return 0;
            if (from.sqrMagnitude < 1e-12f) return Touch(roots, combed, to, radius);
            Vector3 a = from.normalized;
            Vector3 b = to.normalized;
            float angle = Vector3.Angle(a, b) * Mathf.Deg2Rad;
            if (angle > MaxArcRadians) return Touch(roots, combed, b, radius);
            float spacing = Mathf.Max(radius * ArcStepShare, 1e-3f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(angle / spacing), 1, MaxArcSteps);
            int touched = 0;
            for (int i = 0; i <= steps; i++)
                touched += Touch(roots, combed, Vector3.Slerp(a, b, i / (float)steps), radius);
            return touched;
        }

        /// <summary>시간 dt만큼 헝클어짐을 내린다. 빗은 획은 CombSeconds에, 끝 조건이 찼으면(cleared) 남은 획도 ClearSeconds에 걸쳐 0이 된다. 바뀐 획이 있으면 true.</summary>
        public static bool Step(float[] mess, bool[] combed, bool cleared, float dt)
        {
            if (mess == null || combed == null || dt <= 0f) return false;
            float fast = dt / CombSeconds;
            float slow = dt / ClearSeconds;
            bool changed = false;
            for (int i = 0; i < mess.Length; i++)
            {
                if (mess[i] <= 0f) continue;
                float rate = combed[i] ? fast : cleared ? slow : 0f;
                if (rate <= 0f) continue;
                mess[i] = Mathf.MoveTowards(mess[i], 0f, rate);
                changed = true;
            }
            return changed;
        }

        // 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점)에서 EndDegrees 안인지.
        static bool NearZero(Vector3 pos, IReadOnlyList<Zero> zeros)
        {
            if (zeros == null) return false;
            for (int j = 0; j < zeros.Count; j++)
            {
                if (zeros[j].index == 0) continue;
                if (Vector3.Angle(pos, zeros[j].position) < EndDegrees) return true;
            }
            return false;
        }

        // 장이 없는 자리에서 쓰는 접선.
        static Vector3 Fallback(Vector3 n)
        {
            return Vector3.Cross(n, Mathf.Abs(n.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
        }
    }
}
