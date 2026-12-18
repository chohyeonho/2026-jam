// 공간의 왜곡 정도(0~1)의 셈. 순수 함수만 둔다.
// 왜곡 정도는 진행도(HairyBallGoal.Achievement, 0~1: 털이 꼬리를 향해 정돈된 정도)의 함수다.
// 꼴: 처음과 끝(진행도 0~0.05, 0.95~1)은 안전 구역이라 정확히 0, 그 안쪽에 평평한 단이 하나씩, 가운데(진행도 0.5)가 둥근 언덕의 꼭대기다. 좌우가 대칭이다.
// 같은 꼴이 BackdropWarpLogic.LevelFor에 식으로 있다(왜곡 층이 없을 때 배경이 쓰는 옛 셈). 여기 숫자를 바꾸면 그쪽도 같이 본다.
// 털을 한 번도 건드리지 않았으면 0, 정리가 끝났으면 0이다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class WarpLevelLogic
    {
        /// <summary>안전 구역의 값(진행도 0~0.05, 0.95~1). 정확히 0이라 체력이 줄지 않고 배경도 휘지 않는다.</summary>
        public const float Safe = 0f;
        /// <summary>앞 안전 구역이 끝나는 진행도. 여기서 계단으로 단에 오른다.</summary>
        public const float SafeLow = 0.05f;
        /// <summary>뒤 안전 구역이 시작하는 진행도. 여기서 계단으로 0에 내려온다.</summary>
        public const float SafeHigh = 0.95f;
        /// <summary>평평한 단의 값(진행도 0.05~0.3, 0.7~0.95).</summary>
        public const float Shelf = 0.45f;
        /// <summary>언덕이 시작하는 진행도와 끝나는 진행도.</summary>
        public const float HillStart = 0.3f;
        public const float HillEnd = 0.7f;
        /// <summary>꼭대기 값(진행도 0.5).</summary>
        public const float Peak = 1f;
        // 계단은 아주 가까운 두 키로 만든다. 이 폭만큼만 비스듬하다.
        // 비스듬한 곳은 두 계단 모두 경계 바로 앞(0.049~0.05, 0.949~0.95)이다: 0.05부터 단이고 0.95부터 정확히 0이다.
        const float StepWidth = 0.001f;

        /// <summary>처음 곡선. 가로는 진행도 0~1, 세로는 왜곡 정도 0~1이다. 키마다 접선이 0이라 단은 평평하고 언덕은 둥글다.</summary>
        public static AnimationCurve DefaultCurve()
        {
            return new AnimationCurve(
                Key(0f, Safe),
                Key(SafeLow - StepWidth, Safe),
                Key(SafeLow, Shelf),
                Key(HillStart, Shelf),
                Key(0.5f, Peak),
                Key(HillEnd, Shelf),
                Key(SafeHigh - StepWidth, Shelf),
                Key(SafeHigh, Safe),
                Key(1f, Safe));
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
