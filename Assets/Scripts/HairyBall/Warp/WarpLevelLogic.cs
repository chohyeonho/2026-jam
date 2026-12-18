// 공간의 왜곡 정도(0~1)의 셈. 순수 함수만 둔다.
// 왜곡 정도는 진행도(HairyBallGoal.Achievement, 0~1: 털이 꼬리를 향해 정돈된 정도)의 함수다.
// 꼴: 처음과 끝은 낮은 바닥, 그 안쪽에 평평한 단이 하나씩, 가운데(진행도 0.5)가 둥근 언덕의 꼭대기다. 좌우가 거의 대칭이다.
// 털을 한 번도 건드리지 않았으면 0, 정리가 끝났으면 0이다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class WarpLevelLogic
    {
        /// <summary>바닥 값(진행도 0~0.18, 0.77~1).</summary>
        public const float Floor = 0.1f;
        /// <summary>평평한 단의 값(진행도 0.18~0.28, 0.66~0.77).</summary>
        public const float Shelf = 0.45f;
        /// <summary>꼭대기 값(진행도 0.5).</summary>
        public const float Peak = 1f;
        // 계단은 아주 가까운 두 키로 만든다. 이 폭만큼만 비스듬하다.
        const float StepWidth = 0.001f;

        /// <summary>처음 곡선. 가로는 진행도 0~1, 세로는 왜곡 정도 0~1이다. 키마다 접선이 0이라 단은 평평하고 언덕은 둥글다.</summary>
        public static AnimationCurve DefaultCurve()
        {
            return new AnimationCurve(
                Key(0f, Floor),
                Key(0.18f - StepWidth, Floor),
                Key(0.18f, Shelf),
                Key(0.28f, Shelf),
                Key(0.5f, Peak),
                Key(0.66f, Shelf),
                Key(0.77f, Shelf),
                Key(0.77f + StepWidth, Floor),
                Key(1f, Floor));
        }

        static Keyframe Key(float time, float value) => new Keyframe(time, value, 0f, 0f);

        /// <summary>곡선이 비었으면(null이거나 키 0개) true. 그때는 처음 곡선을 쓴다.</summary>
        public static bool IsEmpty(AnimationCurve curve) => curve == null || curve.length == 0;

        /// <summary>진행도에서 곡선 값을 읽는다(0~1로 자른다). 곡선이 비었으면 처음 곡선에서 읽는다.</summary>
        public static float Evaluate(AnimationCurve curve, float progress)
        {
            if (IsEmpty(curve)) curve = DefaultCurve();
            return Mathf.Clamp01(curve.Evaluate(Mathf.Clamp01(progress)));
        }

        /// <summary>지금의 왜곡 정도(부드럽게 하기 전). 꺼 두었거나, 털을 아직 건드리지 않았거나, 정리가 끝났으면 0이다.</summary>
        public static float Raw(AnimationCurve curve, float progress, bool touched, bool cleared, bool enabled)
        {
            if (!enabled || !touched || cleared) return 0f;
            return Evaluate(curve, progress);
        }

        /// <summary>current를 target 쪽으로 followSeconds쯤 걸려 따라가게 한 값. followSeconds가 0 이하면 바로 target이다.</summary>
        public static float Follow(float current, float target, float followSeconds, float deltaSeconds)
        {
            if (followSeconds <= 1e-5f) return target;
            if (deltaSeconds <= 0f) return current;
            return Mathf.Lerp(target, current, Mathf.Exp(-deltaSeconds / followSeconds));
        }
    }
}
