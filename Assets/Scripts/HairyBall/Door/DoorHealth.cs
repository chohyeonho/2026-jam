// 문 체력 층. 퍼즐 동안 장난감이 문을 정해진 간격마다 쳐서 문 체력이 줄고, 다하면 퍼즐에 진다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 체력이 0이 된 순간 PuzzleFlow.Finish(false)를 한 번만 부른다.
// 씬을 혼자 열었으면(샌드박스) 0에서 멈추기만 한다. 이미 정리가 끝났으면(HairyBallGoal.IsCleared) 더 줄지 않고 실패도 부르지 않는다.
// 상태는 모두 이 컴포넌트의 칸에 둔다(static 없음). 씬이 다시 열리면 새로 만들어져 체력이 가득 찬다.
// 화면 오른쪽 위에 '문' 글자와 막대 하나를 그린다. 막대는 화면 글(ZeroHud)의 캔버스에 실행 때 만든다.
using BeforeJam.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    public class DoorHealth : MonoBehaviour
    {
        // 막대의 자리와 크기. 기준 해상도 1920x1080에서의 픽셀이다.
        static readonly Vector2 BarMargin = new Vector2(24f, 24f);
        static readonly Vector2 BarSize = new Vector2(420f, 40f);
        const float LabelWidth = 64f;
        const float BarInset = 6f;
        const float FillInset = 4f;
        const string BarName = "DoorHealthBar";
        const string LabelText = "문";
        static readonly Color BackColor = new Color32(0x30, 0x1F, 0x32, 0xFF);
        static readonly Color FillColor = new Color32(0xFF, 0xBC, 0x72, 0xFF);

        HairyBallSettings settings;
        HairyBallGoal goal;
        float elapsed;
        bool failed;
        GameObject bar;
        RectTransform fill;

        /// <summary>문이 맞기 시작한 뒤 지난 시간(초). 정리가 끝났거나 체력이 다하면 멈춘다.</summary>
        public float Elapsed => elapsed;
        /// <summary>남은 문 체력.</summary>
        public float Remaining => settings == null ? 0f : DoorHealthLogic.Remaining(settings.doorHealthTotal, elapsed, settings.doorHitInterval, settings.doorHitDamage, settings.doorHealthEnabled);
        /// <summary>남은 체력의 몫 0~1.</summary>
        public float Fraction => settings == null ? 0f : DoorHealthLogic.Fraction(settings.doorHealthTotal, Remaining);
        /// <summary>문 체력이 다했는지. 꺼 두었으면 늘 false다.</summary>
        public bool IsBroken => settings != null && settings.doorHealthEnabled && Remaining <= 0f;
        /// <summary>체력이 다해 실패를 처리했는지(퍼즐로 열렸으면 PuzzleFlow.Finish(false)를 부른 뒤).</summary>
        public bool HasFailed => failed;

        /// <summary>host에 문 체력 층을 붙이고(이미 있으면 그것을) 처음 상태로 돌린다. hudRoot는 막대를 올릴 캔버스 아래의 아무 transform이고, 비면 막대 없이 셈만 돈다.</summary>
        public static DoorHealth Attach(GameObject host, HairyBallSettings settings, HairyBallGoal goal, Transform hudRoot)
        {
            if (host == null) return null;
            var door = host.GetComponent<DoorHealth>();
            if (door == null) door = host.AddComponent<DoorHealth>();
            door.Init(settings, goal, hudRoot);
            return door;
        }

        public void Init(HairyBallSettings settings, HairyBallGoal goal, Transform hudRoot)
        {
            this.settings = settings;
            this.goal = goal;
            elapsed = 0f;
            failed = false;
            BuildBar(hudRoot);
            RefreshBar();
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>deltaSeconds만큼 시간을 보낸다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds)
        {
            if (settings == null || !settings.doorHealthEnabled)
            {
                RefreshBar();
                return;
            }

            bool cleared = goal != null && goal.IsCleared;
            if (!cleared && !IsBroken) elapsed += Mathf.Max(0f, deltaSeconds);
            RefreshBar();

            if (!failed && !cleared && IsBroken)
            {
                failed = true; // 한 번만. 혼자 연 씬에서는 여기서 멈추기만 한다.
                if (PuzzleFlow.IsRunning) PuzzleFlow.Finish(false);
            }
        }

        void OnDestroy()
        {
            if (bar != null) Destroy(bar);
        }

        void BuildBar(Transform hudRoot)
        {
            if (bar != null || hudRoot == null) return;
            Canvas canvas = hudRoot.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            // 글꼴과 크기는 같은 캔버스의 화면 글을 따른다.
            TMP_Text sample = canvas.GetComponentInChildren<TMP_Text>(true);

            bar = new GameObject(BarName, typeof(RectTransform));
            var root = (RectTransform)bar.transform;
            root.SetParent(canvas.transform, false);
            root.anchorMin = Vector2.one;
            root.anchorMax = Vector2.one;
            root.pivot = Vector2.one;
            root.sizeDelta = BarSize;
            root.anchoredPosition = -BarMargin;

            var labelObject = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(root, false);
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(0f, 1f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.sizeDelta = new Vector2(LabelWidth, 0f);
            labelRect.anchoredPosition = Vector2.zero;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            if (sample != null)
            {
                label.font = sample.font;
                label.fontSize = sample.fontSize;
                label.color = sample.color;
            }
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.text = LabelText;

            var backObject = new GameObject("Back", typeof(RectTransform));
            var backRect = (RectTransform)backObject.transform;
            backRect.SetParent(root, false);
            backRect.anchorMin = Vector2.zero;
            backRect.anchorMax = Vector2.one;
            backRect.offsetMin = new Vector2(LabelWidth, BarInset);
            backRect.offsetMax = new Vector2(0f, -BarInset);
            var back = backObject.AddComponent<Image>();
            back.color = BackColor;
            back.raycastTarget = false;

            var fillObject = new GameObject("Fill", typeof(RectTransform));
            fill = (RectTransform)fillObject.transform;
            fill.SetParent(backRect, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(FillInset, FillInset);
            fill.offsetMax = new Vector2(-FillInset, -FillInset);
            var fillImage = fillObject.AddComponent<Image>();
            fillImage.color = FillColor;
            fillImage.raycastTarget = false;
        }

        void RefreshBar()
        {
            if (bar == null) return;
            bool show = settings != null && settings.doorHealthEnabled;
            if (bar.activeSelf != show) bar.SetActive(show);
            if (!show || fill == null) return;
            float fraction = Fraction;
            bool any = fraction > 0f;
            if (fill.gameObject.activeSelf != any) fill.gameObject.SetActive(any);
            if (any) fill.anchorMax = new Vector2(fraction, 1f);
        }
    }
}
