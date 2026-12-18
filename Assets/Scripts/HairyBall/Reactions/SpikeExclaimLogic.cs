// 털이 뾰족하게 솟는 지점이 앞에서 '새로' 보이게 됐는지 가리는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 전 프레임과 이번 프레임의 '앞에서 보이는 지점 목록'(공 로컬 단위 구 위 자리)을 받아, 전에는 곁에 없던 지점만 돌려준다.
// 공 로컬 자리로 견주니, 공을 돌려 뒤쪽 지점이 앞으로 오면 전 목록에는 없던 자리라 새것이 된다. 그리기는 SpikeExclaim이 한다.
// 느낌표가 놓일 화면 자리(MarkCenter)와 화면 배율(MarkScale)도 여기서 센다.
using System.Collections.Generic;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class SpikeExclaimLogic
    {
        /// <summary>이 각도(도) 안의 지점은 같은 지점으로 본다. 끌려 조금씩 옮겨 가는 지점을 새것으로 세지 않게 한다.</summary>
        public const float SameDegrees = 15f;

        /// <summary>now 가운데 before의 어느 지점과도 SameDegrees 안에 있지 않은 지점을 fresh에 채운다(먼저 비운다). before가 null이면 빈 목록으로 본다.</summary>
        public static void NewlySeen(IReadOnlyList<Vector3> before, IReadOnlyList<Vector3> now, List<Vector3> fresh)
        {
            fresh.Clear();
            if (now == null) return;
            for (int i = 0; i < now.Count; i++)
            {
                if (now[i].sqrMagnitude < 1e-12f) continue;
                if (IsNear(before, now[i])) continue;
                // 한 프레임에 서로 붙은 두 지점이 함께 나타나면 하나로 센다.
                if (IsNear(fresh, now[i])) continue;
                fresh.Add(now[i]);
            }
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
            return best;
        }
    }
}
