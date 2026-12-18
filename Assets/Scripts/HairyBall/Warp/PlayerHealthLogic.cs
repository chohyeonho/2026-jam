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

        /// <summary>남은 시간을 알릴 때인지: 처음 빗은 뒤이고 정리가 끝나지 않았고, 남은 시간이 0보다 크고 warnSeconds 이하일 때.</summary>
        public static bool IsWarning(float remaining, float warnSeconds, bool started, bool cleared)
        {
            return started && !cleared && warnSeconds > 0f && remaining > 0f && remaining <= warnSeconds;
        }

        /// <summary>알리는 동안 깜빡임의 자리 0~1. 알리기 시작한 순간이 0이고, 한 바퀴가 깜빡임 한 번이다.
        /// 남은 시간이 fastSeconds 이하면 fastHz로, 아니면 hz로 돈다. 빠른 쪽은 fastSeconds가 남은 순간부터 다시 센다.</summary>
        public static float WarnPhase(float remaining, float warnSeconds, float hz, float fastSeconds, float fastHz)
        {
            float slowFor = Mathf.Max(0f, warnSeconds - Mathf.Max(fastSeconds, remaining));
            float fastFor = Mathf.Max(0f, Mathf.Min(fastSeconds, warnSeconds) - remaining);
            float cycles = slowFor * Mathf.Max(0f, hz) + fastFor * Mathf.Max(0f, fastHz);
            return cycles - Mathf.Floor(cycles);
        }

        /// <summary>'TIME' 막대 채움의 색 단계: 0 초록, 1 노랑(fraction이 yellowBelow 아래), 2 빨강(redBelow 아래).</summary>
        public static int BarTier(float fraction, float yellowBelow, float redBelow)
        {
            if (fraction < redBelow) return 2;
            if (fraction < yellowBelow) return 1;
            return 0;
        }

        /// <summary>숫자 칸에 쓰는 남은 초(정수). 올려서 센다: 60초가 남으면 60, 0.2초가 남으면 1, 다 되면 0.</summary>
        public static int SecondsShown(float remaining)
        {
            return Mathf.Max(0, Mathf.CeilToInt(remaining - 1e-4f));
        }

        /// <summary>남은 몫 fraction을 채움 그림의 Image.fillAmount로 바꾼다. 그림의 홈은 가로 grooveLeft~grooveRight(그림 너비의 몫)에 있다.</summary>
        public static float FillAmount(float fraction, float grooveLeft, float grooveRight)
        {
            float f = Mathf.Clamp01(fraction);
            if (f <= 0f) return 0f;
            return Mathf.Lerp(grooveLeft, grooveRight, f);
        }

        /// <summary>남은 몫 0~1(total 가운데 left).</summary>
        public static float Fraction(float total, float left)
        {
            if (total <= 0f) return 0f;
            return Mathf.Clamp01(left / total);
        }
    }
}
