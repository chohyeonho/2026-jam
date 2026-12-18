// 문 체력의 셈(순수 함수). 지난 시간으로 타격 수와 남은 체력을 낸다.
// 장난감이 문을 정해진 간격마다 한 번씩 치고, 체력이 다하면 퍼즐에 진다. 상태는 갖지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class DoorHealthLogic
    {
        // 프레임 시간을 더해 온 값이 간격의 배수에 아주 조금 못 미칠 때도 그 타격을 세게 하는 여유(타격 수 단위).
        const float HitEpsilon = 1e-4f;

        /// <summary>지난 시간 elapsedSeconds 동안 문이 맞은 횟수. 간격마다 한 번이고, 간격이 0 이하이면 치지 않는다.</summary>
        public static int Hits(float elapsedSeconds, float intervalSeconds)
        {
            if (intervalSeconds <= 0f || elapsedSeconds <= 0f) return 0;
            return Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds / intervalSeconds + HitEpsilon));
        }

        /// <summary>남은 문 체력. 총 체력에서 타격 수 x 타격 크기를 뺀 값이고 0 아래로 내려가지 않는다. enabled가 false면 줄지 않는다.</summary>
        public static float Remaining(float total, float elapsedSeconds, float intervalSeconds, float damage, bool enabled)
        {
            float full = Mathf.Max(0f, total);
            if (!enabled || damage <= 0f) return full;
            return Mathf.Max(0f, full - Hits(elapsedSeconds, intervalSeconds) * damage);
        }

        /// <summary>남은 체력의 몫 0~1(막대 길이). 총 체력이 0 이하이면 0이다.</summary>
        public static float Fraction(float total, float remaining)
        {
            if (total <= 0f) return 0f;
            return Mathf.Clamp01(remaining / total);
        }

        /// <summary>문 체력이 다하는 때(초). 타격 수 올림(총 체력 / 타격 크기) x 간격이다. 줄지 않는 값이면 무한대.</summary>
        public static float SecondsToBreak(float total, float intervalSeconds, float damage)
        {
            if (total <= 0f) return 0f;
            if (intervalSeconds <= 0f || damage <= 0f) return float.PositiveInfinity;
            return Mathf.Ceil(total / damage - HitEpsilon) * intervalSeconds;
        }
    }
}
