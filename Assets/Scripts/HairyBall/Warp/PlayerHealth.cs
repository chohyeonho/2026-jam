// 시간 제한 층. 조작 안내(MinigameHelp)를 닫은 순간부터 timeLimitSeconds(60초)가 흐르고, 다 되면 게임오버다.
// 안내가 떠 있는 동안은 흐르지 않는다. 안내가 붙지 않았으면 처음 공을 빗은 순간(WarpLevel.Touched)부터 흐른다. 일그러짐(왜곡 정도)은 시간을 깎지 않는다.
// 퍼즐로 열렸으면(PuzzleFlow.IsRunning) 시간이 다 된 순간 PuzzleFlow.Finish(false)를 한 번만 부른다.
// 씬을 혼자 열었으면 0에서 멈추기만 한다. 정리가 끝났으면(HairyBallGoal.IsCleared) 시간이 멈추고 실패도 부르지 않는다.
// 상태는 모두 이 컴포넌트의 칸에 둔다(static 없음). 씬이 다시 열리면 새로 만들어져 시간이 가득 찬다.
// 화면 오른쪽 위에 'TIME' 막대(skim이 그린 시계 틀, 흰 채움에 색을 곱한 채움과 그 광택 덧칠, 숫자 칸의 남은 초)를 그린다.
// 채움 그림의 바탕 회색(timeBarFillBase)은 실행 때 나눠 지우므로 화면의 채움 색은 설정의 timeBarGreen, timeBarYellow, timeBarRed 그대로다.
// 채움 길이와 숫자는 같은 남은 시간(Health)을 따른다. 그림은 Resources/HairyBall/TimeBar 에 있고, 화면 글(ZeroHud)의 캔버스에 실행 때 만든다.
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
        // 막대의 자리와 크기. 기준 해상도 1920x1080에서의 픽셀이다. 너비는 화면의 40%(768), 높이는 그림(1200x227)의 비율을 따른다.
        static readonly Vector2 BarMargin = new Vector2(24f, 24f);
        static readonly Vector2 BarSize = new Vector2(768f, 768f * 227f / 1200f);
        const string BarName = "PlayerHealthBar";
        const string FrameSprite = "HairyBall/TimeBar/time_bar_frame";
        const string FillSprite = "HairyBall/TimeBar/time_bar_fill_white";
        // 채움 그림에서 홈이 차지하는 가로 자리(그림 너비 1200의 몫, 왼쪽 끝 228 ~ 오른쪽 끝 1163). 남은 몫 0이면 비고 1이면 홈이 가득 찬다.
        const float GrooveLeft = 228f / 1200f;
        const float GrooveRight = 1163f / 1200f;
        // 숫자 칸의 자리(틀 그림 1200x227에서 가로 893~1147, 위에서 137~207).
        static readonly Vector2 NumberMin = new Vector2(893f / 1200f, 20f / 227f);
        static readonly Vector2 NumberMax = new Vector2(1147f / 1200f, 90f / 227f);
        const float NumberFontSize = 36f;
        // 남은 시간을 알리며 깜빡여 켜졌을 때의 채움 색. 알림은 늘 빨강 단계(남은 몫 0.2 아래) 위에서 켜지므로 본보기 빨강 FA5555를 흰색 쪽으로 40% 밝힌 색(FC9999)이다.
        // 예전 붉은 주황 D85D45는 빨강과 너무 가까워 깜빡임이 거의 안 보였다. 글자는 배경에 묻히지 않게 흰색 그대로 둔다.
        static readonly Color WarnColor = new Color32(0xFC, 0x99, 0x99, 0xFF);

        HairyBallSettings settings;
        WarpLevel warp;
        HairyBallGoal goal;
        MinigameHelp help;
        float elapsed;
        bool failed;
        GameObject bar;
        Image fillImage;
        Image glossImage;
        Sprite fillBody;
        Sprite fillGloss;
        TMP_Text number;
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
            // 조작 안내(MinigameHelp, 같은 오브젝트)가 있으면 그것을 닫은 순간부터 흐른다. 안내가 없을 때(편집기 없이 확인할 때 등)는 처음 빗은 때부터.
            if (help == null) help = GetComponent<MinigameHelp>();
            bool begun = (help != null && help.Dismissed) || (warp != null && warp.Touched);
            Step(deltaSeconds, begun, goal != null && goal.IsCleared);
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
                if (PuzzleFlow.IsRunning)
                {
                    // 숨은 완화: 게임 오버 한 번. 다음 판의 별똥별 간격이 넓어진다(MeteorEasing). 혼자 연 씬은 세지 않는다.
                    MeteorEasing.AddLoss();
                    PuzzleFlow.Finish(false);
                }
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
            DestroySprite(fillBody);
            DestroySprite(fillGloss);
            fillBody = null;
            fillGloss = null;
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

            // 틀(시계, TIME, 숫자 칸 테두리)을 깔고, 그 위에 같은 자리로 채움을 얹는다. 채움 그림은 홈 모양이라 숫자 칸을 덮지 않는다.
            Image frame = AddImage(root, "Frame", Resources.Load<Sprite>(FrameSprite));
            frame.color = Color.white;

            // 흰 채움 그림의 바탕(205 회색)은 셈에서 지운다: 그림을 바탕 밝기(timeBarFillBase)로 나눠 흰색으로 읽은 몸에 단계 색을 곱하고,
            // 바탕보다 밝은 광택 빗금은 흰 덧칠(FillGloss)로 그 위에 얹는다. 그래서 화면의 채움 색이 본보기 색과 같다. 나누지 못하면 그림 그대로 쓴다.
            Sprite fillSource = Resources.Load<Sprite>(FillSprite);
            Sprite fillSprite = fillSource;
            if (settings != null && settings.timeBarFillBase < 1f && SplitFill(fillSource, settings.timeBarFillBase, out fillBody, out fillGloss)) fillSprite = fillBody;
            fillImage = AddImage(root, "Fill", fillSprite);
            SetFilled(fillImage);
            if (fillGloss != null)
            {
                glossImage = AddImage(root, "FillGloss", fillGloss);
                glossImage.color = Color.white;
                SetFilled(glossImage);
            }

            // 숫자 칸: 남은 초를 흰 굵은 기울임으로 칸 가운데에 쓴다.
            var numberObject = new GameObject("Seconds", typeof(RectTransform));
            var numberRect = (RectTransform)numberObject.transform;
            numberRect.SetParent(root, false);
            numberRect.anchorMin = NumberMin;
            numberRect.anchorMax = NumberMax;
            numberRect.offsetMin = Vector2.zero;
            numberRect.offsetMax = Vector2.zero;
            var text = numberObject.AddComponent<TextMeshProUGUI>();
            if (sample != null && sample.font != null) text.font = sample.font;
            text.fontSize = NumberFontSize;
            text.fontStyle = FontStyles.Bold | FontStyles.Italic;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            number = text;
        }

        static void SetFilled(Image image)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
        }

        /// <summary>바탕 밝기가 baseGray인 그림에서 밝기 light인 칸의 광택 덧칠 진하기 0~1. 바탕과 그보다 어두운 칸은 0, 바탕보다 밝은 만큼 진하다.</summary>
        public static float GlossShare(float light, float baseGray) => Mathf.Clamp01(light - baseGray);

        // 채움 그림을 둘로 나눈다. body는 모든 칸이 흰색이고 투명도만 그림 그대로라, 단계 색을 곱하면 그 색 그대로 보인다.
        // gloss는 흰색에 투명도가 그림의 투명도 x GlossShare라, 바탕보다 밝던 광택 빗금만 흰빛으로 남는다.
        // 그림 파일의 읽기 설정을 바꾸지 않도록 GPU에서 한 번 옮겨 그려 읽는다. 그림은 바꾸지 않는다.
        static bool SplitFill(Sprite source, float baseGray, out Sprite body, out Sprite gloss)
        {
            body = null;
            gloss = null;
            if (source == null || source.texture == null) return false;
            Texture2D src = source.texture;
            Rect rect = source.textureRect;
            int x = Mathf.RoundToInt(rect.x);
            int y = Mathf.RoundToInt(rect.y);
            int w = Mathf.RoundToInt(rect.width);
            int h = Mathf.RoundToInt(rect.height);
            if (w <= 0 || h <= 0) return false;

            RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var bodyTexture = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            bodyTexture.ReadPixels(new Rect(x, y, w, h), 0, 0, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            Color32[] pixels = bodyTexture.GetPixels32();
            var glossPixels = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                float light = Mathf.Max(p.r, Mathf.Max(p.g, p.b)) / 255f;
                pixels[i] = new Color32(255, 255, 255, p.a);
                glossPixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(p.a * GlossShare(light, baseGray)));
            }

            bodyTexture.SetPixels32(pixels);
            bodyTexture.filterMode = src.filterMode;
            bodyTexture.wrapMode = TextureWrapMode.Clamp;
            bodyTexture.Apply(false, true);
            var glossTexture = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            glossTexture.SetPixels32(glossPixels);
            glossTexture.filterMode = src.filterMode;
            glossTexture.wrapMode = TextureWrapMode.Clamp;
            glossTexture.Apply(false, true);

            Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            body = Sprite.Create(bodyTexture, new Rect(0f, 0f, w, h), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
            gloss = Sprite.Create(glossTexture, new Rect(0f, 0f, w, h), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect, source.border);
            return true;
        }

        static void DestroySprite(Sprite sprite)
        {
            if (sprite == null) return;
            if (sprite.texture != null) Destroy(sprite.texture);
            Destroy(sprite);
        }

        static Image AddImage(RectTransform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>남은 몫에 따른 채움 색(초록, 노랑, 빨강). 문턱과 색은 HairyBallSettings의 timeBar 칸에 있다.</summary>
        public Color BarColor
        {
            get
            {
                if (settings == null) return Color.white;
                switch (PlayerHealthLogic.BarTier(Fraction, settings.timeBarYellowBelow, settings.timeBarRedBelow))
                {
                    case 2: return settings.timeBarRed;
                    case 1: return settings.timeBarYellow;
                    default: return settings.timeBarGreen;
                }
            }
        }

        /// <summary>숫자 칸에 쓰는 남은 초.</summary>
        public int SecondsShown => PlayerHealthLogic.SecondsShown(Health);

        void RefreshBar()
        {
            if (bar == null) return;
            bool show = settings != null && settings.warpHealthEnabled;
            if (bar.activeSelf != show) bar.SetActive(show);
            // 채움 길이와 숫자는 같은 남은 시간을 따른다. 시간이 멈추면(빗기 전, 정리 끝) 둘 다 그 자리에 선다.
            float fill = PlayerHealthLogic.FillAmount(Fraction, GrooveLeft, GrooveRight);
            if (fillImage != null) fillImage.fillAmount = fill;
            if (glossImage != null) glossImage.fillAmount = fill;
            if (number != null)
            {
                string seconds = SecondsShown.ToString();
                if (number.text != seconds) number.text = seconds;
            }

            // 남은 시간이 적으면 채움이 단계 색과 붉은 주황 사이를 부드럽게 오간다(깜빡임의 자리 0에서 가장 붉다).
            float red = IsWarning ? 0.5f + 0.5f * Mathf.Cos(WarnPhase * 2f * Mathf.PI) : 0f;
            if (fillImage != null) fillImage.color = Color.Lerp(BarColor, WarnColor, red);
            float pulse = settings != null ? settings.timeWarnPulse * red : 0f;
            bar.transform.localScale = Vector3.one * (1f + pulse);
        }
    }
}
