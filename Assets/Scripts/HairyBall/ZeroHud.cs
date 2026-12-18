// 영점 찾기 결과와 달성도를 화면 글로 보인다: "영점 N개, 지수 합 +S" 아래 "꼬리 P%"(HairyBallGoal.Achievement, 꼬리 길이와 같은 값).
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
        // 수학 값과 확인용 줄(영점 수, 지수 합)을 보일지. 값 에셋의 showMathHud를 받는다. 기본은 끔이다.
        bool showMathHud;

        // 조작 안내 줄(씬의 ControlsLabel)은 공과 겹치지 않게 화면 왼쪽 아래 구석에 둔다.
        // 기준 해상도 1920x1080에서 왼쪽과 아래 여백 24픽셀이다.
        const string ControlsLabelName = "ControlsLabel";
        static readonly Vector2 ControlsMargin = new Vector2(24f, 24f);
        static readonly Vector2 ControlsSize = new Vector2(1200f, 40f);

        void Awake()
        {
            PlaceControlsLabel();
        }

        void PlaceControlsLabel()
        {
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text == label || text.name != ControlsLabelName) continue;
                RectTransform rect = text.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.zero;
                rect.sizeDelta = ControlsSize;
                rect.anchoredPosition = ControlsMargin;
                text.alignment = TextAlignmentOptions.BottomLeft;
            }
        }

        public void Init(ZeroFinder finder)
        {
            Init(finder, null);
        }

        public void Init(ZeroFinder finder, HairyBallGoal goal)
        {
            Init(finder, goal, false);
        }

        public void Init(ZeroFinder finder, HairyBallGoal goal, bool showMathHud)
        {
            this.showMathHud = showMathHud;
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
            label.text = Compose(showMathHud, finder.ZeroCount, finder.IndexSum, goal != null,
                goal != null ? goal.Achievement : 0f, goal != null && goal.IsCleared);
        }

        /// <summary>
        /// 화면 글 전체. 수학 값 줄("영점 N개, 지수 합 +S")은 showMath일 때만 맨 위에 넣고,
        /// 플레이어용 달성도 줄(FormatGoal)은 목표가 있으면 늘 넣는다.
        /// </summary>
        public static string Compose(bool showMath, int count, int indexSum, bool hasGoal, float progress, bool cleared)
        {
            string text = showMath ? Format(count, indexSum) : "";
            if (hasGoal)
            {
                if (text.Length > 0) text += "\n";
                text += FormatGoal(progress, cleared);
            }
            return text;
        }

        public static string Format(int count, int indexSum)
        {
            string sumText = indexSum >= 0 ? "+" + indexSum : indexSum.ToString();
            return $"영점 {count}개, 지수 합 {sumText}";
        }

        /// <summary>"꼬리 P%"(달성도, 모을수록 0에서 100으로 오른다), 정리가 끝났으면 그 아래 "정리 끝".</summary>
        public static string FormatGoal(float achievement, bool cleared)
        {
            int percent = Mathf.RoundToInt(HairyBallGoal.AchievementOf(achievement, cleared) * 100f);
            string text = $"꼬리 {percent}%";
            if (cleared) text += "\n정리 끝";
            return text;
        }
    }
}
