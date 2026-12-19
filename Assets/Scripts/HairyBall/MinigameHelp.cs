// 털 빗기 미니게임 화면으로 바뀐 뒤, 화면 아래 대사창 자리에 화자 이름표 없는 대화창으로 조작 안내(MinigameHelpSettings의 글)를 띄운다.
// 대화창은 게임 대사창(VN 씬의 Yarn LinePresenter가 든 창)을 그대로 본떠 만든 사본이라 바탕, 테두리, 넘김 표시, 글꼴, 글씨 크기, 배율이 같다.
// 사본에서는 Yarn과 우리 스크립트를 떼어 대본과 VN 대화가 움직이지 않고, 이름표만 숨긴다. 미니게임 씬을 혼자 열어 대사창이 없으면 같은 자리에 단순한 판을 띄운다.
// 들어올 때마다(게임 오버 뒤 이어하기로 다시 열릴 때도 씬이 새로 열리니) 띄운다. Space, Enter 한 번에 다음 화면(마우스 클릭으로는 넘기지 않는다), 마지막 화면을 넘기면 닫힌다.
// 떠 있는 동안과 닫은 그 프레임, 닫은 클릭을 놓을 때까지는 붓(HairyBallBrush.HelpBlocked)이 빗지 않는다. 시간 제한(PlayerHealth)은 안내를 닫은 그 순간(Dismissed)부터
// 흐른다(빗질을 기다리지 않는다). 띄운 순간 이미 눌려 있던 입력(미니게임으로 넘어온 클릭)은 한 번 놓인 뒤에야 넘김으로 받는다.
// 떠 있는 동안은 미니게임의 마우스 입력을 모두 막는다(BlocksMouse): 빗기와 꼬리 당기기(왼쪽 끌기), 돌리기(오른쪽 끌기), 빗이 마우스를 따라오기, 꼬리 빛의 올림 반응. 각 입력 코드가 이 값 하나를 본다.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.HairyBall
{
    public class MinigameHelp : MonoBehaviour
    {
        // 미니게임 화면의 다른 글(시간 막대, 진행률)과 빗 커서(CombBootstrap, 500) 위에 그린다. 같은 500이면 빗이 글을 가렸다.
        const int SortingOrder = 510;
        // 대사창을 못 찾았을 때 띄우는 판. 기준 해상도 1920x1080의 픽셀이다.
        static readonly Vector2 PlainSize = new Vector2(1400f, 240f);
        const float PlainBottom = 40f;
        const float PlainFontSize = 38f;
        static readonly Color PlainColor = new Color32(0x30, 0x1F, 0x32, 0xE6);
        static readonly Color PlainTextColor = new Color32(0xFF, 0xF2, 0xCE, 0xFF);
        // 장마다 두 줄. 창은 본뜬 대사창 하나를 모든 장이 같이 쓰므로 장을 넘겨도 크기가 그대로다.

        HairyBallBrush brush;
        string[] pages;
        int page;
        GameObject root;
        TMP_Text body;
        bool shownOnce;
        // 띄운 뒤 넘김 입력이 한 번이라도 모두 놓였는지. 놓이기 전의 눌림은 넘김으로 받지 않는다.
        bool armed;
        // 닫은 뒤, 닫은 클릭을 놓을 때까지 붓을 막는 중인지.
        bool releaseAfterClose;
        int closedFrame = -1;
        // 본떠 온 글의 본디 글자 크기와 줄바꿈.
        float baseFontSize;
        bool baseAutoSizing;
        float baseFontSizeMin;
        float baseFontSizeMax;
        TextWrappingModes baseWrapping;
        // 모든 장이 같이 쓰는 글자 크기(ChoosePageFontSize). 장마다 글자 크기가 달라지지 않게 한다.
        float pageFontSize;

        // 지금 떠 있는 안내. 미니게임의 마우스 입력 코드들이 BlocksMouse로 이것을 본다.
        static MinigameHelp shown;

        /// <summary>조작 안내가 떠 있는 동안 true. 이 동안 미니게임은 마우스 입력을 모두 받지 않는다: 왼쪽 끌기(빗기, 꼬리 당기기), 오른쪽 끌기(돌리기), 마우스를 올렸을 때 반응(빗이 따라오기, 꼬리 빛). 키로 닫은 뒤부터 받는다.</summary>
        public static bool BlocksMouse => shown != null && shown.root != null;

        /// <summary>안내가 떠 있는지.</summary>
        public bool IsShowing => root != null;
        /// <summary>띄운 안내를 닫았는지(띄울 글이 없었으면 처음부터 true). 시간 제한(PlayerHealth)은 이것이 true가 된 순간부터 흐른다.</summary>
        public bool Dismissed => shownOnce && root == null;
        /// <summary>지금 보이는 화면 번호(0부터).</summary>
        public int Page => page;
        /// <summary>지금 대화창에 든 글. 떠 있지 않으면 빈 글.</summary>
        public string ShownText => body != null ? body.text : "";
        /// <summary>게임 대사창을 본떠 띄웠으면 true, 대사창이 없어 단순한 판을 띄웠으면 false.</summary>
        public bool UsesDialogueBox { get; private set; }

        /// <summary>host(미니게임 씬의 오브젝트)에 안내를 붙이고, 처음 붙을 때 띄운다. hudRoot는 대사창이 없을 때 판의 글꼴을 빌릴 곳이다.</summary>
        public static MinigameHelp Attach(GameObject host, HairyBallBrush brush, Transform hudRoot)
        {
            if (host == null) return null;
            MinigameHelp help = host.GetComponent<MinigameHelp>();
            if (help == null) help = host.AddComponent<MinigameHelp>();
            help.brush = brush;
            if (!help.shownOnce)
            {
                help.shownOnce = true;
                help.Show(hudRoot);
            }
            return help;
        }

        /// <summary>안내를 한 화면 넘긴다. 마지막 화면이면 닫는다. 넘김 입력과 같은 길이고, 시험도 이것으로 넘긴다.</summary>
        public void Advance()
        {
            if (root == null) return;
            page++;
            if (page < pages.Length) ShowPage();
            else Close();
        }

        void Show(Transform hudRoot)
        {
            pages = MinigameHelpSettings.Current.Pages;
            if (pages == null || pages.Length == 0) return;

            // 미니게임 씬의 오브젝트 아래에 두어, 씬이 닫히면 같이 사라진다.
            root = new GameObject("MinigameHelp", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            LinePresenter source = FindLinePresenter();
            UsesDialogueBox = source != null && TryCopyBox(source, scaler);
            if (!UsesDialogueBox) BuildPlain(hudRoot);

            RememberBodyStyle();
            ChoosePageFontSize();
            page = 0;
            armed = false;
            ShowPage();
            shown = this;
            if (brush != null) brush.HelpBlocked = true;
        }

        void ShowPage()
        {
            if (body == null) return;
            body.maxVisibleCharacters = int.MaxValue;
            // 모든 장이 같은 글자 크기와 본떠 온 대사창의 줄바꿈으로 뜬다. 자동 크기 맞춤은 끄고, 고른 크기 하나를 쓴다.
            body.enableAutoSizing = false;
            body.fontSizeMin = baseFontSizeMin;
            body.fontSizeMax = baseFontSizeMax;
            body.textWrappingMode = baseWrapping;
            body.fontSize = pageFontSize;
            body.text = pages[page];
        }

        // 모든 장이 같이 쓸 글자 크기를 고른다. 본떠 온 글이 자동 크기 맞춤이 아니면 본디 크기 그대로,
        // 자동 크기 맞춤이면 장마다 창에 맞춘 크기 가운데 가장 작은 것(모든 장이 창에 드는 크기)이다.
        void ChoosePageFontSize()
        {
            pageFontSize = baseFontSize;
            if (body == null || !baseAutoSizing || pages == null) return;
            float smallest = float.MaxValue;
            foreach (string text in pages)
            {
                body.enableAutoSizing = true;
                body.fontSizeMin = baseFontSizeMin;
                body.fontSizeMax = baseFontSizeMax;
                body.textWrappingMode = baseWrapping;
                body.text = text ?? "";
                body.ForceMeshUpdate(true, true);
                smallest = Mathf.Min(smallest, body.fontSize);
            }
            if (smallest < float.MaxValue && smallest > 0f) pageFontSize = smallest;
        }

        // 대사창(또는 단순한 판)에서 받은 글자 크기와 줄바꿈을 적어 둔다. 모든 장이 이것을 쓴다.
        void RememberBodyStyle()
        {
            if (body == null) return;
            baseFontSize = body.fontSize;
            baseAutoSizing = body.enableAutoSizing;
            baseFontSizeMin = body.fontSizeMin;
            baseFontSizeMax = body.fontSizeMax;
            baseWrapping = body.textWrappingMode;
        }

        void Close()
        {
            if (root != null) Destroy(root);
            root = null;
            body = null;
            if (shown == this) shown = null;
            closedFrame = Time.frameCount;
            releaseAfterClose = true;
            if (brush != null) brush.HelpBlocked = true;
        }

        void OnDestroy()
        {
            if (shown == this) shown = null;
        }

        void Update()
        {
            if (root != null)
            {
                if (brush != null) brush.HelpBlocked = true;
                if (!armed)
                {
                    if (!PressHeld()) armed = true;
                    return;
                }
                if (PressedThisFrame()) Advance();
                return;
            }
            if (!releaseAfterClose) return;
            // 닫은 그 프레임과, 닫은 클릭이 눌린 채인 동안은 빗질로 세지 않는다.
            Mouse mouse = Mouse.current;
            if (Time.frameCount == closedFrame || (mouse != null && mouse.leftButton.isPressed)) return;
            releaseAfterClose = false;
            if (brush != null) brush.HelpBlocked = false;
        }

        // 안내는 대사와 같이 키보드(Space, Enter)로만 넘긴다. 마우스 클릭으로는 넘기지 않는다.
        static bool PressHeld()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed);
        }

        static bool PressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
        }

        // 열린 씬들에서 게임 대사창(이름표와 대사 글이 다 있는 LinePresenter)을 찾는다. 켜진 것을 먼저 고른다.
        static LinePresenter FindLinePresenter()
        {
            LinePresenter best = null;
            foreach (LinePresenter presenter in FindObjectsByType<LinePresenter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (presenter == null || presenter.lineText == null) continue;
                if (best == null || (!best.isActiveAndEnabled && presenter.isActiveAndEnabled)) best = presenter;
            }
            return best;
        }

        // 대사창의 가장 바깥 칸(캔버스 바로 아래, 대사 글이 든 칸)을 본떠 root에 넣는다. 캔버스 맞춤 값도 같게 한다.
        bool TryCopyBox(LinePresenter source, CanvasScaler scaler)
        {
            Transform line = source.lineText.transform;
            Transform top = line;
            while (top.parent != null && top.parent.GetComponent<Canvas>() == null) top = top.parent;
            if (top.parent == null) return false;

            CanvasScaler sourceScaler = top.parent.GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>();
            if (sourceScaler != null)
            {
                scaler.uiScaleMode = sourceScaler.uiScaleMode;
                scaler.referenceResolution = sourceScaler.referenceResolution;
                scaler.screenMatchMode = sourceScaler.screenMatchMode;
                scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
                scaler.referencePixelsPerUnit = sourceScaler.referencePixelsPerUnit;
                scaler.scaleFactor = sourceScaler.scaleFactor;
            }

            string linePath = PathUnder(top, line);
            string namePath = source.characterNameText != null && source.characterNameText.transform.IsChildOf(top)
                ? PathUnder(top, source.characterNameText.transform) : null;
            string containerPath = source.characterNameContainer != null && source.characterNameContainer.transform.IsChildOf(top)
                ? PathUnder(top, source.characterNameContainer.transform) : null;

            // 꺼진 칸 아래에서 본떠, 떼어 낼 스크립트가 한 번도 깨어나지 않게 한다.
            var holder = new GameObject("Box", typeof(RectTransform));
            holder.SetActive(false);
            holder.transform.SetParent(root.transform, false);
            var holderRect = (RectTransform)holder.transform;
            holderRect.anchorMin = Vector2.zero;
            holderRect.anchorMax = Vector2.one;
            holderRect.offsetMin = Vector2.zero;
            holderRect.offsetMax = Vector2.zero;
            GameObject copy = Instantiate(top.gameObject, holder.transform, false);
            copy.name = "HelpDialogueBox";

            // Yarn과 우리 스크립트(대사 넘김, 줄바꿈, 트윈 등)는 뗀다. 그림, 글, 칸 배치(UnityEngine, TMPro)만 남긴다.
            foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                string ns = behaviour.GetType().Namespace ?? "";
                bool keep = (ns.StartsWith("UnityEngine", StringComparison.Ordinal) || ns.StartsWith("TMPro", StringComparison.Ordinal)) && !(behaviour is EventTrigger);
                if (!keep) DestroyImmediate(behaviour);
            }
            foreach (Button button in copy.GetComponentsInChildren<Button>(true)) button.onClick = new Button.ButtonClickedEvent();
            foreach (Graphic graphic in copy.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
            foreach (CanvasGroup group in copy.GetComponentsInChildren<CanvasGroup>(true))
            {
                group.alpha = 1f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }

            Transform copyLine = copy.transform.Find(linePath);
            body = copyLine != null ? copyLine.GetComponent<TMP_Text>() : null;
            if (body == null)
            {
                Destroy(holder);
                return false;
            }
            // 화자 이름표를 숨긴다: 이름 글에서 위로, 대사 글을 품지 않는 가장 바깥 칸까지.
            if (containerPath != null) HideFind(copy.transform, containerPath);
            if (namePath != null)
            {
                Transform nameText = copy.transform.Find(namePath);
                if (nameText != null)
                {
                    Transform hide = nameText;
                    while (hide.parent != null && hide.parent != copy.transform && !copyLine.IsChildOf(hide.parent)) hide = hide.parent;
                    hide.gameObject.SetActive(false);
                }
            }
            copy.SetActive(true);
            holder.SetActive(true);
            return true;
        }

        static void HideFind(Transform under, string path)
        {
            Transform found = path == "" ? null : under.Find(path);
            if (found != null) found.gameObject.SetActive(false);
        }

        static string PathUnder(Transform top, Transform t)
        {
            string path = "";
            for (Transform at = t; at != null && at != top; at = at.parent) path = path == "" ? at.name : at.name + "/" + path;
            return path;
        }

        // 대사창이 없을 때(미니게임 씬을 혼자 연 때): 화면 아래 가운데의 짙은 판에 화면 글(ZeroHud)의 글꼴로 띄운다.
        void BuildPlain(Transform hudRoot)
        {
            TMP_FontAsset font = null;
            if (hudRoot != null)
            {
                foreach (TMP_Text text in hudRoot.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.font != null) { font = text.font; break; }
                }
            }
            var panel = new GameObject("HelpPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = PlainSize;
            rect.anchoredPosition = new Vector2(0f, PlainBottom);
            var image = panel.GetComponent<Image>();
            image.color = PlainColor;
            image.raycastTarget = false;

            var textObject = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(panel.transform, false);
            var tmp = textObject.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = PlainFontSize;
            tmp.color = PlainTextColor;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            var textRect = tmp.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(48f, 28f);
            textRect.offsetMax = new Vector2(-48f, -28f);
            body = tmp;
        }
    }
}
