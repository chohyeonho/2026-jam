// 플레이어 체력 층. 공간의 왜곡(WarpLevel.Level)이 체력을 깎고, 다 떨어지면 게임오버다.
// 줄어드는 빠르기는 '왜곡 정도 x warpDrainPerSecond'다. 왜곡이 0이면(털을 건드리기 전) 줄지 않는다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 체력이 0이 된 순간 PuzzleFlow.Finish(false)를 한 번만 부른다.
// 씬을 혼자 열었으면 0에서 멈추기만 한다. 이미 정리가 끝났으면(HairyBallGoal.IsCleared) 줄지 않고 실패도 부르지 않는다.
// 상태는 모두 이 컴포넌트의 칸에 둔다(static 없음). 씬이 다시 열리면 새로 만들어져 체력이 가득 찬다.
// 화면 오른쪽 위에 '체력' 글자와 막대 하나를 그린다. 막대는 화면 글(ZeroHud)의 캔버스에 실행 때 만든다.
using BeforeJam.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    public class PlayerHealth : MonoBehaviour
    {
        // 막대의 자리와 크기. 기준 해상도 1920x1080에서의 픽셀이다. 세로 240칸으로 줄여도(4.5배) 글자가 11칸쯤 남는 크기다.
        static readonly Vector2 BarMargin = new Vector2(24f, 24f);
        static readonly Vector2 BarSize = new Vector2(560f, 56f);
        const float LabelWidth = 130f;
        const float LabelFontSize = 50f;
        const float FillInset = 6f;
        const string BarName = "PlayerHealthBar";
        const string LabelText = "체력";
        static readonly Color BackColor = new Color32(0x30, 0x1F, 0x32, 0xFF);
        static readonly Color FillColor = new Color32(0xFF, 0xBC, 0x72, 0xFF);

        HairyBallSettings settings;
        WarpLevel warp;
        HairyBallGoal goal;
        float health;
        bool failed;
        GameObject bar;
        RectTransform fill;

        /// <summary>남은 체력.</summary>
        public float Health => health;
        /// <summary>남은 체력의 몫 0~1.</summary>
        public float Fraction => settings == null ? 0f : PlayerHealthLogic.Fraction(settings.playerHealthTotal, health);
        /// <summary>체력이 다했는지. 꺼 두었으면 늘 false다.</summary>
        public bool IsDead => settings != null && settings.warpHealthEnabled && health <= 0f;
        /// <summary>체력이 다해 실패를 처리했는지(퍼즐로 열렸으면 PuzzleFlow.Finish(false)를 부른 뒤).</summary>
        public bool HasFailed => failed;

        /// <summary>host에 체력 층을 붙이고(이미 있으면 그것을) 가득 찬 처음 상태로 돌린다. hudRoot는 막대를 올릴 캔버스 아래의 아무 transform이고, 비면 막대 없이 셈만 돈다.</summary>
        public static PlayerHealth Attach(GameObject host, HairyBallSettings settings, WarpLevel warp, HairyBallGoal goal, Transform hudRoot)
        {
            if (host == null) return null;
            var player = host.GetComponent<PlayerHealth>();
            if (player == null) player = host.AddComponent<PlayerHealth>();
            player.Init(settings, warp, goal, hudRoot);
            return player;
        }

        public void Init(HairyBallSettings settings, WarpLevel warp, HairyBallGoal goal, Transform hudRoot)
        {
            this.settings = settings;
            this.warp = warp;
            this.goal = goal;
            health = settings != null ? Mathf.Max(0f, settings.playerHealthTotal) : 0f;
            failed = false;
            BuildBar(hudRoot);
            RefreshBar();
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>deltaSeconds만큼 시간을 보낸다. 왜곡 정도와 정리 끝은 왜곡 층과 꼬리 목표에서 읽는다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds)
        {
            Step(deltaSeconds, warp != null ? warp.Level : 0f, goal != null && goal.IsCleared);
        }

        /// <summary>Tick과 같고, 왜곡 정도와 정리 끝을 직접 준다.</summary>
        public void Step(float deltaSeconds, float warpLevel, bool cleared)
        {
            if (settings == null || !settings.warpHealthEnabled)
            {
                RefreshBar();
                return;
            }

            if (!cleared && health > 0f)
                health = PlayerHealthLogic.Drain(health, warpLevel, settings.warpDrainPerSecond, deltaSeconds);
            RefreshBar();

            if (!failed && !cleared && health <= 0f)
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

            // 글꼴은 같은 캔버스의 화면 글을 따른다(Galmuri11).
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
            if (sample != null && sample.font != null) label.font = sample.font;
            label.fontSize = LabelFontSize;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            label.text = LabelText;

            var backObject = new GameObject("Back", typeof(RectTransform));
            var backRect = (RectTransform)backObject.transform;
            backRect.SetParent(root, false);
            backRect.anchorMin = Vector2.zero;
            backRect.anchorMax = Vector2.one;
            backRect.offsetMin = new Vector2(LabelWidth, 0f);
            backRect.offsetMax = Vector2.zero;
            var back = backObject.AddComponent<Image>();
            back.color = BackColor;
            back.raycastTarget = false;

            // 채움은 안쪽 칸의 왼쪽에서부터 남은 몫만큼 차지한다.
            var innerObject = new GameObject("Inner", typeof(RectTransform));
            var innerRect = (RectTransform)innerObject.transform;
            innerRect.SetParent(backRect, false);
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(FillInset, FillInset);
            innerRect.offsetMax = new Vector2(-FillInset, -FillInset);

            var fillObject = new GameObject("Fill", typeof(RectTransform));
            fill = (RectTransform)fillObject.transform;
            fill.SetParent(innerRect, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImage = fillObject.AddComponent<Image>();
            fillImage.color = FillColor;
            fillImage.raycastTarget = false;
        }

        void RefreshBar()
        {
            if (bar == null) return;
            bool show = settings != null && settings.warpHealthEnabled;
            if (bar.activeSelf != show) bar.SetActive(show);
            if (fill != null) fill.anchorMax = new Vector2(Fraction, 1f);
        }
    }
}
