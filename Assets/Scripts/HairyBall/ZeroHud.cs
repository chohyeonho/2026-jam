// 달성도를 화면 글로 보인다: "꼬리 P%"(HairyBallGoal.Achievement, 꼬리 길이와 같은 값).
// 샌드박스로 혼자 열어 정리가 끝나면 그 아래 "정리 끝"을 더한다. 화면 글은 이 줄과 조작 안내 줄뿐이다.
// 글은 TextMeshPro(TMP_Text)이고 글꼴은 프로젝트 기본(Galmuri11)을 그대로 쓴다.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    public class ZeroHud : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] ZeroFinder finder;

        HairyBallGoal goal;

        // 조작 안내 줄(씬의 ControlsLabel)은 공과 겹치지 않게 화면 왼쪽 아래 구석에 둔다.
        // 기준 해상도 1920x1080에서 왼쪽과 아래 여백 24픽셀이다.
        const string ControlsLabelName = "ControlsLabel";
        static readonly Vector2 ControlsMargin = new Vector2(24f, 24f);
        static readonly Vector2 ControlsSize = new Vector2(1200f, 40f);
        // 조작 안내 줄 뒤에 까는 반투명 띠. 글꼴이 비트맵이라 글자 테두리가 먹지 않아, 밝은 배경 위에서도 읽히게 띠로 받친다.
        static readonly Color BackingColor = new Color(0f, 0f, 0f, 0.6f);
        static readonly Vector2 BackingPadding = new Vector2(12f, 6f);

        TMP_Text controls;
        RectTransform backing;

        void Awake()
        {
            // 씬에 저장된 글이 무엇이든 Init 전에는 빈 글이다. Init이 불리지 않아도 저장된 글이 화면에 남지 않는다.
            if (label != null) label.text = "";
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
                controls = text;
                MakeBacking(text);
            }
        }

        void MakeBacking(TMP_Text text)
        {
            var go = new GameObject("ControlsBacking", typeof(RectTransform), typeof(Image));
            backing = (RectTransform)go.transform;
            backing.SetParent(text.rectTransform.parent, false);
            backing.SetSiblingIndex(text.rectTransform.GetSiblingIndex());
            backing.anchorMin = Vector2.zero;
            backing.anchorMax = Vector2.zero;
            backing.pivot = Vector2.zero;
            backing.anchoredPosition = ControlsMargin - BackingPadding;
            var image = go.GetComponent<Image>();
            image.color = BackingColor;
            image.raycastTarget = false;
            FitBacking();
        }

        // 꼬리 당기기 단계에서 안내 글이 바뀌므로(TailPullLayer) 띠 크기를 글에 맞춰 따라간다.
        void LateUpdate()
        {
            FitBacking();
        }

        void FitBacking()
        {
            if (controls == null || backing == null) return;
            bool shown = controls.isActiveAndEnabled && controls.text.Length > 0;
            if (backing.gameObject.activeSelf != shown) backing.gameObject.SetActive(shown);
            if (!shown) return;
            Vector2 size = new Vector2(Mathf.Min(controls.preferredWidth, ControlsSize.x), Mathf.Min(controls.preferredHeight, ControlsSize.y));
            backing.sizeDelta = size + BackingPadding * 2f;
        }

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
            if (label == null) return;
            label.text = Compose(goal != null, goal != null ? goal.Achievement : 0f, goal != null && goal.IsCleared);
        }

        /// <summary>화면 글 전체. 목표가 있으면 달성도 줄(FormatGoal)이고, 없으면 빈 글이다. 다른 줄은 없다.</summary>
        public static string Compose(bool hasGoal, float progress, bool cleared)
        {
            return hasGoal ? FormatGoal(progress, cleared) : "";
        }

        /// <summary>"꼬리 P%"(달성도, 모을수록 0에서 100으로 오른다), 정리가 끝났으면 그 아래 "정리 끝".</summary>
        public static string FormatGoal(float achievement, bool cleared)
        {
            // 숫자는 정리 끝 판정이 쓰는 것과 같은 함수의 값이다: 이 숫자가 100이 되는 때가 정리 끝이다.
            int percent = HairyBallGoal.ShownPercent(HairyBallGoal.AchievementOf(achievement, cleared));
            string text = $"꼬리 {percent}%";
            if (cleared) text += "\n정리 끝";
            return text;
        }
    }
}
