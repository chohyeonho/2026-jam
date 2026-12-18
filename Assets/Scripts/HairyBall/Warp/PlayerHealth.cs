// 시간 제한 층. 처음 공을 빗은 순간(WarpLevel.Touched)부터 timeLimitSeconds(60초)가 흐르고, 다 되면 게임오버다.
// 빗기 전에는 흐르지 않는다. 일그러짐(왜곡 정도)은 시간을 깎지 않는다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 시간이 다 된 순간 PuzzleFlow.Finish(false)를 한 번만 부른다.
// 씬을 혼자 열었으면 0에서 멈추기만 한다. 정리가 끝났으면(HairyBallGoal.IsCleared) 시간이 멈추고 실패도 부르지 않는다.
// 상태는 모두 이 컴포넌트의 칸에 둔다(static 없음). 씬이 다시 열리면 새로 만들어져 시간이 가득 찬다.
// 화면 오른쪽 위에 '시간' 글자와 막대 하나를 그린다. 막대는 남은 시간의 몫이고, 화면 글(ZeroHud)의 캔버스에 실행 때 만든다.
// 클래스 이름은 체력이던 때의 것을 그대로 둔다(씬과 다른 코드가 이 이름으로 붙인다).
using BeforeJam.Core;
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
        const string LabelText = "시간";
        static readonly Color BackColor = new Color32(0x30, 0x1F, 0x32, 0xFF);
        static readonly Color FillColor = new Color32(0xFF, 0xBC, 0x72, 0xFF);
        // 남은 시간을 알리며 깜빡여 켜졌을 때의 채움 색(털 팔레트의 붉은 주황). 글자는 배경에 묻히지 않게 흰색 그대로 둔다.
        static readonly Color WarnColor = new Color32(0xD8, 0x5D, 0x45, 0xFF);

        HairyBallSettings settings;
        WarpLevel warp;
        HairyBallGoal goal;
        float elapsed;
        bool failed;
        GameObject bar;
        RectTransform fill;
        Image fillImage;
        bool started;
        bool cleared;
        bool wasWarning;
        float lastWarnPhase;
        int ticks;
        bool ducking;

        float Limit => settings != null ? Mathf.Max(0f, settings.timeLimitSeconds) : 0f;

        /// <summary>처음 빗은 뒤 흐른 시간(초).</summary>
        public float Elapsed => elapsed;
        /// <summary>남은 시간(초).</summary>
        public float Health => PlayerHealthLogic.Remaining(Limit, elapsed);
        /// <summary>남은 시간의 몫 0~1.</summary>
        public float Fraction => settings == null ? 0f : PlayerHealthLogic.Fraction(Limit, Health);
        /// <summary>시간이 다했는지. 꺼 두었으면 늘 false다.</summary>
        public bool IsDead => settings != null && settings.warpHealthEnabled && Health <= 0f;
        /// <summary>남은 시간을 알리는 중인지(막대가 붉게 물들었다 돌아오기를 되풀이한다).</summary>
        public bool IsWarning => settings != null && settings.warpHealthEnabled && PlayerHealthLogic.IsWarning(Health, settings.timeWarnSeconds, started, cleared);
        /// <summary>알리는 동안 깜빡임의 자리 0~1(0에서 가장 붉다). 알리지 않으면 0.</summary>
        public float WarnPhase => IsWarning ? PlayerHealthLogic.WarnPhase(Health, settings.timeWarnSeconds, settings.timeWarnBlinkHz, settings.timeWarnFastSeconds, settings.timeWarnFastBlinkHz) : 0f;
        /// <summary>시간이 다해 실패를 처리했는지(퍼즐로 열렸으면 PuzzleFlow.Finish(false)를 부른 뒤).</summary>
        public bool HasFailed => failed;

        /// <summary>host에 시간 제한 층을 붙이고(이미 있으면 그것을) 가득 찬 처음 상태로 돌린다. hudRoot는 막대를 올릴 캔버스 아래의 아무 transform이고, 비면 막대 없이 셈만 돈다.</summary>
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
            elapsed = 0f;
            failed = false;
            wasWarning = false;
            ticks = 0;
            ReleaseDuck();
            BuildBar(hudRoot);
            RefreshBar();
        }

        void Update() => Tick(Time.deltaTime);

        /// <summary>deltaSeconds만큼 시간을 보낸다. 처음 빗었는지는 왜곡 층(Touched)에서, 정리 끝은 꼬리 목표에서 읽는다. Update가 부르고, 편집기 없이 확인할 때는 직접 부른다.</summary>
        public void Tick(float deltaSeconds)
        {
            Step(deltaSeconds, warp != null && warp.Touched, goal != null && goal.IsCleared);
        }

        /// <summary>Tick과 같고, 처음 빗었는지와 정리 끝을 직접 준다.</summary>
        public void Step(float deltaSeconds, bool started, bool cleared)
        {
            this.started = started;
            this.cleared = cleared;
            if (settings == null || !settings.warpHealthEnabled)
            {
                RefreshBar();
                return;
            }

            elapsed = PlayerHealthLogic.Elapse(elapsed, Limit, deltaSeconds, started, cleared);
            RefreshBar();
            TickSound();
            DuckBgm(deltaSeconds);

            if (!failed && PlayerHealthLogic.IsOver(Limit, elapsed, cleared))
            {
                failed = true; // 한 번만. 혼자 연 씬에서는 여기서 멈추기만 한다.
                if (PuzzleFlow.IsRunning) PuzzleFlow.Finish(false);
            }
        }

        // 경고 중 막대가 가장 붉어지는 순간(깜빡임의 자리가 한 바퀴 돌아 0이 될 때와 경고가 시작될 때)마다 째깍과 똑딱을 번갈아 낸다.
        void TickSound()
        {
            bool warning = IsWarning;
            float phase = WarnPhase;
            if (warning && (!wasWarning || phase < lastWarnPhase))
            {
                TimeWarnSoundSettings sound = TimeWarnSoundSettings.Current;
                SoundManager.PlaySfx(sound.ClipFor(ticks), sound.Volume);
                ticks++;
            }

            wasWarning = warning;
            lastWarnPhase = phase;
        }

        // 경고가 한 번 시작되면 배경음을 줄이고, 이 층이 사라질 때(퍼즐 씬이 닫힐 때)까지 줄인 채 둔다. 클리어로 배경음이 멈출 때도 다시 커지지 않는다.
        void DuckBgm(float deltaSeconds)
        {
            if (IsWarning) ducking = true;
            if (!ducking) return;
            TimeWarnSoundSettings sound = TimeWarnSoundSettings.Current;
            float target = sound.BgmDuck;
            float now = SoundManager.BgmDuck;
            float seconds = sound.BgmDuckSeconds;
            SoundManager.BgmDuck = seconds <= 0f ? target : Mathf.MoveTowards(now, target, Mathf.Max(0f, deltaSeconds) * (1f - target) / seconds);
        }

        void ReleaseDuck()
        {
            if (ducking) SoundManager.BgmDuck = 1f;
            ducking = false;
        }

        void OnDestroy()
        {
            ReleaseDuck();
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
            fillImage = fillObject.AddComponent<Image>();
            fillImage.color = FillColor;
            fillImage.raycastTarget = false;
        }

        void RefreshBar()
        {
            if (bar == null) return;
            bool show = settings != null && settings.warpHealthEnabled;
            if (bar.activeSelf != show) bar.SetActive(show);
            if (fill != null) fill.anchorMax = new Vector2(Fraction, 1f);

            // 남은 시간이 적으면 채움이 평소 색과 붉은 주황 사이를 부드럽게 오간다(깜빡임의 자리 0에서 가장 붉다).
            float red = IsWarning ? 0.5f + 0.5f * Mathf.Cos(WarnPhase * 2f * Mathf.PI) : 0f;
            if (fillImage != null) fillImage.color = Color.Lerp(FillColor, WarnColor, red);
            float pulse = settings != null ? settings.timeWarnPulse * red : 0f;
            bar.transform.localScale = Vector3.one * (1f + pulse);
        }
    }
}
