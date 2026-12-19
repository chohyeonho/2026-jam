using BeforeJam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 메인화면. VN 씬이 열리면 대화를 바로 시작하지 않고 바탕 그림 위에 제목과 '처음부터', '이어하기', '설정' 세 단추를 띄운다.
    /// VisualNovelStage가 Awake에서 붙이고, 캔버스와 단추는 코드로 만든다(1920x1080 기준, 다른 해상도에서는 비율대로).
    /// 바탕 그림은 VisualNovelStage의 배경 목록에서 BackgroundName이라는 이름으로 가져온다. 새 그림이 오면 그 이름만 바꾸면 된다.
    /// 글꼴은 FadePauseSettings의 제목 글꼴(픽셀 한글 글꼴)을 쓴다.
    /// 마우스는 올리면 고르고 누르면 실행한다. 키보드는 위아래로 고르고 엔터나 스페이스로 실행한다.
    /// 처음부터는 DialogueRunner의 시작 노드에서, 이어하기는 VnContinue.NodeFor가 정한 노드에서 대화를 시작한다.
    /// 이어할 것이 없으면 이어하기는 흐리게 보이고, 고르지도 누르지도 못한다.
    /// 저장이 있으면(이어하기가 켜져 있으면) 처음부터는 예/아니오 확인창(PressNew, ShowConfirm)을 먼저 띄우고, 없으면 곧바로 시작한다.
    /// </summary>
    public sealed class VnMainMenu : MonoBehaviour
    {
        /// <summary>바탕 그림의 이름. VisualNovelStage의 배경 목록(대본의 background 명령이 쓰는 이름)에서 찾는다.</summary>
        public const string BackgroundName = "mainmenu";

        /// <summary>제목.</summary>
        public const string TitleText = "회오리 털 복복";

        /// <summary>메인화면에 쓰는 제목. 두 줄이고, 줄은 글 안의 줄바꿈 문자로 나눈다(자동 줄바꿈에 기대지 않는다).</summary>
        public const string TitleLines = "회오리\n털 복복";

        // 제목의 글자 크기. 두 줄이 왼쪽의 어둡게 빈 자리 안에서 끝나 그림 오른쪽의 털공 고양이와 빗을 가리지 않는 크기.
        const float TitleSize = 150f;

        // 제목과 단추의 세로 자리(설정 칸). 더 내리거나 더 띄우라 하면 이 값만 바꾼다. 1920x1080 기준.
        // TitleTopShare: 제목 칸의 위 끝이 화면 위 끝에서 떨어진 거리, 화면 높이에 대한 몫.
        // TitleToButtonsGap: 제목 칸의 아래 끝에서 '처음부터' 단추 위 끝까지, 단추 높이의 몇 배인가.
        // ButtonGapMax: 단추 사이 간격. 마지막 단추(설정)가 화면 아래 끝에서 BottomMinShare보다 가까워지면 그만큼만 줄인다.
        const float TitleTopShare = 0.10f;
        const float TitleToButtonsGap = 1.0f;
        const float ButtonGapMax = 30f;
        const float BottomMinShare = 0.08f;
        const float ReferenceHeight = 1080f;

        // 제목 글꼴. 스팀 페이지의 제목과 같은 Galmuri11 Bold. Resources의 글꼴 파일에서 실행 때 동적 TMP 글꼴을 만든다.
        // 픽셀 글꼴이라 번짐 없는 래스터로 굽는다(글꼴의 한 칸 12의 8배인 96으로 뽑는다).
        const string TitleFontResource = "Fonts/Galmuri11-Bold";
        const int TitleFontSampling = 96;

        // 제목의 자간(글자 크기의 3%, TMP 단위로는 3)과 그림자가 오른쪽 아래로 떨어진 거리(글자 크기의 약 9%).
        const float TitleSpacing = 3f;
        const float TitleShadowOffset = 14f;

        // 제목 칸(1920x1080 기준). 왼쪽 끝은 단추와 같은 140, 위 끝은 TitleTopShare로 정하고 높이는 400. 글은 칸 안에서 세로 가운데에 놓인다.
        const float LeftEdge = 140f;
        static readonly Vector2 TitlePosition = new Vector2(LeftEdge, -ReferenceHeight * TitleTopShare);
        static readonly Vector2 TitleBox = new Vector2(760f, 400f);

        // 메인화면 단추의 크기(1920x1080 기준).
        const float ButtonWidth = 460f;
        const float ButtonHeight = 110f;

        const int SortingOrder = 20000;
        const float InputDelay = 0.2f;

        // 제목과 단추 밑, 바탕 그림 위에 까는 왼쪽 어둠(1920x1080 기준의 가로 길이).
        // 왼쪽 끝에서 ShadeHoldWidth까지는 ShadeAlpha로 고르게 어둡고, 거기서 ShadeWidth까지 부드럽게 옅어져 0이 된다.
        // ShadeWidth는 그림 오른쪽의 털공 고양이 앞에서 끝난다. 두 줄 제목은 그 안쪽에서 끝난다.
        // 바탕 그림의 왼쪽이 이미 어두워서 어둠은 옅게만 덧댄다.
        const float ShadeAlpha = 0.35f;
        const float ShadeHoldWidth = 640f;
        const float ShadeWidth = 1040f;
        const int ShadeTextureWidth = 256;

        // 그림이 없을 때와 그림 뒤의 바탕색.
        static readonly Color DarkColor = new Color(0.05f, 0.03f, 0.12f, 1f);
        static readonly Color CreamColor = new Color(1f, 0.95f, 0.8f, 1f);
        // 제목의 색. 스팀 페이지의 제목과 같은 연한 라벤더(e9dcff)와 짙은 그림자(1c1433).
        // 엔딩의 끝 자막(VnCreditsRoll)도 같은 색을 쓴다.
        internal static readonly Color TitleColor = new Color32(0xE9, 0xDC, 0xFF, 0xFF);
        internal static readonly Color ShadowColor = new Color32(0x1C, 0x14, 0x33, 0xFF);

        static TMP_FontAsset titleFontAsset;
        static readonly Color SelectedFill = new Color(0.3f, 0.22f, 0.5f, 0.97f);

        DialogueRunner runner;
        GameObject root;
        Texture2D shadeTexture;
        Color buttonFill;
        float inputReadyAt;

        readonly Button[] buttons = new Button[3];
        readonly Image[] frames = new Image[3];
        readonly Image[] fills = new Image[3];
        readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];

        /// <summary>메인화면이 떠 있으면 참.</summary>
        public bool IsShown => root != null;

        /// <summary>이어하기를 누를 수 있으면 참.</summary>
        public bool CanContinue => VnContinue.HasAny() || VnChoiceSave.HasSave;

        /// <summary>단추로 시작한 노드. 아직 시작하지 않았으면 빈 글.</summary>
        public string StartedNode { get; private set; } = "";

        /// <summary>설정 창이 떠 있으면 참.</summary>
        public bool IsSettingsShown => SettingsPanel.IsOpen;

        /// <summary>'설정' 단추. 설정 창을 띄운다. 메인화면이 떠 있을 때만 듣는다.</summary>
        public void OpenSettings()
        {
            if (root == null) return;
            SettingsPanel.Open();
        }

        /// <summary>지금 고른 단추. 0은 처음부터, 1은 이어하기, 2는 설정.</summary>
        public int Selected { get; private set; }

        public void Init(DialogueRunner dialogueRunner)
        {
            runner = dialogueRunner;
            Build();
        }

        /// <summary>'처음부터' 단추.</summary>
        public void StartNew()
        {
            // 처음부터 하면 이어하기의 저장을 지운다.
            VnContinue.Clear();
            // 별똥별 숨은 완화의 진 횟수도 0으로 되돌린다. 이어하기에서는 그대로 둔다.
            BeforeJam.HairyBall.MeteorEasing.Reset();
            Begin(runner != null ? runner.startNode : null);
        }

        // ---------- '처음부터' 확인창 ----------
        // 저장이 있으면(이어하기 단추가 켜져 있으면) '처음부터'는 곧바로 시작하지 않고 예/아니오 창을 띄운다.
        // 창은 메인화면 위(정렬 20050, 설정 창 20100 아래)에 뜨고, 화면 전체를 덮는 검은 반투명 막(ConfirmDimAlpha)이 뒤를 어둡게 하고 뒤의 단추를 막는다.
        // 판은 설정 창과 같은 어두운 판(밝은 테두리, 안쪽 BoardColor), 글꼴은 메인화면 단추와 같은 FadePauseSettings의 제목 글꼴, 단추는 메인화면 단추와 같은 꼴이다.
        // 처음 골라져 있는 단추는 아니오. 키보드는 좌우와 위아래 화살표로 고르고 Enter나 Space로 누르며, Esc는 아니오와 같다.

        /// <summary>확인창의 글. 두 줄이고, 줄은 글 안의 줄바꿈 문자로 나눈다.</summary>
        public const string ConfirmText = "기존의 데이터는 초기화됩니다.\n정말 새로 시작하시겠습니까?";

        /// <summary>확인창의 단추 글.</summary>
        public const string ConfirmYesLabel = "예";
        public const string ConfirmNoLabel = "아니오";

        /// <summary>확인창에서 단추의 차례. 예가 왼쪽(0), 아니오가 오른쪽(1).</summary>
        public const int ConfirmYesIndex = 0;
        public const int ConfirmNoIndex = 1;

        /// <summary>확인창이 듣는 키. Update가 키보드를 이것으로 바꿔 ConfirmKeyPressed에 넘긴다.</summary>
        public enum ConfirmKey { Left, Right, Up, Down, Submit, Cancel }

        const int ConfirmSortingOrder = 20050;
        static readonly Color ConfirmBoardColor = new Color(0.13f, 0.11f, 0.2f, 1f);
        static readonly Vector2 ConfirmBoardSize = new Vector2(1000f, 460f);
        const float ConfirmButtonWidth = 360f;
        const float ConfirmTextSize = 52f;
        // 확인창이 떠 있는 동안 창 뒤 화면 전체를 덮는 검은 막의 불투명도.
        const float ConfirmDimAlpha = 0.6f;

        GameObject confirmRoot;
        readonly Button[] confirmButtons = new Button[2];
        readonly Image[] confirmFrames = new Image[2];
        readonly Image[] confirmFills = new Image[2];
        readonly TextMeshProUGUI[] confirmLabels = new TextMeshProUGUI[2];

        /// <summary>'처음부터' 확인창이 떠 있으면 참.</summary>
        public bool IsConfirmShown => confirmRoot != null;

        /// <summary>확인창에서 지금 고른 단추. 0은 예, 1은 아니오.</summary>
        public int ConfirmSelected { get; private set; } = ConfirmNoIndex;

        /// <summary>
        /// 메인화면의 '처음부터' 단추(마우스와 키보드 모두). 저장이 있으면(이어하기 단추가 켜져 있으면) 확인창을 띄우고,
        /// 없으면 창 없이 곧바로 StartNew로 시작한다. 이어하기가 켜지는 조건은 이어하기 단추가 쓰는 것을 그대로 읽는다.
        /// </summary>
        public void PressNew()
        {
            if (root == null || IsConfirmShown) return;
            bool hasSave = buttons[1] != null ? buttons[1].interactable : CanContinue;
            if (hasSave) ShowConfirm();
            else StartNew();
        }

        /// <summary>확인창의 '예'. 창을 닫고 지금의 '처음부터'처럼 저장을 모두 지우고 처음부터 시작한다.</summary>
        public void ConfirmYes()
        {
            if (!IsConfirmShown) return;
            CloseConfirm();
            StartNew();
        }

        /// <summary>확인창의 '아니오'. 창만 닫고 메인화면은 그대로 둔다. 저장도 그대로다.</summary>
        public void ConfirmNo()
        {
            if (!IsConfirmShown) return;
            CloseConfirm();
        }

        /// <summary>확인창의 단추를 고른다.</summary>
        public void SelectConfirm(int index)
        {
            if (!IsConfirmShown || index < 0 || index >= confirmButtons.Length) return;
            ConfirmSelected = index;
            RefreshConfirm();
        }

        /// <summary>확인창에 키 하나를 넘긴다. 왼쪽과 위는 앞 단추(예), 오른쪽과 아래는 뒤 단추(아니오), Submit은 고른 단추를 누르고, Cancel(Esc)은 아니오다.</summary>
        public void ConfirmKeyPressed(ConfirmKey key)
        {
            if (!IsConfirmShown) return;
            switch (key)
            {
                case ConfirmKey.Left:
                case ConfirmKey.Up:
                    SelectConfirm(Mathf.Max(0, ConfirmSelected - 1));
                    break;
                case ConfirmKey.Right:
                case ConfirmKey.Down:
                    SelectConfirm(Mathf.Min(confirmButtons.Length - 1, ConfirmSelected + 1));
                    break;
                case ConfirmKey.Submit:
                    SoundManager.PlayUiClick();
                    if (ConfirmSelected == ConfirmYesIndex) ConfirmYes();
                    else ConfirmNo();
                    break;
                case ConfirmKey.Cancel:
                    SoundManager.PlayUiClick();
                    ConfirmNo();
                    break;
            }
        }

        void UpdateConfirm()
        {
            if (ScreenFade.IsLoading || IsSettingsShown) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                // Esc는 일시정지(PauseMenu)도 듣고, 그쪽이 이 Update보다 먼저 연다. 창이 떠 있을 때의 Esc는 아니오이므로 그 누름에 열린 일시정지는 다시 닫는다.
                if (PauseMenu.IsPaused) PauseMenu.SetPaused(false);
                ConfirmKeyPressed(ConfirmKey.Cancel);
                inputReadyAt = Time.realtimeSinceStartup + InputDelay;
                return;
            }
            if (Time.realtimeSinceStartup < inputReadyAt || PauseMenu.IsPaused) return;

            if (keyboard.leftArrowKey.wasPressedThisFrame) ConfirmKeyPressed(ConfirmKey.Left);
            else if (keyboard.rightArrowKey.wasPressedThisFrame) ConfirmKeyPressed(ConfirmKey.Right);
            else if (keyboard.upArrowKey.wasPressedThisFrame) ConfirmKeyPressed(ConfirmKey.Up);
            else if (keyboard.downArrowKey.wasPressedThisFrame) ConfirmKeyPressed(ConfirmKey.Down);
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                     || keyboard.spaceKey.wasPressedThisFrame)
            {
                // Alt+Enter 는 전체 화면 단축키라 단추를 누른 것으로 치지 않는다(메인화면 단추와 같다).
                if (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed) return;
                ConfirmKeyPressed(ConfirmKey.Submit);
                // 창이 닫힌 그 누름이 뒤의 메인화면 단추를 다시 누르지 않게 잠깐 쉰다.
                inputReadyAt = Time.realtimeSinceStartup + InputDelay;
            }
        }

        void ShowConfirm()
        {
            FadePauseSettings settings = FadePauseSettings.Current;
            TMP_FontAsset font = settings != null ? settings.TitleFont : null;

            confirmRoot = new GameObject("New Game Confirm", typeof(RectTransform));
            confirmRoot.transform.SetParent(root.transform, false);
            Stretch((RectTransform)confirmRoot.transform);
            var canvas = confirmRoot.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = ConfirmSortingOrder;
            confirmRoot.AddComponent<GraphicRaycaster>();

            // 화면 전체를 덮는 검은 반투명 막. 창의 첫 자식이라 판보다 먼저(밑에) 그려지고, 창의 캔버스(정렬 20050)가 메인화면 위라
            // 배경, 제목, 메뉴 단추를 모두 어둡게 덮는다. 뒤의 메인화면 단추를 누르거나 고르지 못하게 막기도 한다(설정 창과 같다).
            // 창(confirmRoot)의 자식이라 창이 닫힐 때(CloseConfirm) 같이 사라진다.
            var blockGo = new GameObject("Block", typeof(RectTransform));
            blockGo.transform.SetParent(confirmRoot.transform, false);
            Stretch((RectTransform)blockGo.transform);
            var block = blockGo.AddComponent<Image>();
            block.color = new Color(0f, 0f, 0f, ConfirmDimAlpha);
            block.raycastTarget = true;

            // 화면 가운데의 어두운 판. 밝은 테두리 안에 BoardColor(설정 창과 같은 색).
            var boardGo = new GameObject("Board", typeof(RectTransform));
            boardGo.transform.SetParent(confirmRoot.transform, false);
            var board = (RectTransform)boardGo.transform;
            board.anchorMin = new Vector2(0.5f, 0.5f);
            board.anchorMax = new Vector2(0.5f, 0.5f);
            board.pivot = new Vector2(0.5f, 0.5f);
            board.anchoredPosition = Vector2.zero;
            board.sizeDelta = ConfirmBoardSize;
            boardGo.AddComponent<Image>().color = Color.Lerp(ConfirmBoardColor, CreamColor, 0.6f);
            var innerGo = new GameObject("Inner", typeof(RectTransform));
            innerGo.transform.SetParent(board, false);
            var inner = (RectTransform)innerGo.transform;
            Stretch(inner);
            inner.offsetMin = new Vector2(5f, 5f);
            inner.offsetMax = new Vector2(-5f, -5f);
            var innerImage = innerGo.AddComponent<Image>();
            innerImage.color = ConfirmBoardColor;
            innerImage.raycastTarget = false;

            // 두 줄 글. 판의 위쪽에 가운데 맞춤.
            MakeText(board, "Message", ConfirmText, font, ConfirmTextSize, CreamColor,
                new Vector2(40f, -50f), new Vector2(ConfirmBoardSize.x - 80f, 200f), TextAlignmentOptions.Center);

            // 단추 둘: 예(왼쪽), 아니오(오른쪽). 판의 아래쪽에 나란히.
            float gap = 60f;
            float left = (ConfirmBoardSize.x - 2f * ConfirmButtonWidth - gap) / 2f;
            float top = -(ConfirmBoardSize.y - 60f - ButtonHeight);
            MakeConfirmButton(board, ConfirmYesIndex, ConfirmYesLabel, new Vector2(left, top), font, ConfirmYes);
            MakeConfirmButton(board, ConfirmNoIndex, ConfirmNoLabel, new Vector2(left + ConfirmButtonWidth + gap, top), font, ConfirmNo);

            ConfirmSelected = ConfirmNoIndex;
            RefreshConfirm();
            inputReadyAt = Time.realtimeSinceStartup + InputDelay;
        }

        void CloseConfirm()
        {
            if (confirmRoot == null) return;
            Destroy(confirmRoot);
            confirmRoot = null;
            for (int i = 0; i < confirmButtons.Length; i++)
            {
                confirmButtons[i] = null;
                confirmFrames[i] = null;
                confirmFills[i] = null;
                confirmLabels[i] = null;
            }
            ConfirmSelected = ConfirmNoIndex;
        }

        void RefreshConfirm()
        {
            for (int i = 0; i < confirmButtons.Length; i++)
            {
                if (confirmButtons[i] == null) continue;
                bool chosen = i == ConfirmSelected;
                confirmFrames[i].color = chosen ? CreamColor : WithAlpha(CreamColor, 0.45f);
                confirmFills[i].color = chosen ? SelectedFill : buttonFill;
                confirmLabels[i].color = chosen ? Color.white : WithAlpha(CreamColor, 0.8f);
            }
        }

        // 메인화면 단추(MakeButton)와 같은 꼴: 밝은 테두리 안의 어두운 바탕, 가운데 글. 마우스를 올리면 고르고 누르면 실행한다.
        void MakeConfirmButton(RectTransform board, int index, string label, Vector2 position, TMP_FontAsset font, UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(board, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(ConfirmButtonWidth, ButtonHeight);

            var frame = go.AddComponent<Image>();

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(go.transform, false);
            var fillRect = (RectTransform)fillGo.transform;
            Stretch(fillRect);
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            var fill = fillGo.AddComponent<Image>();
            fill.raycastTarget = false;

            var button = go.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(SoundManager.PlayUiClick);
            button.onClick.AddListener(onClick);

            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => SelectConfirm(index));
            trigger.triggers.Add(enter);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = label;
            text.fontSize = 60f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            confirmButtons[index] = button;
            confirmFrames[index] = frame;
            confirmFills[index] = fill;
            confirmLabels[index] = text;
        }

        /// <summary>
        /// '이어하기' 단추. 일시정지의 '메인화면'으로 나간 그 자리가 있으면 그 자리(변수, 배경, 인물, 배경음을 되살리고 그 노드)에서,
        /// 없으면 진행값이 정한 노드에서 시작한다. 이어할 것이 없으면 단추가 꺼져 있고 아무것도 하지 않는다.
        /// </summary>
        public void Continue()
        {
            // 이어하기 저장점(메인화면으로 나간 그 줄, 또는 선택지)이 있으면 그것이 더 나중 것이다(진행 저장이 적힐 때 지워진다).
            // 그 노드를 빨리 넘겨 그 줄이나 그 선택지 화면에서 멈춘다. 대본에 없는 노드가 적혀 있으면(대본이 바뀌었다) 버리고 진행값으로 간다.
            VnChoicePoint choice = VnChoiceSave.Load();
            if (choice != null && root != null && runner != null && (runner.Dialogue == null || !runner.Dialogue.NodeExists(choice.node)))
            {
                VnChoiceSave.Clear();
                choice = null;
            }
            // 미니게임을 깼거나 엔딩을 본 뒤면 리본 선택지에 적힌 저장점만 쓴다. 다른 노드(처음 가게 앞 등)에 적힌 저장점은 두고 쓰지 않으며,
            // 진행값의 노드(ContinueBeforeBranch, 차원문 배경의 리본 물음)로 간다(현호님 12-19 11:24).
            if (choice != null && !VnContinue.FitsProgress(choice.node, VnContinue.Load())) choice = null;
            if (choice != null && root != null && runner != null)
            {
                VnChoiceWatch watch = GetComponent<VnChoiceWatch>();
                if (watch != null && watch.BeginReplay(choice))
                {
                    SoundManager.PlayVnDefaultBgm();
                    Begin(choice.node);
                    return;
                }
            }
            // 미니게임에 닿고 못 깼으면(게임 오버 뒤) 미니게임으로 들어가는 명령 바로 앞 대사 줄의 자리로 간다.
            // 그 노드를 빨리 넘겨 그 줄에서 멈추고 배경, 초상, 배경음을 그때대로 놓는다. 그 줄을 넘기면 미니게임이 다시 열린다.
            // 자리가 없거나 대본에 없는 노드면 진행값이 정한 노드(미니게임 진입 직전 대목의 첫 줄)로 간다.
            VnChoicePoint beforeMinigame = VnContinue.SpotFor(VnContinue.Load());
            if (beforeMinigame != null && root != null && runner != null && runner.Dialogue != null && runner.Dialogue.NodeExists(beforeMinigame.node))
            {
                VnChoiceWatch replay = GetComponent<VnChoiceWatch>();
                if (replay != null && replay.BeginReplay(beforeMinigame))
                {
                    SoundManager.PlayVnDefaultBgm();
                    Begin(beforeMinigame.node);
                    return;
                }
            }
            string node = VnContinue.NodeFor(VnContinue.Load());
            if (root != null && runner != null && !string.IsNullOrEmpty(node)) SoundManager.PlayVnDefaultBgm();
            Begin(node);
        }

        /// <summary>단추를 고른다. 누를 수 없는 단추는 고르지 않는다.</summary>
        public void Select(int index)
        {
            if (root == null || index < 0 || index >= buttons.Length) return;
            if (buttons[index] == null || !buttons[index].interactable) return;
            Selected = index;
            Refresh();
        }

        void Begin(string node)
        {
            if (root == null || runner == null || string.IsNullOrEmpty(node)) return;
            Destroy(root);
            root = null;
            DropShade();
            StartedNode = node;
            runner.StartDialogue(node);
        }

        void OnDestroy()
        {
            DropShade();
        }

        void DropShade()
        {
            if (shadeTexture == null) return;
            Destroy(shadeTexture);
            shadeTexture = null;
        }

        // 왼쪽이 짙고 오른쪽으로 투명해지는 가로 한 줄 텍스처.
        Texture2D MakeShade()
        {
            shadeTexture = new Texture2D(ShadeTextureWidth, 1, TextureFormat.RGBA32, false);
            shadeTexture.wrapMode = TextureWrapMode.Clamp;
            shadeTexture.filterMode = FilterMode.Bilinear;
            shadeTexture.hideFlags = HideFlags.DontSave;
            for (int x = 0; x < ShadeTextureWidth; x++)
            {
                float at = x / (float)(ShadeTextureWidth - 1) * ShadeWidth;
                float fade = Mathf.Clamp01((at - ShadeHoldWidth) / (ShadeWidth - ShadeHoldWidth));
                shadeTexture.SetPixel(x, 0, WithAlpha(DarkColor, ShadeAlpha * (1f - Mathf.SmoothStep(0f, 1f, fade))));
            }
            shadeTexture.Apply();
            return shadeTexture;
        }

        void Update()
        {
            if (root == null) return;
            if (IsConfirmShown)
            {
                UpdateConfirm();
                return;
            }
            if (Time.realtimeSinceStartup < inputReadyAt || PauseMenu.IsPaused || ScreenFade.IsLoading || IsSettingsShown) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                Step(-1);
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                Step(1);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                     || keyboard.spaceKey.wasPressedThisFrame)
            {
                // Alt+Enter 는 전체 화면 단축키라 단추를 누른 것으로 치지 않는다.
                if (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed) return;
                SoundManager.PlayUiClick();
                if (Selected == 0) PressNew();
                else if (Selected == 2) OpenSettings();
                else Continue();
            }
        }

        // 그 방향으로 누를 수 있는 다음 단추를 고른다. 없으면 그대로 둔다.
        void Step(int direction)
        {
            for (int i = Selected + direction; i >= 0 && i < buttons.Length; i += direction)
            {
                if (buttons[i] != null && buttons[i].interactable)
                {
                    Select(i);
                    return;
                }
            }
        }

        void Refresh()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                bool usable = buttons[i].interactable;
                bool chosen = usable && i == Selected;
                frames[i].color = chosen ? CreamColor : WithAlpha(CreamColor, usable ? 0.45f : 0.18f);
                fills[i].color = chosen ? SelectedFill : buttonFill;
                labels[i].color = chosen ? Color.white : WithAlpha(CreamColor, usable ? 0.8f : 0.3f);
            }
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        void Build()
        {
            FadePauseSettings settings = FadePauseSettings.Current;
            TMP_FontAsset font = settings != null ? settings.TitleFont : null;
            buttonFill = settings != null ? settings.ButtonColor : new Color(0.15f, 0.15f, 0.2f, 0.95f);

            root = new GameObject("Main Menu", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            // 아래 대화창을 가리고 누르지 못하게 하는 바탕. 그림이 없으면 이 색만 보인다.
            var backGo = new GameObject("Background", typeof(RectTransform));
            backGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)backGo.transform);
            var back = backGo.AddComponent<Image>();
            back.color = DarkColor;

            // 바탕 그림. 비율을 지킨 채 화면을 꽉 채우고, 넘치는 쪽은 가운데를 기준으로 잘린다.
            // 그림이 이미 밤이라 그림 전체를 어둡게 덮지는 않는다.
            Sprite picture = FindPicture();
            if (picture != null)
            {
                var pictureGo = new GameObject("Picture", typeof(RectTransform));
                pictureGo.transform.SetParent(root.transform, false);
                Stretch((RectTransform)pictureGo.transform);
                var image = pictureGo.AddComponent<Image>();
                image.sprite = picture;
                image.color = Color.white;
                image.raycastTarget = false;
                var fitter = pictureGo.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = picture.rect.height > 0f ? picture.rect.width / picture.rect.height : 16f / 9f;
            }

            // 왼쪽 어둠. 그림 위, 제목과 단추 밑. 제목의 끝 글자가 밝은 선반 위에서도 읽히게 제목 너비까지 덮는다.
            var shadeGo = new GameObject("Left Shade", typeof(RectTransform));
            shadeGo.transform.SetParent(root.transform, false);
            var shadeRect = (RectTransform)shadeGo.transform;
            shadeRect.anchorMin = new Vector2(0f, 0f);
            shadeRect.anchorMax = new Vector2(0f, 1f);
            shadeRect.pivot = new Vector2(0f, 0.5f);
            shadeRect.anchoredPosition = Vector2.zero;
            shadeRect.sizeDelta = new Vector2(ShadeWidth, 0f);
            var shade = shadeGo.AddComponent<RawImage>();
            shade.texture = MakeShade();
            shade.color = Color.white;
            shade.raycastTarget = false;

            // 제목. 번짐 없는 짙은 그림자 위에 연한 라벤더색의 굵은 픽셀 글자.
            TMP_FontAsset titleFont = TitleFont(font);
            MakeText(root.transform, "Title Shadow", TitleLines, titleFont, TitleSize, ShadowColor,
                TitlePosition + new Vector2(TitleShadowOffset, -TitleShadowOffset), TitleBox, TextAlignmentOptions.Left)
                .characterSpacing = TitleSpacing;
            MakeText(root.transform, "Title", TitleLines, titleFont, TitleSize, TitleColor,
                TitlePosition, TitleBox, TextAlignmentOptions.Left)
                .characterSpacing = TitleSpacing;

            // 단추 묶음은 제목 칸 아래 끝에서 단추 높이의 TitleToButtonsGap배를 띄우고 시작한다.
            // 단추 사이는 ButtonGapMax이되, 마지막 단추가 화면 아래 끝에서 BottomMinShare만큼 떨어지지 못하면 그만큼만 줄인다.
            float firstTop = -TitlePosition.y + TitleBox.y + ButtonHeight * TitleToButtonsGap;
            float lastBottomLimit = ReferenceHeight * (1f - BottomMinShare);
            float buttonGap = Mathf.Clamp(Mathf.Floor((lastBottomLimit - firstTop - 3f * ButtonHeight) / 2f), 0f, ButtonGapMax);
            float pitch = ButtonHeight + buttonGap;
            MakeButton(0, "처음부터", new Vector2(LeftEdge, -firstTop), font, PressNew);
            MakeButton(1, "이어하기", new Vector2(LeftEdge, -(firstTop + pitch)), font, Continue);
            buttons[1].interactable = CanContinue;
            MakeButton(2, "설정", new Vector2(LeftEdge, -(firstTop + 2f * pitch)), font, OpenSettings);

            Selected = 0;
            Refresh();
            inputReadyAt = Time.realtimeSinceStartup + InputDelay;
        }

        // 게임 오버 화면의 '메인화면으로' 단추는 이것으로 만든다(VisualNovelStage). 화면 가운데에서 자리를 잰다.
        internal static Button MakeButton(Transform parent, string label, Vector2 position, FadePauseSettings settings, UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(480f, 110f);

            var background = go.AddComponent<Image>();
            background.color = settings != null ? settings.ButtonColor : new Color(0.2f, 0.2f, 0.2f, 1f);

            var button = go.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(SoundManager.PlayUiClick);
            button.onClick.AddListener(onClick);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (settings != null && settings.TitleFont != null)
            {
                text.font = settings.TitleFont;
            }
            text.text = label;
            text.fontSize = 60f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            return button;
        }

        // 제목 글꼴을 한 번 만들어 두고 쓴다. 글꼴 파일이 없으면 받은 글꼴(단추 글꼴)을 그대로 쓴다. 엔딩의 끝 자막(VnCreditsRoll)도 이 글꼴을 쓴다.
        internal static TMP_FontAsset TitleFont(TMP_FontAsset fallback)
        {
            if (titleFontAsset != null) return titleFontAsset;
            Font source = Resources.Load<Font>(TitleFontResource);
            if (source == null) return fallback;
            titleFontAsset = TMP_FontAsset.CreateFontAsset(source, TitleFontSampling, 6,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.RASTER, 1024, 1024, AtlasPopulationMode.Dynamic);
            if (titleFontAsset == null) return fallback;
            titleFontAsset.name = "Galmuri11-Bold Raster";
            return titleFontAsset;
        }

        Sprite FindPicture()
        {
            VisualNovelStage stage = GetComponent<VisualNovelStage>();
            if (stage == null) stage = FindFirstObjectByType<VisualNovelStage>();
            return stage != null ? stage.BackgroundSprite(BackgroundName) : null;
        }

        // 자리는 화면 왼쪽 위에서 잰다(오른쪽으로 +x, 아래로 -y).
        static TextMeshProUGUI MakeText(Transform parent, string name, string content, TMP_FontAsset font, float size,
            Color color, Vector2 position, Vector2 area, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = area;
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        void MakeButton(int index, string label, Vector2 position, TMP_FontAsset font, UnityAction onClick)
        {
            // 테두리(바깥 칸)와 그 안의 바탕(안쪽 칸). 대사 창처럼 어두운 칸에 밝은 테두리를 두른다.
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);

            var frame = go.AddComponent<Image>();

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(go.transform, false);
            var fillRect = (RectTransform)fillGo.transform;
            Stretch(fillRect);
            fillRect.offsetMin = new Vector2(5f, 5f);
            fillRect.offsetMax = new Vector2(-5f, -5f);
            var fill = fillGo.AddComponent<Image>();
            fill.raycastTarget = false;

            var button = go.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(SoundManager.PlayUiClick);
            button.onClick.AddListener(onClick);

            // 마우스를 올리면 고른다.
            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => Select(index));
            trigger.triggers.Add(enter);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = label;
            text.fontSize = 60f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            buttons[index] = button;
            frames[index] = frame;
            fills[index] = fill;
            labels[index] = text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
