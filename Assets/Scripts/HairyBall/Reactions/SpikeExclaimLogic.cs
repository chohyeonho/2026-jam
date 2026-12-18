// 털이 뾰족하게 솟는 지점이 앞에서 '새로' 보이게 됐는지 가리는 셈. 씬도 카메라도 만지지 않는 순수 함수다.
// 전 프레임과 이번 프레임의 '앞에서 보이는 지점 목록'(공 로컬 단위 구 위 자리)을 받아, 전에는 곁에 없던 지점만 돌려준다.
// 공 로컬 자리로 견주니, 공을 돌려 뒤쪽 지점이 앞으로 오면 전 목록에는 없던 자리라 새것이 된다. 그리기는 SpikeExclaim이 한다.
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
