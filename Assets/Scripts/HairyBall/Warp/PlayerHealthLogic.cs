// 시간 제한의 셈. 순수 함수만 둔다.
// 시간은 처음 공을 빗은 뒤부터 흐르고, 정리가 끝나면 멈춘다. 제한(초)을 넘지 않는다.
// 일그러짐(왜곡 정도)은 시간을 깎지 않는다: 셈에 들어오지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class PlayerHealthLogic
    {
        /// <summary>deltaSeconds 뒤의 흐른 시간(초). started는 처음 공을 빗었는지, cleared는 정리가 끝났는지. 빗기 전과 정리 끝 뒤에는 흐르지 않고, limitSeconds에서 멈춘다.</summary>
        public static float Elapse(float elapsed, float limitSeconds, float deltaSeconds, bool started, bool cleared)
        {
            float limit = Mathf.Max(0f, limitSeconds);
            float now = Mathf.Clamp(elapsed, 0f, limit);
            if (!started || cleared) return now;
            return Mathf.Min(limit, now + Mathf.Max(0f, deltaSeconds));
        }

        /// <summary>남은 시간(초). 0 아래로 내려가지 않는다.</summary>
        public static float Remaining(float limitSeconds, float elapsed)
        {
            float limit = Mathf.Max(0f, limitSeconds);
            return Mathf.Clamp(limit - elapsed, 0f, limit);
        }

        /// <summary>시간이 다해 실패인지. 정리가 끝났으면 실패가 아니다.</summary>
        public static bool IsOver(float limitSeconds, float elapsed, bool cleared)
        {
            return !cleared && Remaining(limitSeconds, elapsed) <= 0f;
        }

        /// <summary>남은 몫 0~1(total 가운데 left).</summary>
        public static float Fraction(float total, float left)
        {
            if (total <= 0f) return 0f;
            return Mathf.Clamp01(left / total);
        }
    }
}
