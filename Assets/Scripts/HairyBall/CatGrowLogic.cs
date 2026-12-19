// 고양이가 진행률을 따라 화면에서 커지는 배율의 셈. 순수 함수라 EditMode 시험으로 확인한다(Assets/Editor/Tests/CatGrowLogicTests.cs).
// 커지는 길: 고양이는 그대로 두고 카메라(OrbitCamera)가 공에 다가간다. 거리를 배율로 나누면 공의 화면 지름이 배율만큼 커진다.
// 배경 판(BallBackdrop)은 카메라 앞에 화면을 덮게 놓여 있어 다가가도 그대로이고, 화면 글과 체력 막대는 캔버스라 그대로다.
// 빗 그림(CombCursor)은 공의 화면 지름을 이 배율로 나눈 값으로 크기를 정해 커지지 않는다. 빗이 미는 범위(HairyBallBrush)는 공 겉의 각도라 몸 기준으로 그대로다.
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public static class CatGrowLogic
    {
        /// <summary>보이는 진행률 progress(0~1)에서의 화면 배율. 0에서 1배, 1에서 fullScale배. 1 + (fullScale - 1) * progress^steepness라 처음에는 거의 그대로다가 끝에서 가파르다. 꺼져 있으면 언제나 1배.</summary>
        public static float Scale(float progress, bool enabled, float fullScale, float steepness)
        {
            if (!enabled || float.IsNaN(progress)) return 1f;
            float p = Mathf.Clamp01(progress);
            float full = Mathf.Max(1f, fullScale);
            return 1f + (full - 1f) * Mathf.Pow(p, Mathf.Max(1f, steepness));
        }

        /// <summary>화면에서 scale배로 보이게 하는 카메라 거리. 카메라에 정해 둔 거리 distance를 배율로 나눈다.</summary>
        public static float Distance(float distance, float scale) => distance / Mathf.Max(scale, 1e-4f);

        /// <summary>목표 판정 goal의 지금 배율. 목표나 값 에셋이 없으면 1배.</summary>
        public static float Of(HairyBallGoal goal)
        {
            if (goal == null) return 1f;
            HairyBallSettings settings = goal.Settings;
            if (settings == null) return 1f;
            return Scale(goal.Achievement, settings.catGrowEnabled, settings.catGrowFullScale, settings.catGrowSteepness);
        }

        /// <summary>빗 brush가 붙은 공의 지금 배율. 목표 판정이 같은 오브젝트에 없으면 1배.</summary>
        public static float Of(HairyBallBrush brush) => brush != null ? Of(brush.GetComponent<HairyBallGoal>()) : 1f;
    }
}
