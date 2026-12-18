// 플레이어 체력의 셈. 순수 함수만 둔다.
// 체력은 매 프레임 '왜곡 정도 x 최대 빠르기 x 지난 시간'만큼 줄고, 0 아래로 내려가지 않는다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class PlayerHealthLogic
    {
        /// <summary>deltaSeconds 뒤의 체력. warpLevel은 왜곡 정도 0~1, maxPerSecond는 왜곡 정도가 1일 때 초당 줄어드는 양이다.</summary>
        public static float Drain(float health, float warpLevel, float maxPerSecond, float deltaSeconds)
        {
            float lost = Mathf.Clamp01(warpLevel) * Mathf.Max(0f, maxPerSecond) * Mathf.Max(0f, deltaSeconds);
            return Mathf.Max(0f, health - lost);
        }

        /// <summary>남은 체력의 몫 0~1.</summary>
        public static float Fraction(float total, float health)
        {
            if (total <= 0f) return 0f;
            return Mathf.Clamp01(health / total);
        }
    }
}
