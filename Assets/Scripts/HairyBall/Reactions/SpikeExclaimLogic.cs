// 느낌표를 '털을 더 빗어야 하는 곳'에 띄우는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 더 빗어야 하는 곳은 목표 판정(HairyBallGoal)이 모자라다고 보는 곳과 같다: 털이 뾰족하게 솟는 지점(지수가 0이 아닌 영점) 가운데 꼬리 자리 둘레 밖에 남은 것이다.
// NeedsComb이 그런 지점을 꼬리 자리에서 먼 것부터 MaxMarks개까지 고르고, Track이 프레임마다 느낌표 칸을 그 지점에 맞춰 따라가게 한다. 그리기는 SpikeExclaim이 한다.
// 느낌표가 놓일 화면 자리(MarkCenter)와 화면 배율(MarkScale)도 여기서 센다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    /// <summary>느낌표 한 칸. 솟는 지점 하나를 따라간다.</summary>
    public struct SpikeExclaimMark
    {
        public bool active;
        public Vector3 local;  // 따라가는 지점의 자리(공 로컬 단위 구 위)
        public float seenAt;   // 그 지점이 마지막으로 잡힌 때
        public float bornAt;   // 이 칸이 처음 나타난 때(튀어 오르는 것은 이때 한 번)
    }

    public static class SpikeExclaimLogic
    {
        /// <summary>한 번에 띄우는 느낌표의 가장 많은 수. 꼬리 자리에서 먼 지점부터 고른다. 너무 느슨 6, 너무 빡빡 1, 중간 3.</summary>
        public const int MaxMarks = 3;
        /// <summary>이 각도(도) 안의 지점은 같은 지점으로 본다. 끌려 조금씩 옮겨 가는 지점을 같은 느낌표가 따라가게 한다.</summary>
        public const float SameDegrees = 15f;
        /// <summary>지점이 잡히지 않아도 느낌표를 이만큼은 남긴다. 영점 찾기가 한두 프레임 지점을 놓쳐도 깜빡이지 않게 한다.</summary>
        public const float HoldSeconds = 0.3f;

        /// <summary>꼬리 자리 동그라미 속의 각반지름(도). 고리 속 지름 / 공 지름이 HoleDiameterPerBall이니 asin(0.208), 약 12.0도다.</summary>
        public static float HoleDegrees => Mathf.Asin(Mathf.Clamp01(SpikeRingLogic.HoleDiameterPerBall)) * Mathf.Rad2Deg;

        /// <summary>꼬리 방향에서 이 각도(도) 안의 지점은 다 빗은 것으로 보고 느낌표를 띄우지 않는다. 목표 판정의 반경 goalRadiusDegrees와 동그라미 속의 각반지름 가운데 큰 쪽이다.
        /// 판정이 닿았다고 보는 지점에도, 동그라미 속에 든 지점에도 뜨지 않는다.</summary>
        public static float InsideDegrees(float goalRadiusDegrees)
        {
            return Mathf.Max(goalRadiusDegrees, HoleDegrees);
        }

        /// <summary>더 빗어야 하는 곳을 spots에 채운다(먼저 비운다). 지수가 0이 아닌 영점 가운데 꼬리 방향 tail에서 insideDegrees보다 멀리 있는 것을, 먼 것부터 MaxMarks개까지다.
        /// 이미 고른 지점에서 SameDegrees 안에 붙은 지점은 하나로 센다. 정리가 끝났으면(cleared) 비어 있다.</summary>
        public static void NeedsComb(IReadOnlyList<Zero> zeros, Vector3 tail, float insideDegrees, bool cleared, List<Vector3> spots)
        {
            spots.Clear();
            if (cleared || zeros == null || tail.sqrMagnitude < 1e-12f) return;
            while (spots.Count < MaxMarks)
            {
                int best = -1;
                float bestAngle = insideDegrees;
                for (int i = 0; i < zeros.Count; i++)
                {
                    if (zeros[i].index == 0 || zeros[i].position.sqrMagnitude < 1e-12f) continue;
                    float angle = Vector3.Angle(zeros[i].position, tail);
                    if (angle <= bestAngle) continue;
                    if (IsNear(spots, zeros[i].position)) continue;
                    bestAngle = angle;
                    best = i;
                }
                if (best < 0) return;
                spots.Add(zeros[best].position.normalized);
            }
        }

        /// <summary>느낌표 칸 marks를 이번 프레임의 더 빗어야 하는 곳 spots에 맞춘다. 할당하지 않는다.
        /// 칸에서 SameDegrees 안의 지점은 그 칸이 따라가고(자리 갱신), 맞는 칸이 없는 지점은 빈 칸(없으면 이번에 잡히지 않은 가장 오래된 칸)에 새로 나타난다(bornAt = now).
        /// 지점이 HoldSeconds 넘게 잡히지 않은 칸은 꺼진다.</summary>
        public static void Track(SpikeExclaimMark[] marks, IReadOnlyList<Vector3> spots, float now)
        {
            if (marks == null) return;
            int spotCount = spots != null ? Mathf.Min(spots.Count, 30) : 0;
            int matchedSpots = 0, matchedMarks = 0;
            for (int s = 0; s < spotCount; s++)
            {
                int best = -1;
                float bestAngle = SameDegrees;
                for (int m = 0; m < marks.Length && m < 30; m++)
                {
                    if (!marks[m].active || (matchedMarks & (1 << m)) != 0) continue;
                    float angle = Vector3.Angle(marks[m].local, spots[s]);
                    if (angle > bestAngle) continue;
                    bestAngle = angle;
                    best = m;
                }
                if (best < 0) continue;
                marks[best].local = spots[s];
                marks[best].seenAt = now;
                matchedMarks |= 1 << best;
                matchedSpots |= 1 << s;
            }
            for (int s = 0; s < spotCount; s++)
            {
                if ((matchedSpots & (1 << s)) != 0) continue;
                int slot = -1;
                float oldest = float.MaxValue;
                for (int m = 0; m < marks.Length && m < 30; m++)
                {
                    if ((matchedMarks & (1 << m)) != 0) continue;
                    if (!marks[m].active)
                    {
                        slot = m;
                        break;
                    }
                    if (marks[m].seenAt >= oldest) continue;
                    oldest = marks[m].seenAt;
                    slot = m;
                }
                if (slot < 0) break;
                marks[slot].active = true;
                marks[slot].local = spots[s];
                marks[slot].seenAt = now;
                marks[slot].bornAt = now;
                matchedMarks |= 1 << slot;
            }
            for (int m = 0; m < marks.Length; m++)
                if (marks[m].active && now - marks[m].seenAt > HoldSeconds) marks[m].active = false;
        }

        /// <summary>칸을 모두 끈다. 정리가 끝났을 때 쓴다.</summary>
        public static void ClearAll(SpikeExclaimMark[] marks)
        {
            if (marks == null) return;
            for (int m = 0; m < marks.Length; m++) marks[m].active = false;
        }

        /// <summary>켜진 칸의 수.</summary>
        public static int ActiveCount(SpikeExclaimMark[] marks)
        {
            int count = 0;
            if (marks == null) return count;
            for (int m = 0; m < marks.Length; m++)
                if (marks[m].active) count++;
            return count;
        }

        /// <summary>공 로컬 자리 local의 지점이 카메라에서 보아 공 앞쪽인지. 뒤쪽이면 느낌표를 숨긴다. 동그라미와 같은 판정(SpikeRingLogic.Faces, 가장자리 여유 5도)이다.</summary>
        public static bool InFront(Vector3 local, Vector3 center, Quaternion rotation, float radius,
            Vector3 cameraPosition, Vector3 cameraForward, bool orthographic)
        {
            if (local.sqrMagnitude < 1e-12f) return false;
            Vector3 normal = rotation * local.normalized;
            return SpikeRingLogic.Faces(normal, center + normal * radius, cameraPosition, cameraForward, orthographic);
        }

        /// <summary>느낌표 가운데를 솟는 지점에서 공 밖 쪽으로 내보내는 거리 가운데 공 화면 지름에 비례하는 몫. 여기에 느낌표 높이의 절반을 더한다.</summary>
        public const float OutPerBall = 0.06f;
        /// <summary>지점이 공 가운데에서 공 화면 지름의 이 비율 안이면 밖 쪽이 정해지지 않은 것으로 보고 위쪽으로 내보낸다.</summary>
        public const float CenterPerBall = 0.05f;

        /// <summary>느낌표 가운데의 화면 자리. 솟는 지점의 화면 자리 spot에서, 공 가운데의 화면 자리 center에서 spot으로 가는 방향(공 밖 쪽)으로 공 화면 지름의 OutPerBall + 느낌표 화면 높이의 절반만큼 나간 곳이다. spot이 center에 붙어 있으면 위쪽으로 나간다.</summary>
        public static Vector2 MarkCenter(Vector2 spot, Vector2 center, float ballDiameter, float markHeight)
        {
            ballDiameter = Mathf.Max(0f, ballDiameter);
            Vector2 out2 = spot - center;
            float far = out2.magnitude;
            Vector2 dir = far <= Mathf.Max(1f, ballDiameter * CenterPerBall) ? Vector2.up : out2 / far;
            return spot + dir * (ballDiameter * OutPerBall + Mathf.Max(0f, markHeight) * 0.5f);
        }

        /// <summary>느낌표 한 칸이 화면 몇 픽셀인지. 화면의 픽셀 격자(가로 gridWidth칸)를 알면 그 한 칸(screenWidth / gridWidth, 반올림)에 맞추고, 모르면(0 이하) 빗 배율 combScale의 절반(올림)으로 한다. 1보다 작아지지 않는다.</summary>
        public static int MarkScale(int combScale, float screenWidth, float gridWidth)
        {
            if (gridWidth > 0f && screenWidth > 0f) return Mathf.Max(1, Mathf.RoundToInt(screenWidth / gridWidth));
            return Mathf.Max(1, (combScale + 1) / 2);
        }

        /// <summary>list에 at에서 SameDegrees 안의 지점이 있는지.</summary>
        public static bool IsNear(IReadOnlyList<Vector3> list, Vector3 at)
        {
            return IndexNear(list, at) >= 0;
        }

        /// <summary>list에서 at에 가장 가까우면서 SameDegrees 안인 지점의 차례. 없으면 -1.</summary>
        public static int IndexNear(IReadOnlyList<Vector3> list, Vector3 at)
        {
            if (list == null) return -1;
            int best = -1;
            float bestAngle = SameDegrees;
            for (int i = 0; i < list.Count; i++)
            {
                float angle = Vector3.Angle(list[i], at);
                if (angle > bestAngle) continue;
                bestAngle = angle;
                best = i;
            }
            if (best >= 0) return best;
            return -1;
        }
    }
}
