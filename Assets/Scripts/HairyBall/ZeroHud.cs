// 영점 찾기 결과와 꼬리 목표 진척을 화면 글로 보인다: "영점 N개, 지수 합 +S" 아래 "꼬리까지 P%".
// 샌드박스로 혼자 열어 정리가 끝나면 그 아래 "정리 끝"을 더한다.
// 글은 TextMeshPro(TMP_Text)이고 글꼴은 프로젝트 기본(Galmuri11)을 그대로 쓴다.
using TMPro;
using UnityEngine;

namespace BeforeJam.HairyBall
{
    public class ZeroHud : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] ZeroFinder finder;

        HairyBallGoal goal;

        public void Init(ZeroFinder finder)
        {
            Init(finder, null);
        }

        public void Init(ZeroFinder finder, HairyBallGoal goal)
        {
            if (this.finder != null) this.finder.Found -= Refresh;
            if (this.goal != null)
            {
                this.goal.ProgressChanged -= OnProgress;
                this.goal.Cleared -= Refresh;
            }
            this.finder = finder;
            this.goal = goal;
            if (finder != null) finder.Found += Refresh;
            if (goal != null)
            {
                goal.ProgressChanged += OnProgress;
                goal.Cleared += Refresh;
            }
            Refresh();
        }

        void OnDestroy()
        {
            if (finder != null) finder.Found -= Refresh;
            if (goal != null)
            {
                goal.ProgressChanged -= OnProgress;
                goal.Cleared -= Refresh;
            }
        }

        void OnProgress(float progress) => Refresh();

        public void Refresh()
        {
            if (label == null || finder == null) return;
            string text = Format(finder.ZeroCount, finder.IndexSum);
            if (goal != null) text += "\n" + FormatGoal(goal.Progress, goal.IsCleared);
            label.text = text;
        }

        public static string Format(int count, int indexSum)
        {
            string sumText = indexSum >= 0 ? "+" + indexSum : indexSum.ToString();
            return $"영점 {count}개, 지수 합 {sumText}";
        }

        /// <summary>"꼬리까지 P%", 정리가 끝났으면 그 아래 "정리 끝".</summary>
        public static string FormatGoal(float progress, bool cleared)
        {
            int percent = Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f);
            string text = $"꼬리까지 {percent}%";
            if (cleared) text += "\n정리 끝";
            return text;
        }
    }
}
