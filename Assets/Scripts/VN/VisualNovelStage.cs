// 베낀 곳: 가지 origin/feature/sample-vn-alice-play(커밋 2684fe2) Assets/Scripts/UI/VisualNovelStage.cs.
// 바꾼 것: namespace BeforeJam.VN, 예시 이름이 든 툴팁과 그 가지의 문서를 가리키던 주석. 그 뒤 우리가 <<move>>, <<ending>>, <<gameover>>, <<sfx>> 명령과 인물이 나오고 사라지는 움직임을 더했다.
using System;
using System.Collections.Generic;
using System.IO;
using BeforeJam.Core;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// Yarn 대본의 &lt;&lt;background 이름&gt;&gt;과 &lt;&lt;portrait 인물 표정&gt;&gt; 명령을 받아
    /// 배경 그림과 인물의 표정을 바꾼다. 가운데 인물과 얼굴 칸에 누가 서는지는 대사 줄마다 그 줄의 화자가 정한다(OnSpeaker, 짝은 SpeakerPortraits).
    /// 표정이 hide이면 그 인물이 지금 서 있을 때 내린다.
    /// &lt;&lt;move 장소&gt;&gt;는 문 소리와 발소리와 함께 화면을 어둡게 하고, 배경을 바꾸고 인물을 모두 내린 뒤 밝게 한다.
    /// 밝아질 때까지 대사는 기다린다.
    /// &lt;&lt;ending 이름&gt;&gt;은 어두워진 뒤 엔딩 그림을 화면 가득 띄우고, 그 위 왼쪽에서 THE END 와 크레딧이 아래에서 위로 저절로 올라간다(VnCreditsRoll).
    /// 자막이 다 지나간 뒤 넘김 입력이 오면 빌드 목록 0번 씬(처음)으로 돌아간다.
    /// &lt;&lt;gameover&gt;&gt;는 게임 오버 화면과 '메인화면으로' 단추를 띄우고, 단추가 눌리면 빌드 목록 0번 씬(메인화면)을 다시 연다.
    /// &lt;&lt;sfx 이름&gt;&gt;은 VnSoundSettings의 목록에서 그 이름의 효과음을 한 번 낸다. 기다리지 않는다.
    /// &lt;&lt;shake&gt;&gt;는 가운데 인물 그림(없으면 대사 창)을 짧게 좌우로 잘게 떤다(부들부들). 기다리지 않는다.
    /// 가운데 인물은 VnPortraitSettings가 있으면 나올 때 스며 나오며 올라오고, 사라질 때 흐려진다.
    /// 이름과 그림의 짝은 인스펙터의 두 목록에 둔다. 셈은 명령이 올 때만 한다.
    /// </summary>
    public sealed class VisualNovelStage : MonoBehaviour
    {
        [Serializable]
        public struct NamedSprite
        {
            [Tooltip("배경은 이름(gate), 인물은 '인물 표정'(guide normal)")]
            public string name;
            public Sprite sprite;
            [Tooltip("배경만 쓴다. 뒤에 깔고 천천히 일렁일 하늘 그림. 있으면 sprite는 하늘을 오려 낸 앞 그림으로 그 위에 그린다. 비워 두면 sprite 한 장만 그린다")]
            public Sprite sky;
        }

        [SerializeField] DialogueRunner runner;
        [Tooltip("배경 그림")]
        [SerializeField] Image background;
        [Tooltip("가운데 인물 그림")]
        [SerializeField] Image portrait;
        [Tooltip("대화창의 얼굴 칸 그림. 비워 두면 쓰지 않는다")]
        [SerializeField] Image face;
        [SerializeField] List<NamedSprite> backgrounds = new List<NamedSprite>();
        [SerializeField] List<NamedSprite> portraits = new List<NamedSprite>();
        [Tooltip("<<ending 이름>>의 엔딩 그림. 목록에 없는 이름이면 임시 글만 띄운다")]
        [SerializeField] List<NamedSprite> endings = new List<NamedSprite>();
        [Tooltip("엔딩 화면의 임시 글, 바탕색, 입력 대기. 비워 두면 기본값")]
        [SerializeField] VnEndingSettings endingSettings;
        [Tooltip("<<move>>의 문 소리와 발소리. 비워 두면 소리 없이 어둡게, 밝게만 한다")]
        [SerializeField] VnMoveSettings moveSettings;
        [Tooltip("가운데 인물이 나오고 사라지는 움직임. 비워 두면 바로 바뀐다")]
        [SerializeField] VnPortraitSettings portraitSettings;
        [Tooltip("<<sfx 이름>>이 내는 효과음의 이름 목록. 비워 두면 효과음을 내지 않는다")]
        [SerializeField] VnSoundSettings soundSettings;
        [Tooltip("<<shake>>(부들부들 떨림)의 길이(초)")]
        [SerializeField] float shakeDuration = VnShake.DefaultDuration;
        [Tooltip("<<shake>>의 좌우 진폭. 캔버스 기준(1920x1080)의 픽셀")]
        [SerializeField] int shakeAmplitude = VnShake.DefaultAmplitude;
        [Tooltip("가운데 인물이 내려가 있을 때 <<shake>>가 대신 떨 대사 창. 비워 두면 얼굴 칸이 든 칸")]
        [SerializeField] RectTransform shakeFallback;
        [Tooltip("대사 창의 배율. 이름표, 테두리, 넘김 표시, 대사와 이름 글씨가 함께 가로세로 같은 비율로 커진다. 바탕의 아래 가운데 자리는 그대로이고, 화면 너비를 넘으면 넘지 않는 데까지만 커진다")]
        [SerializeField] float dialogueScale = 1.2f;
        [Tooltip("대사 창 바탕의 화면 좌우 너비를 키우기 전 너비의 몇 배로 둘지. 1이면 키우기 전 너비 그대로다. 높이와 글씨, 이름표, 넘김 표시는 dialogueScale을 따른다. 화면 너비를 넘지 않는다")]
        [SerializeField] float dialogueWidthScale = 1f;
        [Tooltip("가운데 인물 그림(이정, 점장, 고양이)의 배율. 그림의 아래 끝 가운데를 두고 위와 좌우로 자란다")]
        [SerializeField] float portraitScale = 1.25f;
        [Tooltip("선택지 글씨 크기. 0이면 선택지 창 맨 위의 앞 대사 줄을 뺀 높이의 optionFontGrowth만큼 저절로 키운다. 어느 쪽이든 가장 긴 선택지가 한 줄에 드는 데까지만 커지고, 원래 크기보다 작아지지 않는다(VnOptionsLook)")]
        [SerializeField] float optionFontSize = 0f;
        [Tooltip("optionFontSize가 0일 때, 뺀 앞 대사 줄의 높이 가운데 선택지 글씨를 키우는 데 쓸 몫. 0이면 원래 크기, 1이면 그 높이를 다 써서 키운다")]
        [Range(0f, 1f)]
        [SerializeField] float optionFontGrowth = 0.5f;

        RectTransform shakeRect;
        float shakeHomeX;
        float shakeStartedAt;
        // 인물이 스며 오르는 중에 불린 떨림. 그 움직임이 끝난 직후에 시작한다.
        bool shakeWaitsForPortrait;

        // 인물마다 초상 명령으로 마지막에 받은 표정. 초상 명령은 여기에 적기만 하고, 누가 화면에 서는지는 대사 줄의 화자가 정한다(OnSpeaker).
        readonly Dictionary<string, string> lastState = new Dictionary<string, string>();
        // 지금 화면에 선 인물(초상 목록의 인물 이름)과 그 표정, 그림. 아무도 없으면 null.
        string currentWho;
        string currentState;
        Sprite currentSprite;
        GameObject endScreen;

        // 가운데 인물 그림에 지금 그려진 인물. 표정만 바뀐 것인지 가르는 데 쓴다.
        string drawnWho;
        Sequence portraitTween;
        // 가운데 인물이 스며 오르는 중인가. 그 움직임이 끝나거나 다른 것으로 바뀌면 false.
        bool portraitRising;
        RectTransform portraitRect;
        Vector2 portraitHome;
        // 지금 보이는 인물의 제자리. 주인공은 portraitHome(왼쪽), 점장은 그 칸을 화면 가운데로 좌우를 뒤집고 조금 올린 자리(오른쪽).
        Vector2 portraitSeat;
        // 화면 오른쪽에 뜨는 인물의 이름.
        const string RightSideWho = "점장";
        // 오른쪽 인물의 칸을 왼쪽 칸보다 올리는 높이(1920x1080 기준의 픽셀). 두 줄 대사로 커진 대사 창이 얼굴을 가리지 않게 한다.
        const float RightSideRaise = 60f;
        // 고양이. 점장과 같은 오른쪽 가로 자리에 서고, 칸의 크기와 높이는 고양이 그림에 맞춘다.
        const string CatWho = "고양이";
        // 거대해진 고양이 그림(End_GiantCat, 엔딩 giant 와 같은 그림)의 배경 이름. 이 배경인 동안 고양이 초상은 띄우지 않는다(OnSpeaker).
        public const string GiantCatBackground = "giant_cat";
        // 고양이가 화면에 보이는 너비(1920x1080 기준의 픽셀). 높이는 그림의 비율대로 따라온다.
        // 앉은 고양이 그림(319x331)을 꼭 두 배(638x662)로 보인다. 정수배가 아니면 더 흐려지므로,
        // 인물 배율(portraitScale)이 걸려도 고양이는 이 너비 그대로 보이게 칸을 그 배율만큼 줄인다(SizeOf).
        // 세 배(957x993)는 화면 위로 넘친다. 자는 고양이 그림(1278x1231)도 같은 너비로 줄여 비슷한 크기(638x614)로 보인다.
        const float CatWidth = 638f;
        // 고양이가 기쁠 때의 초상 상태. 그림은 평상시와 같고, 이 상태로 서면 그림이 통통 튄다.
        const string CatHappyState = "happy";
        // 통통 튀는 높이(1920x1080 기준의 픽셀), 튀는 횟수, 다 튀는 데 걸리는 초. 튈수록 낮아지다 제자리에서 멈춘다.
        const float CatHopHeight = 28f;
        const int CatHops = 3;
        const float CatHopTime = 0.6f;
        // 고양이 그림 아래 끝의 높이(화면 아래에서, 1920x1080 기준의 픽셀). 앉음, free, 잠 그림 모두 이 높이에 선다.
        // 몸 아래 끝이 대사 창 위 끝 뒤로 조금 들어가 걸치고(창 위로 넘친 몸은 대사 창 뒤로 잘린다), 리본 끝은 두 줄 대사로 커진 대사 창의 위 끝보다 위에 오게 한다.
        // 앉은 그림(아래 끝에서 몸 끝까지 162, 리본 끝까지 226)으로 셈해, 리본 끝이 두 줄 대사 창의 위 끝(화면 위에서 783쯤)보다 14쯤 위에 온다.
        // 전에는 260이라 몸이 대사 창에서 한참 떠 있었다.
        const float CatBottom = 85f;
        // 장면에 놓인 인물 칸의 크기. 고양이가 아닌 인물은 이 크기로 돌아온다.
        Vector2 portraitHomeSize;

        /// <summary>지금 배경의 이름. 없으면 빈 글.</summary>
        public string CurrentBackground { get; private set; } = "";

        /// <summary>지금 보이는 인물의 '인물 표정'. 아무도 없으면 빈 글.</summary>
        public string CurrentPortrait => currentWho == null ? "" : currentWho + " " + currentState;

        /// <summary>대본이 마지막으로 튼 배경음의 이름. '-'이면 멈춤, 비었으면 아직 대본이 틀지 않았다(기본 배경음).</summary>
        public string CurrentBgm { get; private set; } = "";

        /// <summary>선택지 저장점에 지금의 배경, 지금 선 인물과 표정, 인물마다의 마지막 표정, 배경음을 적는다.</summary>
        public void CaptureChoiceState(VnChoicePoint point)
        {
            if (point == null) return;
            point.background = CurrentBackground;
            point.portraitCurrentWho = currentWho ?? "";
            point.portraitCurrentState = currentState ?? "";
            point.portraitWho = new List<string>(lastState.Keys);
            point.portraitState = new List<string>();
            foreach (string who in point.portraitWho) point.portraitState.Add(lastState[who]);
            point.bgm = CurrentBgm;
        }

        /// <summary>이어하기가 선택지 저장점에 닿았을 때 그때의 배경, 선 인물과 표정(그리고 인물마다의 마지막 표정), 배경음을 놓는다.</summary>
        public void ApplyChoiceState(VnChoicePoint point)
        {
            if (point == null) return;
            // 배경은 암전(ShowBackground) 없이 이 자리에서 바로 건다. 초상(ApplyPortrait(false))과 같은 꼴이다.
            // 전에는 ShowBackground를 기다리지 않고 불러, 암전이 끝나야 SetBackground가 돌았다. 이어하기로 막 시작한 화면에서는
            // 그 암전이 끝나지 않거나 SetBackground에 닿지 못해 배경이 검게 빈 채로 대사와 초상만 떴다(현호님 12-19 10:25).
            // 일렁임(ShowSky)과 차원문 효과, 옆 채움은 SetBackground가 배경 이름으로 함께 놓는다.
            // 빨리 넘기는 동안 지나온 배경 명령이 있으면 지금 대본의 그 배경을 건다. 저장점의 배경은 저장할 때의 대본을 따르므로,
            // 대본이 바뀐 뒤(예: Ending의 '...어?' 앞 <<background giant_cat>>) 옛 저장점에서 이어하면 옛 배경(morning)이 남았다(현호님 12-19 10:44).
            string replayed = replayedBackground;
            replayedBackground = null;
            string name = !string.IsNullOrEmpty(replayed) && Find(backgrounds, replayed) != null ? replayed : point.background;
            if (!string.IsNullOrEmpty(name)) SetBackground(name);
            lastState.Clear();
            for (int i = 0; i < point.portraitWho.Count && i < point.portraitState.Count; i++)
                if (!string.IsNullOrEmpty(point.portraitWho[i])) lastState[point.portraitWho[i]] = point.portraitState[i];
            ClearCurrent();
            if (!string.IsNullOrEmpty(point.portraitCurrentWho) && !string.IsNullOrEmpty(point.portraitCurrentState))
            {
                Sprite sprite = Find(portraits, point.portraitCurrentWho + " " + point.portraitCurrentState);
                if (sprite != null)
                {
                    currentWho = point.portraitCurrentWho;
                    currentState = point.portraitCurrentState;
                    currentSprite = sprite;
                }
            }
            ApplyPortrait(false);
            CurrentBgm = point.bgm ?? "";
            if (CurrentBgm == "-") SoundManager.StopBgm();
            else if (CurrentBgm != "") PlayBgm(CurrentBgm);
        }

        void Awake()
        {
            // 람다로 감싸 넘긴다. 메서드를 그대로 넘기면 Yarn 소스 생성기가 이 명령을 대상 GameObject 이름부터 받는 명령으로 만들어,
            // 실행할 때 인자 수가 맞지 않는다며 명령이 실패한다.
            // Yarn의 명령 표는 DialogueRunner마다가 아니라 전역 하나라서, YarnCommands로 걸어 앞 판이나 앞 씬의 것이 남아 있으면 바꿔 건다.
            // 이어하기가 선택지 저장점까지 빨리 넘기는 동안(VnChoiceSave.Replaying)에는 명령이 아무것도 하지 않는다. 다 넘긴 뒤 그때의 배경, 초상, 배경음을 놓는다.
            // 빨리 넘기는 동안 건너뛴 배경 명령(background, move, portalwarp)의 이름은 replayedBackground에 적어 두고, 다 넘긴 뒤 ApplyChoiceState가 그 배경을 건다.
            YarnCommands.Bind(this, "background", (Func<string, YarnTask>)(name => VnChoiceSave.Replaying ? Replayed(name) : ShowBackground(name)));
            YarnCommands.Bind(this, "portrait", (Action<string, string>)((who, state) => { if (!VnChoiceSave.Replaying) ShowPortrait(who, state); }));
            YarnCommands.Bind(this, "move", (Func<string, YarnTask>)(place => VnChoiceSave.Replaying ? Replayed(place) : Move(place)));
            YarnCommands.Bind(this, "ending", (Func<string, YarnTask>)(name => ShowEnding(name)));
            YarnCommands.Bind(this, "gameover", (Func<YarnTask>)(() => GameOver()));
            YarnCommands.Bind(this, "sfx", (Action<string>)(name => { if (!VnChoiceSave.Replaying) PlaySound(name); }));
            YarnCommands.Bind(this, "hold", (Action<float>)(seconds => { if (!VnChoiceSave.Replaying) Hold(seconds); }));
            YarnCommands.Bind(this, "autoadvance", (Action<float>)(seconds => { if (!VnChoiceSave.Replaying) AutoAdvance(seconds); }));
            YarnCommands.Bind(this, "stopbgm", (Action)(() => { CurrentBgm = "-"; if (!VnChoiceSave.Replaying) SoundManager.StopBgm(); }));
            YarnCommands.Bind(this, "bgm", (Action<string>)(name => { CurrentBgm = name ?? ""; if (!VnChoiceSave.Replaying) PlayBgm(name); }));
            YarnCommands.Bind(this, "shake", (Action)(() => { if (!VnChoiceSave.Replaying) Shake(); }));
            YarnCommands.Bind(this, "portalwarp", (Func<string, YarnTask>)(name => VnChoiceSave.Replaying ? Replayed(name) : PortalWarp(name)));
            // 이어하기의 그 자리: 지금 노드를 따라가고, 일시정지의 '메인화면'으로 나가는 순간 적는다.
            // 지금 노드는 VnChoiceWatch.OnNodeEnter 가 알려 준다(DialogueRunner.onNodeStart 가 이 판에 없다).
            PauseMenu.LeavingToMenu += SaveSpot;
            if (portrait != null)
            {
                portraitRect = portrait.rectTransform;
                WrapPortraitInClip();
                Canvas.willRenderCanvases += OnWillRenderCanvases;
                portraitHomeSize = portraitRect.sizeDelta;
                portraitHome = ScaleFromBottom(portraitRect, portraitScale);
                portraitSeat = portraitHome;
            }
            ApplyPortrait(false);
            // 초상 뒤 그림자와 대사 중 배경 낮추기(값은 VnBackdropSettings). 인물 그림을 자르는 칸을 만든 뒤에 붙여 그림자도 같이 잘린다.
            gameObject.AddComponent<VnPortraitBackdrop>().Init(portrait, background);

            // 대사 창(Yarn의 LinePresenter)의 글에 문장 단위 줄바꿈을 붙인다. 대본의 글은 그대로다.
            foreach (LinePresenter presenter in FindObjectsByType<LinePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (presenter.lineText != null && presenter.lineText.GetComponent<DialogueSentenceWrap>() == null)
                    presenter.lineText.gameObject.AddComponent<DialogueSentenceWrap>();
                if (presenter.lineText != null) lineTexts.Add(presenter.lineText);
                ScaleDialogueBox(presenter);
            }

            // 줄마다 화자 이름을 받아 그 화자의 초상만 띄운다(OnSpeaker). 선택지 화면의 마지막 줄 이름표도 여기서 잇는다.
            gameObject.AddComponent<VnSpeakerWatch>().Init(this, runner);
            // 선택지 창: 맨 위의 앞 대사 칸을 빼고 그 높이의 optionFontGrowth만큼 선택지 글씨를 키우고, 창이 떠 있는 동안 화자 이름표를 숨긴다. 처음부터와 이어하기가 같은 창을 쓴다.
            gameObject.AddComponent<VnOptionsLook>().Init(optionFontSize, optionFontGrowth);

            // #monologue 꼬리표가 붙은 독백 줄은 대사 창이 받기 전에 글 양 끝에 괄호를 붙인다(VnMonologueParens).
            // 목록 맨 앞에 서고, 바로 아래의 VnChoiceWatch가 다시 그 앞에 선다. 그래도 대사 창과 선택지 창보다는 앞이다.
            gameObject.AddComponent<VnMonologueParens>().Init(runner);

            // 선택지 창이 뜰 때마다 그 자리를 이어하기 저장점으로 남긴다(대사 표시기 목록의 맨 앞에 선다).
            gameObject.AddComponent<VnChoiceWatch>().Init(this, runner);

            // 메인화면. 대화를 바로 시작하지 않고 '처음부터'와 '이어하기' 단추를 먼저 띄운다.
            // DialogueRunner는 Start에서 autoStart를 보므로, 모든 Awake가 끝나기 전인 여기서 끄면 스스로 시작하지 않는다.
            if (runner != null && runner.autoStart)
            {
                runner.autoStart = false;
                gameObject.AddComponent<VnMainMenu>().Init(runner);
            }
        }

        // 이어하기가 빨리 넘기는 동안 건너뛴 배경 명령이 마지막으로 부른 배경 이름. 다 넘긴 뒤 ApplyChoiceState가 쓰고 비운다.
        string replayedBackground;

        YarnTask Replayed(string backgroundName)
        {
            replayedBackground = backgroundName;
            return YarnTask.CompletedTask;
        }

        // 이어하기의 그 자리에 쓰는 지금 노드와 <<bgm>>으로 튼 곡.
        string currentNode = "";

        /// <summary>지금 대화가 도는 노드. 대화를 시작하지 않았으면 빈 글.</summary>
        public string CurrentNode => currentNode;

        /// <summary>노드에 들어갈 때 VnChoiceWatch.OnNodeEnter 가 부른다.</summary>
        internal void OnNodeStart(string node)
        {
            currentNode = node ?? "";
        }

        /// <summary>
        /// 지금 보이는 대사 줄을 이어하기 저장점(VnChoiceSave, 선택지 저장점과 같은 그릇)으로 적는다. 일시정지의 '메인화면'이 나가기 바로 앞에 부른다.
        /// 이어하기는 그 노드를 빨리 넘겨 그 줄이 보이는 화면에서 멈춘다(VnChoiceWatch). 미니게임 도중이면 미니게임을 여는 명령 바로 앞 줄이 적힌다.
        /// 대화가 돌지 않거나(메인화면) 엔딩 화면이나 게임 오버 화면(같은 endScreen)이면 적지 않는다. 그때는 진행값의 이어하기가 그대로 쓰인다.
        /// </summary>
        public void SaveSpot()
        {
            if (runner == null || !runner.IsDialogueRunning || string.IsNullOrEmpty(currentNode)) return;
            if (endScreen != null && endScreen.activeInHierarchy) return;
            VnChoiceWatch watch = GetComponent<VnChoiceWatch>();
            if (watch != null) watch.SaveLine();
        }

        void OnDestroy()
        {
            PauseMenu.LeavingToMenu -= SaveSpot;
            portraitTween?.Kill();
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            // DialogueRunner가 먼저 파괴됐어도 푼다. 전에는 runner가 죽었으면 풀지 않아, 처리기가 전역 표에 남았다.
            YarnCommands.Unbind(this, "background");
            YarnCommands.Unbind(this, "portrait");
            YarnCommands.Unbind(this, "move");
            YarnCommands.Unbind(this, "ending");
            YarnCommands.Unbind(this, "gameover");
            YarnCommands.Unbind(this, "sfx");
            YarnCommands.Unbind(this, "hold");
            YarnCommands.Unbind(this, "autoadvance");
            YarnCommands.Unbind(this, "stopbgm");
            YarnCommands.Unbind(this, "bgm");
            YarnCommands.Unbind(this, "shake");
            YarnCommands.Unbind(this, "portalwarp");
        }

        /// <summary>
        /// 부들부들 떨림. 가운데 인물 그림(내려가 없으면 대사 창)이 shakeDuration초 동안 좌우로 잘게 떨리고 제자리로 돌아온다.
        /// 인물 그림이 스며 오르는 중이면 그것이 끝난 직후에 떨리기 시작한다. 명령은 기다리지 않는다.
        /// </summary>
        public void Shake()
        {
            // 초상 명령이 지금 선 인물이 아닌 인물을 불렀으면 그 인물은 다음 대사 줄에서 선다. 떨림도 그 줄에서 그 인물에게 건다.
            if (commandedWho != null && commandedWho != currentWho)
            {
                shakeForNextLine = true;
                return;
            }
            StopShake();
            bool portraitShown = portrait != null && portraitRect != null && portrait.enabled && portrait.sprite != null;
            RectTransform target = portraitShown ? portraitRect : ShakeFallback();
            if (target == null) return;
            shakeRect = target;
            // 인물이 나오는 움직임은 세로로만 움직이므로, 인물 그림의 가로 제자리는 늘 지금 인물의 제자리(portraitSeat.x)다.
            shakeHomeX = portraitShown ? portraitSeat.x : target.anchoredPosition.x;
            shakeStartedAt = Time.time;
            shakeWaitsForPortrait = portraitShown && portraitRising;
        }

        /// <summary>지금 떨림이 낸 가로 어긋남(픽셀). 떨리지 않으면 0.</summary>
        public float ShakeOffsetX => shakeRect == null ? 0f : shakeRect.anchoredPosition.x - shakeHomeX;

        RectTransform ShakeFallback()
        {
            if (shakeFallback != null) return shakeFallback;
            // 대사 창을 따로 잇지 않았으면 얼굴 칸이 든 칸(대사 창)을 쓴다.
            return face != null ? face.transform.parent as RectTransform : null;
        }

        // 인물이 나오는 움직임(DOTween, Update)이 자리를 쓴 뒤에 가로만 덮어쓴다.
        void LateUpdate()
        {
            UpdatePortraitClip(true);
            UpdateShake();
            UpdateAutoAdvance();
        }

        // 캔버스가 그려지기 직전에 한 번 더 잰다. LateUpdate 뒤에 대사 창의 크기가 바뀌었으면 그 프레임에 바로 자른다.
        void OnWillRenderCanvases()
        {
            if (this == null || !isActiveAndEnabled) return;
            if (UpdatePortraitClip(false) && portraitClip != null) portraitClip.PerformClipping();
        }

        // 대사 창에서 화면에 보이는 짙은 바탕 그림의 칸. 대사 창 안의 켜진 그림 가운데 가장 넓은 것이다(이름표와 얼굴 칸, 넘김 단추는 그보다 작다).
        RectTransform dialogueBackground;

        // 선택지 창(Yarn의 OptionsPresenter)에서 화면에 보이는 짙은 바탕 그림의 칸. 고르는 법은 대사 창과 같다.
        RectTransform optionsBackground;

        static RectTransform FindDialogueBackground(RectTransform box)
        {
            RectTransform best = null;
            float bestArea = 0f;
            foreach (Image image in box.GetComponentsInChildren<Image>(false))
            {
                if (!image.enabled || image.color.a <= 0.001f) continue;
                Rect rect = image.rectTransform.rect;
                float area = rect.width * rect.height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = image.rectTransform;
                }
            }
            return best;
        }

        // 가운데 인물 그림을 자르는 칸. 인물 그림의 부모와 같은 크기이고, 대사 창이 떠 있는 동안 아래쪽을 대사 창의 위 끝까지 잘라
        // 반투명한 대사 창 뒤로 그림이 비치지 않게 한다. 그림의 자리와 크기는 그대로다.
        RectMask2D portraitClip;
        RectTransform portraitClipRect;
        RectTransform dialogueBox;
        CanvasGroup dialogueGroup;
        float nextDialogueBoxSearch;
        readonly Vector3[] clipCorners = new Vector3[4];

        void WrapPortraitInClip()
        {
            Transform parent = portraitRect.parent;
            if (parent == null) return;
            var go = new GameObject("Portrait Clip", typeof(RectTransform));
            go.layer = portrait.gameObject.layer;
            portraitClipRect = (RectTransform)go.transform;
            portraitClipRect.SetParent(parent, false);
            portraitClipRect.anchorMin = Vector2.zero;
            portraitClipRect.anchorMax = Vector2.one;
            portraitClipRect.offsetMin = Vector2.zero;
            portraitClipRect.offsetMax = Vector2.zero;
            // 그림이 있던 차례에 끼워, 대사 창과 이름표와의 앞뒤 순서를 그대로 둔다.
            portraitClipRect.SetSiblingIndex(portraitRect.GetSiblingIndex());
            portraitRect.SetParent(portraitClipRect, false);
            portraitClip = go.AddComponent<RectMask2D>();
        }

        // 칸을 scale배로 키우되 칸의 아래 끝 가운데 자리는 그대로 두어 위와 좌우로 자라게 한다. 키운 뒤의 제자리(anchoredPosition)를 돌려준다.
        static Vector2 ScaleFromBottom(RectTransform rect, float scale)
        {
            Vector2 at = rect.anchoredPosition;
            if (scale <= 0f || Mathf.Approximately(scale, 1f)) return at;
            Vector3 was = rect.localScale;
            Vector2 size = rect.rect.size;
            Vector2 pivot = rect.pivot;
            rect.localScale = new Vector3(was.x * scale, was.y * scale, was.z);
            // 피벗을 두고 커지므로, 아래 끝 가운데가 피벗에서 떨어진 만큼(커진 몫) 되돌려 놓는다.
            at += (scale - 1f) * new Vector2(was.x * (pivot.x - 0.5f) * size.x, was.y * pivot.y * size.y);
            rect.anchoredPosition = at;
            return at;
        }

        // 대사 창을 dialogueScale배로 키운다. 창 안의 이름표, 테두리, 넘김 표시, 글씨가 함께 같은 비율로 커지고,
        // 줄바꿈은 창 안의 너비로 셈하므로 그대로다. 화면에 보이는 바탕 그림의 아래 끝 가운데는 제자리에 두어 위와 좌우로 자란다.
        // 키운 바탕이 화면(맨 위 캔버스) 너비를 넘으면 넘지 않는 데까지만 키운다.
        // 키운 뒤 창의 좌우 너비만 키우기 전 너비의 dialogueWidthScale배로 되돌린다(FitDialogueWidth). 글씨 칸의 너비도 그만큼 줄어 줄바꿈은 줄어든 너비로 셈한다.
        void ScaleDialogueBox(LinePresenter presenter)
        {
            if (dialogueScale <= 0f || Mathf.Approximately(dialogueScale, 1f)) return;
            CanvasGroup group = presenter.canvasGroup;
            var box = (group != null ? group.transform : presenter.transform) as RectTransform;
            if (box == null || box.parent == null) return;
            Transform parent = box.parent;
            LayoutRebuilder.ForceRebuildLayoutImmediate(box);
            RectTransform panel = FindDialogueBackground(box);
            RectTransform measure = panel != null ? panel : box;

            float scale = dialogueScale;
            Canvas canvas = box.GetComponentInParent<Canvas>(true);
            var root = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            float width = root != null ? RootWidth(measure, root) : 0f;
            if (width > 0f) scale = Mathf.Min(scale, root.rect.width / width);
            if (scale <= 1f) return;

            Vector3 before = BottomCenter(measure, parent);
            Vector3 was = box.localScale;
            box.localScale = new Vector3(was.x * scale, was.y * scale, was.z);
            if (width > 0f && dialogueWidthScale > 0f) FitDialogueWidth(box, measure, root, Mathf.Min(width * dialogueWidthScale, root.rect.width));
            Vector3 after = BottomCenter(measure, parent);
            box.anchoredPosition += (Vector2)(before - after);
            DialogueScaleApplied = scale;
        }

        // 칸의 화면(맨 위 캔버스) 위 좌우 너비.
        float RootWidth(RectTransform rect, RectTransform root)
        {
            rect.GetWorldCorners(clipCorners);
            return root.InverseTransformPoint(clipCorners[3]).x - root.InverseTransformPoint(clipCorners[0]).x;
        }

        // 키운 대사 창의 바탕이 화면에서 target 너비(맨 위 캔버스 기준)가 되도록 창 칸의 가로 길이만 줄인다(target이 크면 늘린다).
        // 배율은 그대로라 글씨, 이름표, 넘김 표시의 크기와 창의 높이는 키운 그대로이고, 창에 맞춰 붙은 바탕과 글씨 칸의 너비만 바뀐다.
        // 바탕이 창 칸에 맞춰 늘지 않는 칸이면 바탕 칸의 가로 길이를 같은 법으로 맞춘다.
        void FitDialogueWidth(RectTransform box, RectTransform measure, RectTransform root, float target)
        {
            ResizeWidth(box, measure, root, target);
            if (measure != box && Mathf.Abs(RootWidth(measure, root) - target) > 0.5f) ResizeWidth(measure, measure, root, target);
            LayoutRebuilder.ForceRebuildLayoutImmediate(box);
        }

        void ResizeWidth(RectTransform rect, RectTransform measure, RectTransform root, float target)
        {
            float local = rect.rect.width;
            if (local <= 0f) return;
            float unit = RootWidth(rect, root) / local;
            if (unit <= 0f) return;
            float less = (RootWidth(measure, root) - target) / unit;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1f, local - less));
        }

        /// <summary>대사 창에 실제로 건 배율. 화면 너비에 막혀 dialogueScale보다 작을 수 있다. 키우지 않았으면 1.</summary>
        public float DialogueScaleApplied { get; private set; } = 1f;

        // 칸의 아래 끝 가운데를 parent 안의 자리로 돌려준다.
        Vector3 BottomCenter(RectTransform rect, Transform parent)
        {
            rect.GetWorldCorners(clipCorners);
            return parent.InverseTransformPoint((clipCorners[0] + clipCorners[3]) * 0.5f);
        }

        void FindDialogueBox()
        {
            if (dialogueBox == null)
            {
                LinePresenter presenter = runner != null ? runner.GetComponentInChildren<LinePresenter>(true) : null;
                if (presenter == null) presenter = FindAnyObjectByType<LinePresenter>(FindObjectsInactive.Include);
                if (presenter != null)
                {
                    dialogueGroup = presenter.canvasGroup;
                    dialogueBox = (dialogueGroup != null ? dialogueGroup.transform : presenter.transform) as RectTransform;
                    BlockPointerAdvance(presenter);
                }
            }
            if (optionsBox == null && !optionsBoxSearched)
            {
                // 선택지 창은 씬에 없을 수도 있으므로 한 번만 찾는다.
                optionsBoxSearched = true;
                OptionsPresenter options = runner != null ? runner.GetComponentInChildren<OptionsPresenter>(true) : null;
                if (options == null) options = FindAnyObjectByType<OptionsPresenter>(FindObjectsInactive.Include);
                if (options != null)
                {
                    // OptionsPresenter의 canvasGroup은 밖에서 읽을 수 없어, 그 오브젝트나 그 아래의 CanvasGroup을 쓴다.
                    optionsGroup = options.GetComponentInChildren<CanvasGroup>(true);
                    optionsBox = (optionsGroup != null ? optionsGroup.transform : options.transform) as RectTransform;
                }
            }
        }

        // 선택지 창. 선택지가 뜨면 대사 창 대신 이 창이 보이고, 선택지 줄만큼 위로 더 크다.
        RectTransform optionsBox;
        CanvasGroup optionsGroup;
        bool optionsBoxSearched;

        static bool BoxShown(RectTransform box, CanvasGroup group)
        {
            return box != null && box.gameObject.activeInHierarchy && (group == null || group.alpha > 0.001f);
        }

        // 창의 바탕 그림의 위 끝에서 조금 내린 선의 높이(맨 위 캔버스의 단위).
        float BoxCutTop(RectTransform box, ref RectTransform background, Transform root, bool forceLayout)
        {
            if (forceLayout) LayoutRebuilder.ForceRebuildLayoutImmediate(box);
            if (background == null || !background.gameObject.activeInHierarchy)
                background = FindDialogueBackground(box);
            // 이름표가 아니라 화면에 보이는 짙은 바탕 그림의 지금 위 끝에 맞춘다.
            (background != null ? background : box).GetWorldCorners(clipCorners);
            return root.InverseTransformPoint(clipCorners[1]).y - BackgroundTopInset(background);
        }

        // 대사 창 바탕 그림(DialoguePanel.png)의 둘레에 깔린 흐린 빛의 너비(그림의 픽셀, tools/gen_dialogue_box.py의 MARGIN).
        // 그림의 칸은 보이는 짙은 바탕보다 이만큼씩 넓다.
        const float DialoguePanelGlow = 12f;
        // 인물 그림을 짙은 바탕의 위 끝보다 더 내려 바탕 뒤로 넣는 길이(캔버스 단위). 바탕의 위 테가 덮어 틈이 보이지 않는다.
        const float PortraitTuck = 2f;
        // 대사 창이 꺼진 뒤에도 마지막 자른 선을 그대로 두는 시간(초).
        const float CutHoldSeconds = 0.2f;
        float heldCut;
        float cutHeldUntil;

        // 대사 창 바탕 그림의 칸의 위 끝에서, 화면에 보이는 짙은 바탕 뒤로 조금 들어간 곳까지의 길이(맨 위 캔버스의 단위).
        // 바탕 그림이 9-slice가 아니면(둘레 빛이 없는 그림) 0.
        float BackgroundTopInset(RectTransform dialogueBackground)
        {
            if (dialogueBackground == null) return 0f;
            Image image = dialogueBackground.GetComponent<Image>();
            if (image == null || image.sprite == null || image.type != Image.Type.Sliced || image.sprite.border.w <= 0f)
                return 0f;
            float perUnit = image.pixelsPerUnit * image.pixelsPerUnitMultiplier;
            if (perUnit <= 0f) return 0f;
            Canvas canvas = portrait.canvas;
            float rootScale = canvas != null ? canvas.rootCanvas.transform.lossyScale.y : 1f;
            float localScale = rootScale > 0f ? dialogueBackground.lossyScale.y / rootScale : 1f;
            return (DialoguePanelGlow / perUnit) * localScale + PortraitTuck;
        }

        // 대사 창의 높이는 대사가 한 줄인지 두 줄인지에 따라 바뀌므로, 자르는 선을 매 프레임 대사 창의 지금 위 끝에 맞춘다.
        // 선택지가 떠 있으면 선택지 창의 위 끝에 맞춘다. 두 창이 다 꺼져 있으면(끝 화면 등) 자르지 않는다.
        // forceLayout이면 대사 창의 레이아웃을 그 자리에서 다시 셈한 뒤 잰다(글이 두 줄이 되어 커진 높이가 같은 프레임에 잡힌다).
        // 자르는 여백이 바뀌었으면 true.
        bool UpdatePortraitClip(bool forceLayout)
        {
            if (portraitClip == null) return false;
            if ((dialogueBox == null || (optionsBox == null && !optionsBoxSearched))
                && portrait != null && portrait.enabled && Time.unscaledTime >= nextDialogueBoxSearch)
            {
                nextDialogueBoxSearch = Time.unscaledTime + 1f;
                FindDialogueBox();
            }

            float cut = 0f;
            bool boxShown = BoxShown(dialogueBox, dialogueGroup);
            bool optionsShown = BoxShown(optionsBox, optionsGroup);
            if (boxShown || optionsShown)
            {
                // RectMask2D의 여백은 맨 위 캔버스의 단위로 센다.
                Canvas canvas = portrait.canvas;
                Transform root = canvas != null ? canvas.rootCanvas.transform : portraitClipRect;
                // 대사 창과 선택지 창 가운데 지금 보이는 것의 위 끝. 둘 다 보이면 더 높은 쪽이다.
                float boxTop = float.NegativeInfinity;
                if (boxShown) boxTop = BoxCutTop(dialogueBox, ref dialogueBackground, root, forceLayout);
                if (optionsShown)
                    boxTop = Mathf.Max(boxTop, BoxCutTop(optionsBox, ref optionsBackground, root, forceLayout));
                portraitClipRect.GetWorldCorners(clipCorners);
                float clipBottom = root.InverseTransformPoint(clipCorners[0]).y;
                cut = Mathf.Max(0f, boxTop - clipBottom);
                heldCut = cut;
                cutHeldUntil = Time.unscaledTime + CutHoldSeconds;
            }
            else if (Time.unscaledTime < cutHeldUntil)
            {
                // 줄 사이에 대사 창이 잠깐 꺼진 동안은 마지막 자른 선을 그대로 둔다. 그 뒤에도 꺼져 있으면 다 보인다.
                cut = heldCut;
            }

            Vector4 padding = portraitClip.padding;
            if (!Mathf.Approximately(padding.y, cut))
            {
                padding.y = cut; // 여백의 y가 아래쪽이다.
                portraitClip.padding = padding;
                return true;
            }
            return false;
        }

        void UpdateShake()
        {
            if (shakeRect == null) return;
            if (shakeWaitsForPortrait)
            {
                if (portraitRising) return;
                shakeWaitsForPortrait = false;
                shakeStartedAt = Time.time;
            }
            float elapsed = Time.time - shakeStartedAt;
            if (elapsed >= shakeDuration)
            {
                StopShake();
                return;
            }
            SetShakeX(shakeHomeX + VnShake.OffsetX(elapsed, shakeDuration, shakeAmplitude));
        }

        void StopShake()
        {
            if (shakeRect == null) return;
            SetShakeX(shakeHomeX);
            shakeRect = null;
        }

        void SetShakeX(float x)
        {
            Vector2 at = shakeRect.anchoredPosition;
            at.x = x;
            shakeRect.anchoredPosition = at;
        }

        /// <summary>효과음을 한 번 내고 바로 다음 줄로 간다. 다음 줄을 소리 길이만큼 띄워 두려면 대본에서 &lt;&lt;autoadvance 초&gt;&gt;(또는 같은 뜻의 &lt;&lt;hold 초&gt;&gt;)를 쓴다.</summary>
        public void PlaySound(string name)
        {
            AudioClip clip = soundSettings != null ? soundSettings.Find(name) : null;
            if (clip == null)
            {
                Debug.LogWarning($"VisualNovelStage: 효과음 '{name}'이 목록에 없다", this);
                return;
            }
            SoundManager.PlaySfx(clip);
        }

        /// <summary>
        /// 배경음을 짧게 넘기고 기다리지 않고 다음 줄로 간다. 이름 default는 SoundConfig의 기본 배경음(vnDefaultBgm)이다.
        /// </summary>
        public void PlayBgm(string name)
        {
            if (name == "default")
            {
                SoundManager.PlayVnDefaultBgm();
                return;
            }
            Debug.LogWarning($"VisualNovelStage: 배경음 '{name}'을 모른다(default만 있다)", this);
        }

        /// <summary>
        /// &lt;&lt;hold 초&gt;&gt;. &lt;&lt;autoadvance 초&gt;&gt;와 같다. 기다리지 않고 바로 다음 줄을 띄우며,
        /// 그 줄을 창에 띄운 채 그 초가 지나면 저절로 넘기고, 그 전에 눌러도 넘어간다.
        /// 전에는 앞 줄이 내려가 대사 창이 숨은 채 그 초 동안 넘김을 받지 않아 멈춘 것처럼 보였다(옛 판의 &lt;&lt;hold 5.8&gt;&gt;).
        /// Yarn의 &lt;&lt;wait&gt;&gt;도 Delay도 쓰지 않으므로 넘겨도 취소 예외가 나지 않는다.
        /// </summary>
        public void Hold(float seconds)
        {
            AutoAdvance(seconds);
        }

        VnPortalWarp portalWarp;

        /// <summary>&lt;&lt;portalwarp&gt;&gt;의 전환. 한 번도 부르지 않았으면 null. 시험이 세기와 걸린 시간을 읽는다.</summary>
        public VnPortalWarp PortalWarpEffect => portalWarp;

        /// <summary>
        /// &lt;&lt;portalwarp 배경&gt;&gt;. 차원문을 빠져나가는 일렁이는 전환(VnPortalWarp, 1.2초).
        /// 대사 창을 내리고, 지금 화면이 일렁이며 가운데로 빨려 들어가듯 흐려지고, 가장 흐린 때에 배경을 그 이름으로 바꾸고,
        /// 새 화면이 일렁임 속에서 또렷해진 뒤 다음 줄로 간다. 그 사이 넘김 입력이 오면 배경을 바꾼 끝 상태로 건너뛰고 바로 다음 줄로 간다.
        /// Yarn의 &lt;&lt;wait&gt;&gt;를 쓰지 않아 넘겨도 취소 예외가 나지 않는다.
        /// </summary>
        public async YarnTask PortalWarp(string name)
        {
            if (Find(backgrounds, name) == null)
            {
                Debug.LogWarning($"VisualNovelStage: 배경 '{name}'이 목록에 없어 차원문 전환을 하지 않는다", this);
                return;
            }
            if (portalWarp == null) portalWarp = gameObject.AddComponent<VnPortalWarp>();
            var dialogue = new List<CanvasGroup>();
            foreach (LinePresenter presenter in FindObjectsByType<LinePresenter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                CanvasGroup group = presenter.GetComponent<CanvasGroup>();
                if (group != null) dialogue.Add(group);
            }
            VnPortalWarp warp = portalWarp;
            // 이 명령이 불린 프레임의 누름(앞 줄을 넘긴 누름)은 건너뛰기로 세지 않는다.
            int pressFrom = Time.frameCount + 1;
            // 기다림은 전환의 끝 신호(finished) 하나로만 풀린다. VnPortalWarp 는 끝까지 가든, 건너뛰든, 예외가 나든, 꺼지든 그것을 꼭 한 번 보낸다.
            bool finished = false;
            // 차원문 앞에 아주 짧게 덮는다(BlackoutSettings.PortalCoverDuration, 0이면 덮지 않는다). 일렁임 자체는 그대로다.
            ScreenFade fade = ScreenFade.Instance;
            float portalCover = BlackoutSettings.Current.PortalCoverDuration;
            if (portalCover > 0f && !fade.IsHeldDark) await fade.FadeOut(portalCover);
            // 바뀌는 순간은 일렁임이 가장 흐린 때 하나다. 그때 배경을 바꾸고 앞 초상을 내려, 앞 화면의 인물이 새 배경 위에 남지 않는다.
            // 다음 줄의 초상은 그 줄의 화자가 세운다(OnSpeaker).
            bool began = warp.Begin(background, () =>
            {
                ClearCurrent();
                ApplyPortrait(false);
                SetBackground(name);
            }, dialogue, () => finished = true);
            if (portalCover > 0f && !fade.IsHeldDark) _ = fade.FadeIn(BlackoutSettings.Current.RevealDuration);
            if (!began) return;
            // 대사 창이 내려간 동안에도 누르면 전환을 끝으로 건너뛰고 바로 다음 줄로 간다.
            await YarnTask.WaitUntil(() =>
            {
                if (!finished && warp != null && warp.Running && Time.frameCount >= pressFrom && !PauseMenu.IsPaused && AdvancePressed()) warp.Skip();
                return finished;
            });
        }

        // 대사 창(LinePresenter)들의 글 칸. <<autoadvance>>가 다음 줄이 떴는지, 넘어갔는지를 그 글로 가른다.
        readonly List<TMP_Text> lineTexts = new List<TMP_Text>();
        bool autoAdvanceArmed;
        float autoAdvanceSeconds;
        float autoAdvanceAt;
        // 명령이 왔을 때 대사 창에 남아 있던 앞 줄의 글, 그리고 자동 넘김이 걸린 줄의 글(뜨기 전에는 null).
        string autoAdvanceBefore;
        string autoAdvanceLine;

        /// <summary>
        /// &lt;&lt;autoadvance 초&gt;&gt;. 기다리지 않는다. 바로 다음 줄이 뜬 뒤 그 초가 지나도록 넘기지 않았으면,
        /// 사람이 눌렀을 때 타는 Yarn의 넘김 길(DialogueRunner.RequestNextLine)을 그대로 불러 넘긴다.
        /// 그 줄이 넘어가면(눌러서든 저절로든) 효과음 갈래의 소리(앞의 &lt;&lt;sfx&gt;&gt;)를 끊는다.
        /// &lt;&lt;hold&gt;&gt;도 이것과 같다. 기다리는 동안 대사 창이 떠 있고 눌러 넘길 수 있다. Yarn의 &lt;&lt;wait&gt;&gt;를 쓰지 않으므로 넘겨도 취소 예외가 나지 않는다.
        /// </summary>
        public void AutoAdvance(float seconds)
        {
            autoAdvanceArmed = true;
            autoAdvanceSeconds = Mathf.Max(0f, seconds);
            autoAdvanceAt = float.MaxValue;
            autoAdvanceBefore = NormalizedLineText();
            autoAdvanceLine = null;
        }

        /// <summary>자동 넘김이 걸린 줄이 떠서 기다리는 중이면 참.</summary>
        public bool AutoAdvanceWaiting => autoAdvanceArmed && autoAdvanceLine != null;

        /// <summary>효과음 목록에서 그 이름의 소리. 없으면 null. 흐름 시험이 소리 이름과 길이를 잰다.</summary>
        public AudioClip SoundClip(string name) => soundSettings != null ? soundSettings.Find(name) : null;

        void UpdateAutoAdvance()
        {
            if (!autoAdvanceArmed) return;
            string shown = NormalizedLineText();
            if (autoAdvanceLine == null)
            {
                // 아직 앞 줄의 글이 남아 있다. 자동 넘김이 걸린 줄이 뜨기를 기다린다.
                if (string.IsNullOrEmpty(shown) || shown == autoAdvanceBefore) return;
                autoAdvanceLine = shown;
                autoAdvanceAt = Time.time + autoAdvanceSeconds;
                return;
            }

            if (shown != autoAdvanceLine)
            {
                // 눌러서 다음 줄로 넘어갔다.
                EndAutoAdvance();
                return;
            }

            if (Time.time < autoAdvanceAt || PauseMenu.IsPaused || ScreenFade.IsLoading) return;
            EndAutoAdvance();
            if (runner != null) runner.RequestNextLine();
        }

        void EndAutoAdvance()
        {
            autoAdvanceArmed = false;
            autoAdvanceLine = null;
            SoundManager.StopSfx();
        }

        // 켜진 대사 창의 글. 문장 단위 줄바꿈(DialogueSentenceWrap)이 글을 고쳐도 같은 줄로 보게 빈칸과 줄바꿈을 뺀다.
        string NormalizedLineText()
        {
            foreach (TMP_Text text in lineTexts)
            {
                if (text == null || !text.gameObject.activeInHierarchy) continue;
                string raw = text.text;
                if (string.IsNullOrEmpty(raw)) continue;
                var sb = new System.Text.StringBuilder(raw.Length);
                foreach (char c in raw.Replace("<br>", ""))
                {
                    if (!char.IsWhiteSpace(c)) sb.Append(c);
                }
                return sb.ToString();
            }
            return "";
        }

        /// <summary>
        /// 어둡게 → 엔딩 화면 → 밝게. 넘김 입력(Space, Enter, 왼쪽 클릭, 패드 아래 단추)이 오면 처음 씬으로 돌아간다.
        /// 씬이 바뀌므로 대화는 이 명령 다음 줄로 가지 않는다.
        /// </summary>
        public async YarnTask ShowEnding(string name)
        {
            string placeholder = endingSettings != null ? endingSettings.PlaceholderText : "끝";
            await ShowEndScreen(name, placeholder);

            // 엔딩을 끝까지 봤다. 메인화면의 이어하기가 갈래 직전에서 불러오게 적어 둔다.
            VnContinue.Save(VnContinue.EndingSeen);

            string path = SceneUtility.GetScenePathByBuildIndex(0);
            string scene = string.IsNullOrEmpty(path) ? null : Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError("VisualNovelStage: 빌드 목록 0번 씬이 없어 처음으로 돌아가지 못한다", this);
                return;
            }
            ScreenFade.LoadScene(scene);
        }

        /// <summary>
        /// 어둡게 → 게임 오버 화면(엔딩 목록의 gameover 그림, 없으면 임시 글)과 '메인화면으로' 단추 → 밝게.
        /// 단추가 눌리면 처음 씬(메인화면)을 다시 연다. 처음 씬이 없을 때만 예전대로 어둡게 하고
        /// 화면을 걷고 인물을 내린 뒤 밝게 하고, 대본의 다음 줄로 간다. 어디서 다시 할지는 대본이 정한다.
        /// 배경음은 시작할 때 줄여 멈추고, 화면을 걷을 때 같은 곡을 처음부터 다시 튼다.
        /// </summary>
        public async YarnTask GameOver()
        {
            AudioClip bgm = SoundManager.CurrentBgm;
            SoundManager.StopBgm();
            // 게임 오버는 저장을 지우지 않는다. 이 판의 이어하기 자리를 미니게임 진입 직전으로 적어 둔다:
            // '메인화면으로' 뒤 메인화면의 이어하기가 켜지고, 누르면 미니게임으로 들어가는 명령 바로 앞 대사 줄(VnContinue.BeforeMinigameLine, PuzzleCommand가 적는다)에서 다시 시작한다.
            // 이 Save는 그 자리를 지우지 않는다(지우는 것은 미니게임을 깼을 때와 '처음부터'다).
            // 저장을 지우는 것은 '처음부터'(VnMainMenu.StartNew) 하나뿐이고, 별똥별 완화 횟수도 여기서는 그대로 둔다.
            VnContinue.Save(VnContinue.MinigameReached);
            string placeholder = endingSettings != null ? endingSettings.GameOverText : "게임 오버";
            await ShowGameOverScreen(placeholder);
            // '메인화면으로'가 눌렸다. 처음 씬을 다시 열어 메인화면으로 간다. 대본은 이 명령 다음 줄의 <<stop>>으로 멈춘다.
            if (LoadFirstScene()) return;

            await Blackout(() =>
            {
                if (endScreen != null) Destroy(endScreen);
                ClearCurrent();
                ApplyPortrait(false);
                if (bgm != null) SoundManager.PlayBgm(bgm);
            });
        }

        const string GameOverName = "gameover";
        const string GameOverButtonLabel = "메인화면으로";
        // '메인화면으로' 단추 가운데의 세로 자리. 화면 가운데에서 위로 잰다(1920x1080 기준의 픽셀).
        // 글자를 내리기 전 자리로 적는다: 위에서 380쯤, Game Over 글자(위에서 190까지)와 쓰러진 주인공 그림(고양이 귀가 580쯤부터) 사이.
        // 실제로는 글자를 내린 만큼(설정의 GameOverTitleTop - GameOverTitleSourceTop) 함께 내려 글자와의 간격을 지킨다.
        const float GameOverButtonY = 160f;
        // 게임 오버 글자 그림(End_GameOver_Title)이 게임 오버 그림 안에 있던 자리. 위 끝은 화면 맨 위에서 16,
        // 가로는 화면 가운데에서 오른쪽으로 7(1920x1080 기준). 글자 그림은 게임 오버 그림 1672x941 의 (297, 14)에서 1090x159 로 떼었다.
        const float GameOverTitleSourceTop = 16f;
        const float GameOverTitleX = 7f;

        bool gameOverShown;
        bool gameOverLeft;

        /// <summary>게임 오버 화면이 떠서 '메인화면으로' 단추를 기다리고 있으면 참.</summary>
        public bool IsGameOverShown => gameOverShown && endScreen != null;

        /// <summary>게임 오버 화면의 '메인화면으로' 단추.</summary>
        public void LeaveGameOver()
        {
            if (gameOverShown) gameOverLeft = true;
        }

        // 게임 오버 화면에 '메인화면으로' 단추를 얹어 띄우고, 그 단추가 눌릴 때까지 기다린다. 넘김 입력으로는 넘어가지 않는다.
        async YarnTask ShowGameOverScreen(string placeholder)
        {
            VnEndingSettings settings = endingSettings;
            Color backColor = settings != null ? settings.BackgroundColor : Color.black;
            int order = settings != null ? settings.SortingOrder : 30000;
            Sprite sprite = Find(endings, GameOverName);

            gameOverLeft = false;
            await Blackout(() =>
            {
                Sprite backdrop = settings != null ? settings.GameOverBackground : null;
                BuildEndingScreen(sprite, sprite == null ? placeholder : null, backColor, order, backdrop: backdrop);
                Sprite title = settings != null ? settings.GameOverTitle : null;
                float drop = 0f;
                if (title != null && sprite != null)
                {
                    float titleTop = settings.GameOverTitleTop;
                    AddGameOverTitle(endScreen.transform, title, sprite, titleTop);
                    drop = titleTop - GameOverTitleSourceTop;
                }
                Button button = VnMainMenu.MakeButton(endScreen.transform, GameOverButtonLabel, new Vector2(0f, GameOverButtonY - drop),
                    FadePauseSettings.Current, LeaveGameOver);
                UnityEngine.EventSystems.EventSystem events = UnityEngine.EventSystems.EventSystem.current;
                if (events != null) events.SetSelectedGameObject(button.gameObject);
            });

            gameOverShown = true;
            await YarnTask.WaitUntil(() => gameOverLeft && !PauseMenu.IsPaused && !ScreenFade.IsLoading);
            gameOverShown = false;
        }

        // 빌드 목록 0번 씬(메인화면이 뜨는 처음 씬)을 다시 연다. 그 씬이 없으면 거짓.
        bool LoadFirstScene()
        {
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            string scene = string.IsNullOrEmpty(path) ? null : Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError("VisualNovelStage: 빌드 목록 0번 씬이 없어 메인화면으로 돌아가지 못한다", this);
                return false;
            }
            ScreenFade.LoadScene(scene);
            return true;
        }

        async YarnTask ShowEndScreen(string name, string placeholder)
        {
            VnEndingSettings settings = endingSettings;
            Color backColor = settings != null ? settings.BackgroundColor : Color.black;
            float inputDelay = settings != null ? settings.InputDelay : 0.5f;
            int order = settings != null ? settings.SortingOrder : 30000;

            Sprite sprite = Find(endings, name);
            if (sprite == null)
            {
                Debug.LogWarning($"VisualNovelStage: 엔딩 '{name}'의 그림이 목록에 없어 임시 글을 띄운다", this);
            }

            VnCreditsRoll credits = null;
            await Blackout(() =>
            {
                float keepY = 0.5f;
                bool fill = settings != null && settings.TryGetFill(name, out keepY);
                BuildEndingScreen(sprite, sprite == null ? placeholder : null, backColor, order, fill, keepY);
                // 끝 자막(THE END 와 크레딧). 엔딩 화면이 서는 즉시 입력 없이 화면 왼쪽 아래 밖에서 올라와 위쪽 정한 자리에 멈춘다(VnCreditsRoll).
                FadePauseSettings fade = FadePauseSettings.Current;
                credits = VnCreditsRoll.Add(endScreen.transform, settings, VnMainMenu.TitleFont(fade != null ? fade.TitleFont : null));
            });

            // 자막이 다 제자리에 멈출 때까지(credits.Done)는 엔딩 화면을 닫는 입력을 받지 않는다(건너뛰기 없음). 그 뒤는 예전대로 넘김 키로 메인화면에 가고, 자막은 그 자리에 남는다.
            float readyAt = Time.realtimeSinceStartup + inputDelay;
            await YarnTask.WaitUntil(() =>
                (credits == null || credits.Done)
                && Time.realtimeSinceStartup >= readyAt && !PauseMenu.IsPaused && !ScreenFade.IsLoading && EndScreenPressed());
        }

        // fill이 참이면 그림이 비율을 지킨 채 화면을 띠 없이 꽉 채우고, 넘치는 쪽은 잘린다. keepY는 잘릴 때 남길 높이(1은 그림 맨 위가 화면 맨 위).
        // backdrop이 있으면 바탕색과 그림 사이에 그것을 비율을 지킨 채 화면 꽉 차게 깐다(넘치는 쪽은 가운데 기준으로 잘림).
        void BuildEndingScreen(Sprite sprite, string text, Color backColor, int order, bool fill = false, float keepY = 0.5f,
            Sprite backdrop = null)
        {
            var root = new GameObject("Ending Screen", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            endScreen = root;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = order;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image back = AddFullScreen<Image>(root.transform, "Background");
            back.color = backColor; // 아래 대화창을 가리고 누르지 못하게 한다.

            if (backdrop != null)
            {
                Image under = AddFullScreen<Image>(root.transform, "Backdrop");
                under.sprite = backdrop;
                under.raycastTarget = false;
                CoverScreen(under, backdrop, false);
            }

            if (sprite != null)
            {
                Image picture = AddFullScreen<Image>(root.transform, "Picture");
                picture.sprite = sprite;
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                if (fill && sprite.rect.height > 0f)
                {
                    // 화면을 덮을 만큼 키운다. 늘어난 만큼은 pivot을 기준으로 밖으로 나가므로, pivot.y가 1이면 맨 위가 붙고 아래가 잘린다.
                    picture.rectTransform.pivot = new Vector2(0.5f, keepY);
                    var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
                    fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
                }
            }

            if (!string.IsNullOrEmpty(text))
            {
                TextMeshProUGUI label = AddFullScreen<TextMeshProUGUI>(root.transform, "Text");
                label.text = text;
                label.fontSize = 96f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.raycastTarget = false;
            }
        }

        // 게임 오버 그림에서 떼어 낸 글자 그림을 화면 위 가운데에 그 위 끝이 top(1080 기준, 맨 위에서)에 오게 얹는다.
        // 크기는 게임 오버 그림이 화면 높이에 맞춰 커진 비율과 같게 한다.
        static void AddGameOverTitle(Transform parent, Sprite title, Sprite picture, float top)
        {
            var go = new GameObject("Title", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            float k = picture.rect.height > 0f ? 1080f / picture.rect.height : 1f;
            rect.sizeDelta = title.rect.size * k;
            rect.anchoredPosition = new Vector2(GameOverTitleX, -top);
            var image = go.AddComponent<Image>();
            image.sprite = title;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        static T AddFullScreen<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go.AddComponent<T>();
        }

        // 대사 넘김은 키보드(Space, Enter)와 패드 아래 단추로만 받는다. 마우스 클릭으로는 넘기지 않는다
        // (일시정지의 계속 단추를 누른 클릭이 대사를 넘기던 버그, 현호님 12-19 09:16).
        // 선택지를 정한 Space, Enter는 넘김으로 받지 않는다(창이 떠 있던 프레임과 그 다음 프레임, VnOptionsLook.PickKeyHeld).
        static bool AdvancePressed()
        {
            if (VnOptionsLook.PickKeyHeld) return false;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }
            Gamepad pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
        }

        // 엔딩 화면을 닫는 입력. 대사 넘김과 같은 키(Space, Enter, 패드 아래 단추)로만 닫는다. 화면 아무 데나 왼쪽 클릭으로는 닫지 않는다
        // (일시정지 계속처럼 다른 곳을 누른 클릭이 새어 넘어가지 않게, 현호님 12-19 09:25). 끝 화면의 단추는 그대로 마우스로 누른다.
        static bool EndScreenPressed() => AdvancePressed();

        // 대사창(LinePresenter) 안의 단추(Yarn의 넘김 단추 등)가 마우스 누름을 받지 않게 한다. 대사는 키보드로만 넘긴다.
        // 선택지 창(OptionsPresenter)의 칸은 VnOptionsLook이 따로 포인터를 막고 키보드로만 고르게 한다.
        static void BlockPointerAdvance(LinePresenter presenter)
        {
            foreach (Button button in presenter.GetComponentsInChildren<Button>(true))
            {
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
            }
        }

        /// <summary>Yarn은 돌려준 YarnTask가 끝날 때까지(화면이 다시 밝아질 때까지) 다음 줄로 가지 않는다.</summary>
        public async YarnTask Move(string place)
        {
            if (Find(backgrounds, place) == null)
            {
                Debug.LogWarning($"VisualNovelStage: 장소 '{place}'의 배경이 목록에 없어 옮기지 않는다", this);
                return;
            }

            int run = ++moveRun;
            _ = PlayMoveSounds(run);
            await Blackout(() =>
            {
                ClearCurrent();
                ApplyPortrait(false); // 화면이 덮인 동안이라 움직이지 않고 바로 내린다.
                SetBackground(place);
            },
            // 어두운 채 문 소리와 발소리를 기다린다. 그 사이 누르면 남은 발소리를 끊고 바로 밝게 한다.
            () => YarnTask.WaitUntil(() =>
            {
                if (moveStepsDone == run) return true;
                if (!PauseMenu.IsPaused && AdvancePressed())
                {
                    moveRun++; // 남은 발소리를 내지 않게 한다.
                    return true;
                }
                return false;
            }));
        }

        // <<move>>의 차례 번호. 누름으로 건너뛰거나 다음 <<move>>가 오면 늘어, 앞 차례의 남은 발소리가 나지 않는다.
        int moveRun;
        // 문 소리와 발소리를 다 낸 차례 번호.
        int moveStepsDone;

        async YarnTask PlayMoveSounds(int run)
        {
            try
            {
                if (moveSettings == null) return;
                if (moveSettings.Door != null)
                {
                    SoundManager.PlaySfx(moveSettings.Door);
                    await YarnTask.Delay(TimeSpan.FromSeconds(moveSettings.DoorLead));
                }

                AudioClip[] clips = moveSettings.Footsteps;
                if (clips == null || clips.Length == 0) return;
                TimeSpan interval = TimeSpan.FromSeconds(moveSettings.StepInterval);
                for (int i = 0; i < moveSettings.StepCount; i++)
                {
                    if (run != moveRun || this == null) return;
                    AudioClip clip = clips[i % clips.Length];
                    if (clip != null) SoundManager.PlaySfx(clip);
                    await YarnTask.Delay(interval);
                }
            }
            finally
            {
                if (this != null) moveStepsDone = run;
            }
        }

        /// <summary>배경 목록에서 그 이름의 그림. 없으면 null. 메인화면이 바탕 그림을 이름으로 가져갈 때 쓴다.</summary>
        public Sprite BackgroundSprite(string name)
        {
            return Find(backgrounds, name);
        }

        // 배경은 비율을 지킨 채 화면을 꽉 채우고, 넘치는 쪽(위아래 또는 양옆)은 가운데를 기준으로 잘린다.
        // 고양이 차원문 그림(FitsHeight)만 화면 높이에 맞춰 전체가 보이게 띄우고, 좌우 빈 곳은 같은 그림을 흐리고 어둡게 한 판(VnBackgroundFill)으로 채운다.
        VnBackgroundFill backgroundFill;

        /// <summary>세로로 좁은 배경의 양옆 채움. 그런 배경을 한 번도 띄우지 않았으면 null. 시험이 읽는다.</summary>
        public VnBackgroundFill BackgroundFill => backgroundFill;

        /// <summary>
        /// 화면 전환의 한 길. 화면을 검게 덮고(BlackoutSettings.CoverDuration), 덮인 동안에만 change가 배경, 초상, 대사 창을 바꾸고,
        /// whileDark가 있으면 어두운 채 그것을 기다린 뒤, 덮개를 걷는다(RevealDuration). 앞 화면과 새 화면이 섞여 보이는 틈이 없다.
        /// 퍼즐 끝처럼 화면이 이미 어두운 채 붙잡혀 있으면(ScreenFade.HoldDark) 덮지 않고 바로 바꾸며, 걷는 것은 다음 대사 줄이 뜰 때(VnSpeakerWatch의 FadeInHeld)다.
        /// 화자만 바뀌어 초상만 바뀌는 대사 줄(OnSpeaker)은 이 길을 타지 않고 바로 바꾼다. 줄마다 깜빡이지 않게 한다.
        /// </summary>
        public async YarnTask Blackout(Action change, Func<YarnTask> whileDark = null)
        {
            ScreenFade fade = ScreenFade.Instance;
            BlackoutSettings settings = BlackoutSettings.Current;
            bool held = fade.IsHeldDark;
            if (!held && !fade.IsDark) await fade.FadeOut(settings.CoverDuration);
            try
            {
                change?.Invoke();
            }
            catch (Exception exception)
            {
                // 바꾸다 실패해도 화면을 검은 채 두지 않는다.
                Debug.LogException(exception, this);
            }
            if (whileDark != null) await whileDark();
            if (held && fade.IsHeldDark) return;
            await fade.FadeIn(settings.RevealDuration);
        }

        /// <summary>
        /// &lt;&lt;background 이름&gt;&gt;. 암전(Blackout) 속에서 배경을 바꾼다. 이름이 지금 배경과 같으면 덮지 않는다.
        /// 배경을 덮지 않고 바로 바꾸는 길은 없다(SetBackground는 이 파일 안의 전환만 부른다).
        /// </summary>
        public async YarnTask ShowBackground(string name)
        {
            if (name == CurrentBackground) return;
            if (Find(backgrounds, name) == null)
            {
                Debug.LogWarning($"VisualNovelStage: 배경 '{name}'이 목록에 없다", this);
                return;
            }
            await Blackout(() => SetBackground(name));
        }

        void SetBackground(string name)
        {
            Sprite sprite = Find(backgrounds, name);
            if (sprite == null)
            {
                Debug.LogWarning($"VisualNovelStage: 배경 '{name}'이 목록에 없다", this);
                return;
            }
            if (background == null)
            {
                Debug.LogWarning($"VisualNovelStage: 배경 그림 칸이 없거나 파괴돼 '{name}'을 그리지 않는다");
                return;
            }
            background.sprite = sprite;
            background.enabled = true;
            bool fitHeight = FitsHeight(sprite.name);
            // 누끼 차원문 그림은 차원문 밖이 투명이라 가릴 띠가 없다. 옆 덮개(그림 위에 그려진다)를 끄고,
            // 화면 전체를 덮는 뒤 채움 한 장만 남겨 화면 전체가 이음매 없는 같은 흐린 채움 위에 있게 한다.
            bool cutout = fitHeight && IsCutoutPortal(sprite.name);
            // 누끼 차원문 그림이면 어두운 바탕과 흐린 채움(투명이 많아 짙은 회색 판이 된다)을 걷고,
            // 화면 전체에 원형 보라 빛(가운데 밝고 바깥으로 어두워짐)을 그림 바로 뒤에 깐다.
            ShowBackdrop(fitHeight && !cutout);
            CoverScreen(background, sprite, fitHeight);
            ShowSideCovers(fitHeight && !cutout);
            ShowPortalGlow(cutout);
            // 그려진 그림이 화면보다 좁으면(세로로 좁은 배경) 양옆 빈 곳을 같은 그림을 흐리고 어둡게 한 판으로 채운다. 다른 배경이면 걷는다.
            if (fitHeight || backgroundFill != null)
            {
                if (backgroundFill == null) backgroundFill = gameObject.AddComponent<VnBackgroundFill>();
                backgroundFill.Sync(background, fitHeight && !cutout, fitHeight ? PortalVisibleLeft : 0f, fitHeight ? PortalVisibleRight : 1f,
                    cutout ? null : leftCover, cutout ? null : rightCover);
            }
            // 고양이 차원문 그림이면 타원 거울 안에 빨려 드는 효과를 켜고, 다른 그림이면 끈다.
            PortalSuckFx.Sync(background, sprite);
            ShowSky(name);
            CurrentBackground = name;
        }

        // 누끼 차원문 그림 뒤에 화면 전체로 까는 원형 보라 빛의 가운데 색과 가장자리 색.
        // 누끼 전 그림(adaf0c9^)은 크림색 바탕이라 보라 빛이 없어, 누끼 1판(adaf0c9) 그림의 차원문 둘레 보라 바탕에서 눈으로 따왔다.
        public static readonly Color32 PortalGlowCenter = new Color32(184, 136, 208, 255);
        public static readonly Color32 PortalGlowEdge = new Color32(60, 30, 92, 255);
        RawImage portalGlow;

        /// <summary>누끼 차원문 뒤의 원형 빛. 없으면 null. 시험이 읽는다.</summary>
        public RawImage PortalGlow => portalGlow;

        void ShowPortalGlow(bool show)
        {
            if (portalGlow == null)
            {
                if (!show || background == null || background.transform.parent == null) return;
                portalGlow = AddFullScreen<RawImage>(background.transform.parent, "Portal Glow");
                portalGlow.raycastTarget = false;
                portalGlow.texture = MakePortalGlowTexture(256, 144);
                // 배경 그림 바로 뒤(어두운 바탕과 흐린 채움보다 앞)에 둔다. 만들 때 한 번만 옮긴다.
                portalGlow.transform.SetSiblingIndex(background.transform.GetSiblingIndex());
            }
            portalGlow.enabled = show;
        }

        /// <summary>화면(16:9)에 늘여 까는 원형 빛 텍스처. 화면 가운데가 PortalGlowCenter, 네 귀퉁이가 PortalGlowEdge 이고 그 사이는 부드럽게 옅어진다.</summary>
        public static Texture2D MakePortalGlowTexture(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Portal Glow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[width * height];
            const float aspect = 16f / 9f;
            float corner = Mathf.Sqrt(aspect * aspect + 1f);
            for (int y = 0; y < height; y++)
            {
                float dy = (y + 0.5f) / height * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float dx = ((x + 0.5f) / width * 2f - 1f) * aspect;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / corner));
                    pixels[y * width + x] = Color32.Lerp(PortalGlowCenter, PortalGlowEdge, t);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // 배경 목록 칸에 하늘 그림(sky)이 있으면 배경 그림 뒤에 하늘 겹을 깔아 천천히 일렁이게 하고(VnSkyLayer), 없으면 끈다.
        // 대사 중 배경 낮추기(VnPortraitBackdrop)의 막은 배경 그림의 자식이라 배경 그림과 그 뒤 하늘 겹 위에 함께 덮인다.
        VnSkyLayer skyLayer;

        void ShowSky(string name)
        {
            Sprite sky = null;
            foreach (NamedSprite entry in backgrounds)
            {
                if (entry.name == name) { sky = entry.sky; break; }
            }
            // VnSkyLayerSettings.WholeRippleBackgrounds 목록의 배경(1층 floor1)은 배경 그림 한 장 전체를 같은 셰이더와 값으로 일렁이게 한다.
            bool whole = VnSkyLayerSettings.RipplesWhole(name);
            if (sky == null && !whole && skyLayer == null) return;
            if (skyLayer == null) skyLayer = gameObject.AddComponent<VnSkyLayer>();
            skyLayer.Show(background, sky, whole);
        }

        /// <summary>
        /// 그림 이름에 CatPortal이 든 배경(고양이 차원문)은 화면 높이에 맞춰 잘리지 않게 띄운다.
        /// 그 밖의 배경은 화면을 꽉 채우고 넘치는 쪽을 자른다.
        /// </summary>
        public static bool FitsHeight(string spriteName)
        {
            return !string.IsNullOrEmpty(spriteName) && spriteName.Contains("CatPortal");
        }

        /// <summary>차원문 밖이 투명한 누끼 차원문 그림(Bg_CatPortalEnter)인가. 이 그림에서는 옆 덮개를 쓰지 않는다.</summary>
        public static bool IsCutoutPortal(string spriteName)
        {
            return spriteName == "Bg_CatPortalEnter";
        }

        // 높이에 맞춘 그림의 좌우 빈 곳에 까는 어두운 바탕. 그림 가장자리의 바탕색과 같은 색이다.
        static readonly Color BackdropColor = new Color32(32, 32, 32, 255);
        Image backdrop;

        void ShowBackdrop(bool show)
        {
            if (backdrop == null)
            {
                if (!show) return;
                backdrop = AddFullScreen<Image>(background.transform.parent, "Background Backdrop");
                backdrop.color = BackdropColor;
                backdrop.raycastTarget = false;
                backdrop.transform.SetSiblingIndex(background.transform.GetSiblingIndex());
            }
            backdrop.enabled = show;
        }

        // 고양이 차원문 그림은 화면을 찍은 그림이라 파일 안 좌우에 어두운 띠와 단추가 들어 있다.
        // 그림 너비에 대한 비율로, 이 두 값 사이(가운데 크림색 바탕)만 보이게 하고 그 밖은 어두운 바탕색 판으로 덮는다.
        public const float PortalVisibleLeft = 0.293f;
        public const float PortalVisibleRight = 0.707f;
        // 덮는 판이 그림 밖으로 뻗는 길이(그림 너비의 배수). 넓은 화면에서도 화면 끝까지 덮게 넉넉히 둔다.
        const float SideCoverReach = 10f;
        Image leftCover;
        Image rightCover;

        /// <summary>
        /// 배경 그림 칸 안에서 옆을 덮는 판의 가로 앵커(x가 왼쪽 끝, y가 오른쪽 끝. 그림 너비에 대한 비율)를 돌려준다.
        /// 왼쪽 판은 그림 밖 왼쪽에서 visibleLeft까지, 오른쪽 판은 visibleRight에서 그림 밖 오른쪽까지다.
        /// </summary>
        public static Vector2 SideCoverAnchors(bool leftSide, float visibleLeft, float visibleRight, float reach)
        {
            return leftSide ? new Vector2(-reach, visibleLeft) : new Vector2(visibleRight, 1f + reach);
        }

        // 판을 배경 그림 칸의 자식으로 두어, 그림 칸의 크기가 바뀌어도 비율대로 따라오게 한다.
        void ShowSideCovers(bool show)
        {
            if (leftCover == null)
            {
                if (!show) return;
                leftCover = AddSideCover("Background Left Cover", true);
                rightCover = AddSideCover("Background Right Cover", false);
            }
            leftCover.enabled = show;
            rightCover.enabled = show;
            // 덮개 위의 흐린 채움 판(자식)도 함께 감춘다. Image 만 끄면 자식은 그대로 그려진다.
            leftCover.gameObject.SetActive(show);
            rightCover.gameObject.SetActive(show);
        }

        Image AddSideCover(string name, bool leftSide)
        {
            Image cover = AddFullScreen<Image>(background.transform, name);
            Vector2 x = SideCoverAnchors(leftSide, PortalVisibleLeft, PortalVisibleRight, SideCoverReach);
            RectTransform rect = cover.rectTransform;
            rect.anchorMin = new Vector2(x.x, 0f);
            rect.anchorMax = new Vector2(x.y, 1f);
            cover.color = BackdropColor;
            cover.raycastTarget = false;
            return cover;
        }

        static void CoverScreen(Image image, Sprite sprite, bool fitHeight)
        {
            var fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            Rect r = sprite.rect;
            float aspect = r.height > 0f ? r.width / r.height : 16f / 9f;
            if (fitHeight)
            {
                // 위아래를 부모에 붙여 높이를 화면 높이와 같게 하고, 너비는 비율대로 따라오게 한다.
                // 맞춤 부품을 끈 동안 칸을 잡는다. 켜 둔 채로 쓰면 부품이 쥐고 있던 값으로 되돌아가 높이가 전 배경의 것으로 남는다.
                fitter.enabled = false;
                fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
                fitter.aspectRatio = aspect;
                RectTransform rect = image.rectTransform;
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                var parent = rect.parent as RectTransform;
                float height = parent != null ? parent.rect.height : 1080f;
                rect.sizeDelta = new Vector2(height * aspect, 0f);
                fitter.enabled = true;
            }
            else
            {
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = aspect;
                fitter.enabled = true;
            }
        }

        /// <summary>
        /// 대본의 화자 이름과 초상 목록의 인물 이름의 짝. 대사 줄마다 그 줄의 화자가 화면에 누가 서는지를 정하고,
        /// 여기에 짝이 없는 화자의 줄에는 아무 초상도 띄우지 않는다.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> SpeakerPortraits = new Dictionary<string, string>
        {
            { "이정", "주인공" },
            { "고양이", CatWho },
            { "고모부", RightSideWho },
        };

        // 화자가 초상 명령으로 표정을 받은 적이 없을 때의 표정.
        public const string DefaultState = "normal";

        /// <summary>화자 이름의 짝인 초상 인물 이름. 짝이 없거나 화자가 없으면 null.</summary>
        public static string PortraitOf(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return null;
            return SpeakerPortraits.TryGetValue(speaker, out string who) ? who : null;
        }

        /// <summary>마지막 대사 줄의 화자 이름. 화자가 없는 줄(지문)은 바꾸지 않는다.</summary>
        public string CurrentSpeaker { get; private set; } = "";

        // 마지막 대사 줄 뒤에 초상 명령(hide 말고)을 받은 인물. 떨림이 누구를 떨지 가르는 데 쓴다.
        string commandedWho;
        // 다음 대사 줄의 초상이 선 뒤로 미룬 떨림.
        bool shakeForNextLine;

        void ClearCurrent()
        {
            currentWho = null;
            currentState = null;
            currentSprite = null;
        }

        /// <summary>
        /// 대본의 화자 이름에서 괄호 앞 이름만 떼어 낸다. '이정(독백)'은 '이정'이 된다. 괄호가 없으면 그대로 돌려준다.
        /// 대사창 이름표와 초상을 고르는 곳(OnSpeaker)이 이 이름을 같이 쓴다. 대본의 화자 글자는 그대로 둔다.
        /// </summary>
        public static string SpeakerBaseName(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return speaker;
            int cut = speaker.IndexOfAny(new[] { '(', '（' });
            if (cut <= 0) return speaker.Trim();
            return speaker.Substring(0, cut).Trim();
        }

        /// <summary>
        /// 대사 줄이 뜰 때 그 줄의 화자 이름을 받아 화면의 초상을 정한다: 화자의 짝인 인물이 그 인물이 마지막으로 받은 표정(없으면 DefaultState)으로 서고,
        /// 다른 인물은 내린다. 짝이 없거나 그 그림이 목록에 없으면 아무 초상도 띄우지 않는다. 화자가 없는 줄은 앞 줄의 초상을 그대로 둔다.
        /// </summary>
        public void OnSpeaker(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return;
            CurrentSpeaker = speaker;
            commandedWho = null;
            string who = PortraitOf(speaker);
            string state = null;
            Sprite sprite = null;
            if (who != null)
            {
                state = lastState.TryGetValue(who, out string s) ? s : DefaultState;
                sprite = Find(portraits, who + " " + state);
                // 거대해진 고양이 배경(GiantCatBackground)에는 고양이가 이미 크게 그려져 있으니, 고양이 화자의 작은 초상은 겹쳐 띄우지 않는다.
                if (sprite == null || (who == CatWho && CurrentBackground == GiantCatBackground))
                {
                    who = null;
                    state = null;
                    sprite = null;
                }
            }
            // 그릴 인물과 표정이 그대로면 다시 그리지 않는다.
            // 다시 그리면 앞의 초상 명령이 건 움직임이 끊겨, 기쁜 고양이 명령 뒤에 고양이 줄이 오면 통통 튀지 않는다.
            if (who != currentWho || state != currentState || sprite != currentSprite)
            {
                currentWho = who;
                currentState = state;
                currentSprite = sprite;
                ApplyPortrait();
            }
            if (shakeForNextLine)
            {
                shakeForNextLine = false;
                Shake();
            }
        }

        /// <summary>
        /// 대본의 &lt;&lt;portrait 인물 표정&gt;&gt;. 그 인물의 표정만 정한다. 그 인물이 지금 서 있으면 표정을 바로 바꾸고,
        /// 아니면 그 인물이 화자인 다음 대사 줄에서 그 표정으로 선다. hide는 그 인물이 지금 서 있으면 내린다.
        /// </summary>
        public void ShowPortrait(string who, string state)
        {
            if (state == "hide")
            {
                if (who != null && who == currentWho)
                {
                    ClearCurrent();
                    ApplyPortrait();
                }
                return;
            }
            Sprite sprite = Find(portraits, who + " " + state);
            if (sprite == null)
            {
                Debug.LogWarning($"VisualNovelStage: 인물 '{who} {state}'이 목록에 없다", this);
                return;
            }
            lastState[who] = state;
            commandedWho = who;
            if (who != currentWho) return;
            currentState = state;
            currentSprite = sprite;
            hopNext = who == CatWho && state == CatHappyState;
            ApplyPortrait();
        }

        // 다음 ApplyPortrait에서 고양이를 통통 튀게 하는가. 기쁜 고양이 초상 명령이 올 때마다 한 번 튄다.
        bool hopNext;

        // 그림을 제자리에서 CatHops번 위로 튀게 하는 움직임. 튈수록 낮아지고, 끝나면 제자리다.
        Tween Hop()
        {
            return DOTween.To(() => 0f, t =>
                    portraitRect.anchoredPosition = portraitSeat + Vector2.up *
                        (CatHopHeight * Mathf.Abs(Mathf.Sin(Mathf.PI * CatHops * t)) * (1f - t)),
                    1f, CatHopTime)
                .SetEase(Ease.Linear);
        }

        void ApplyPortrait(bool animate = true)
        {
            Sprite top = currentSprite;
            string who = top == null ? null : currentWho;
            Set(face, top);
            if (portrait == null) return;

            portraitTween?.Kill();
            portraitTween = null;
            portraitRising = false;
            bool moves = animate && portraitSettings != null;
            bool entering = top != null && who != drawnWho;
            bool leaving = top == null && drawnWho != null;
            bool hop = top != null && portraitRect != null && who == CatWho
                && currentState == CatHappyState && (hopNext || entering);
            hopNext = false;
            drawnWho = who;
            if (top != null && portraitRect != null)
            {
                Vector2 seat = SeatOf(who);
                // 자리가 바뀌면 앞 자리에서 떨던 것을 멈춘다. 그대로 두면 떨림이 가로를 앞 자리로 되돌린다.
                if (seat != portraitSeat && shakeRect == portraitRect) StopShake();
                portraitSeat = seat;
                portraitRect.sizeDelta = SizeOf(who, top);
            }

            if (moves && entering && portraitSettings.FadeIn > 0f)
            {
                portrait.sprite = top;
                portrait.enabled = true;
                SetPortraitAlpha(0f);
                portraitRect.anchoredPosition = portraitSeat + Vector2.down * portraitSettings.RiseFrom;
                portraitTween = DOTween.Sequence()
                    .Join(DOTween.To(() => portrait.color.a, SetPortraitAlpha, 1f, portraitSettings.FadeIn))
                    .Join(DOTween.To(() => portraitRect.anchoredPosition, v => portraitRect.anchoredPosition = v,
                        portraitSeat, portraitSettings.FadeIn).SetEase(Ease.OutQuad))
                    .OnComplete(() => portraitRising = false)
                    .SetTarget(this);
                // 기쁜 고양이는 다 올라온 뒤 통통 튄다.
                if (hop) portraitTween.Append(Hop());
                portraitRising = true;
                return;
            }

            if (moves && leaving && portraitSettings.FadeOut > 0f && portrait.enabled)
            {
                portraitTween = DOTween.Sequence()
                    .Append(DOTween.To(() => portrait.color.a, SetPortraitAlpha, 0f, portraitSettings.FadeOut))
                    .OnComplete(() => Set(portrait, null))
                    .SetTarget(this);
                return;
            }

            Set(portrait, top);
            SetPortraitAlpha(1f);
            if (portraitRect != null) portraitRect.anchoredPosition = portraitSeat;
            // 이미 서 있던 고양이가 기뻐지면 그 자리에서 통통 튄다.
            if (hop && moves) portraitTween = DOTween.Sequence().Append(Hop()).SetTarget(this);
        }

        // 그 인물의 제자리. 점장은 왼쪽 칸을 부모(화면) 가운데로 좌우를 뒤집은 자리에서 RightSideRaise만큼 올린 곳, 그 밖은 왼쪽 칸 그대로다.
        // 고양이는 점장과 같은 가로 자리에, 그림 아래 끝을 CatBottom 높이에 둔다(칸의 기준점이 아래 끝이다).
        Vector2 SeatOf(string who)
        {
            if (who != RightSideWho && who != CatWho) return portraitHome;
            var parent = portraitRect.parent as RectTransform;
            if (parent == null) return portraitHome;
            // 왼쪽 제자리에 있을 때 칸 가운데의 가로 자리(부모 기준). 지금 자리에서 제자리까지의 차이를 뺀다.
            float homeCenterX = portraitRect.localPosition.x - (portraitRect.anchoredPosition.x - portraitHome.x)
                + portraitRect.rect.center.x * portraitRect.localScale.x;
            float mirror = 2f * (parent.rect.center.x - homeCenterX);
            if (who == CatWho) return new Vector2(portraitHome.x + mirror, CatBottom);
            return portraitHome + new Vector2(mirror, RightSideRaise);
        }

        // 그 인물의 칸 크기. 고양이는 너비 CatWidth에 그림의 비율대로의 높이(칸이 그림과 꼭 맞아 그림 아래 끝이 칸 아래 끝이다), 그 밖은 장면의 크기 그대로다.
        Vector2 SizeOf(string who, Sprite sprite)
        {
            if (who != CatWho || sprite == null) return portraitHomeSize;
            Rect r = sprite.rect;
            // 칸에 걸린 배율을 덜어 내어 화면에서 CatWidth 너비가 되게 한다.
            float scale = portraitRect != null && portraitRect.localScale.x > 0f ? portraitRect.localScale.x : 1f;
            float width = CatWidth / scale;
            return r.width > 0f ? new Vector2(width, width * r.height / r.width) : portraitHomeSize;
        }

        void SetPortraitAlpha(float alpha)
        {
            Color color = portrait.color;
            color.a = alpha;
            portrait.color = color;
        }

        static void Set(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        static Sprite Find(List<NamedSprite> list, string name)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].name == name) return list[i].sprite;
            }
            return null;
        }
    }
}
