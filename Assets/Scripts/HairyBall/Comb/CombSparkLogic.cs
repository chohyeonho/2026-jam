// 빗질 효과(빗 앞 모서리의 작은 스파크)를 낼지 말지와 간격을 세는 순수 함수. 그리는 일은 CombSpark가 한다.
// 길이의 단위는 최종 픽셀 칸(가로 240칸짜리 화면의 한 칸)이다.
using UnityEngine;

namespace BeforeJam.HairyBall.Comb
{
    /// <summary>빗이 털을 밀며 간 거리와 끄는 방향.</summary>
    public struct CombSparkState
    {
        /// <summary>마지막 스파크 뒤로 털을 밀며 간 거리(칸).</summary>
        public float traveled;
        /// <summary>앞 프레임의 빗 자리를 알고 있는지.</summary>
        public bool hasLast;
        /// <summary>앞 프레임의 빗 자리(칸).</summary>
        public Vector2 last;
        /// <summary>빗을 끄는 방향(화면, 길이 1). 아직 움직이지 않았으면 0.</summary>
        public Vector2 direction;
    }

    public static class CombSparkLogic
    {
        /// <summary>효과 그림(hit-spark)에서 십자 빛의 굵고 밝은 속이 차지하는 폭(원본 픽셀). combSparkCells는 이 폭이 화면에서 몇 칸이 되는지다. 가는 빛줄기는 칸 평균에 묻혀 거의 안 보이므로 속의 폭으로 맞춘다(십자 전체 40픽셀로 맞추면 화면에 두세 칸만 남았다).</summary>
        public const float FlarePixels = 20f;
        /// <summary>효과 그림에서 십자 빛의 한가운데가 그림의 원점(피벗)에서 떨어진 거리(원본 픽셀, x 오른쪽 y 위). 원점은 부스러기가 떨어지는 바닥 쪽이라 빛은 그 위에 있다. 2026-12-19 그림에서 쟀다.</summary>
        public static readonly Vector2 FlareOffsetPixels = new Vector2(3f, 20f);
        /// <summary>빗 그림의 앞 모서리(빗살 끝)에서 끄는 쪽 앞으로 스파크 가운데를 더 내미는 거리(칸).</summary>
        public const float EdgeGapCells = 3f;

        /// <summary>빗이 닿은 자리(빗살 한가운데)에서 스파크 가운데까지의 거리(칸): 빗살 끝까지의 거리 combEdgeCells에 EdgeGapCells를 더한다. 빗 그림에 가려지지 않게 한다.</summary>
        public static float Lead(float combEdgeCells) => Mathf.Max(combEdgeCells, 0f) + EdgeGapCells;

        /// <summary>
        /// 한 프레임을 센다. 이번 프레임에 스파크 하나를 내야 하면 true.
        /// enabled가 꺼졌거나 cleared(정리가 끝남)면 내지 않고 거리를 잊는다. combing(빗는 중)이 아니면 거리를 잊는다.
        /// furMoved(이번 프레임에 털이 실제로 밀림)일 때만 간 거리가 쌓이고, everyCells를 채우면 하나를 낸다.
        /// 한 프레임에 아무리 멀리 가도 하나만 내고, active(지금 떠 있는 수)가 max 이상이면 건너뛴다.
        /// </summary>
        public static bool Step(ref CombSparkState state, bool enabled, bool cleared, bool combing, bool furMoved,
            Vector2 at, float everyCells, int max, int active)
        {
            if (!enabled || cleared || !combing)
            {
                state.traveled = 0f;
                state.hasLast = false;
                return false;
            }
            if (!state.hasLast)
            {
                state.hasLast = true;
                state.last = at;
                return false;
            }
            Vector2 move = at - state.last;
            state.last = at;
            if (!furMoved) return false;
            float distance = move.magnitude;
            if (distance > 1e-4f) state.direction = move / distance;
            state.traveled += distance;
            if (state.traveled < Mathf.Max(everyCells, 1e-3f)) return false;
            // 간격을 채웠다. 낸 것이든 건너뛴 것이든 거리는 처음부터 다시 센다.
            state.traveled = 0f;
            return active < max && state.direction.sqrMagnitude > 0f;
        }

        /// <summary>스파크 가운데가 놓일 자리(칸): 빗이 닿은 자리에서 끄는 쪽으로 leadCells 앞.</summary>
        public static Vector2 Front(Vector2 at, Vector2 direction, float leadCells) => at + direction * leadCells;

        /// <summary>효과의 긴 빛줄기(그림에서 오른쪽)를 끄는 쪽으로 돌리는 각도(도, 반시계가 +).</summary>
        public static float AngleDegrees(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        /// <summary>십자 빛의 폭이 sparkCells칸이 되게 하는 스프라이트 배율. cellWorld는 스파크가 놓인 깊이에서 한 칸의 월드 길이, pixelsPerUnit은 효과 그림의 값이다.</summary>
        public static float Scale(float sparkCells, float cellWorld, float pixelsPerUnit)
            => sparkCells * cellWorld * Mathf.Max(pixelsPerUnit, 1e-4f) / FlarePixels;
    }
}
