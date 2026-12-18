// 털 빗기 미니게임이 시작되기 바로 전에 화면 가운데 판에 안내 세 줄을 띄운다(대사창이 아니다).
// 누르면(왼쪽 클릭, Space, Enter) 닫히고 미니게임이 시작된다. 떠 있는 동안 붓(HairyBallBrush.GuideBlocked)이 빗지 않으니
// 시간 제한(PlayerHealth)이 흐르기 시작하는 때(처음 빗은 순간, WarpLevel.Touched)는 그대로이고 안내가 그 앞에 온다.
// 같은 판(같은 퍼즐 번호, 혼자 연 씬은 씬 이름)을 이번 실행에서 다시 할 때(시간 초과 뒤 이어하기 등)는 띄우지 않는다.
// 글과 값은 모두 이 파일에 둔다. 기준 해상도는 1920x1080이고 글꼴은 화면 글(ZeroHud)과 같은 잼 글꼴(Galmuri11)이다.
using System.Collections.Generic;
using BeforeJam.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BeforeJam.HairyBall
{
    public class MinigameGuide : MonoBehaviour
    {
        /// <summary>안내 세 줄. 게임의 실제 표시(느낌표: 다음에 빗을 구역, 동그라미: 털을 모을 꼬리 자리)에 맞춘 글이다.</summary>
        public static readonly string[] Lines =
        {
            "털이 삐죽 서는 점(특이점)은 아무리 빗어도 없어지지 않는다. 동그라미 자리로 모은다.",
            "느낌표: 다음에 빗을 곳. 지금 가장 헝클어진 자리다.",
            "동그라미: 털을 모을 자리. 공 뒤쪽에 있고, 여기서 꼬리가 나온다.",
        };
        /// <summary>닫는 법을 알리는 아랫줄.</summary>
        public const string CloseHint = "클릭 / Space / Enter: 시작";

        // 판의 크기와 글. 기준 해상도 1920x1080의 픽셀이다. 판은 화면 가운데라 위쪽 가운데의 시간 막대(위 96픽셀 띠)와 겹치지 않는다.
        static readonly Vector2 PanelSize = new Vector2(1320f, 330f);
        static readonly Vector2 PanelPadding = new Vector2(48f, 36f);
        const float LineFontSize = 33f;
        const float HintFontSize = 22f;
        const float LineSpacing = 18f;
        const float HintHeight = 40f;
        const string PanelName = "MinigameGuide";
        static readonly Color PanelColor = new Color32(0x30, 0x1F, 0x32, 0xE6);
        static readonly Color LineColor = new Color32(0xFF, 0xF2, 0xCE, 0xFF);
        static readonly Color HintColor = new Color32(0xFF, 0xBC, 0x72, 0xFF);

        // 이번 실행에서 안내를 이미 띄운 판. 게임을 다시 켜야 비워진다.
        static readonly HashSet<string> shown = new HashSet<string>();

        HairyBallBrush brush;
        GameObject panel;
        bool waitRelease;

        /// <summary>안내가 떠 있는지.</summary>
        public bool IsShowing => panel != null && panel.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shown.Clear();

        /// <summary>지금 판의 열쇠. 퍼즐로 열렸으면 퍼즐 번호, 혼자 연 씬이면 씬 이름이다.</summary>
        public static string KeyFor(bool puzzleRunning, int puzzleNumber, string sceneName)
        {
            return puzzleRunning ? "puzzle " + puzzleNumber : "scene " + sceneName;
        }

        /// <summary>이 판에서 안내를 띄울지. 처음이면 참이고 띄운 것으로 적는다. 같은 판을 다시 하면 거짓이다.</summary>
        public static bool TakeFirstTime(string key) => shown.Add(key);

        /// <summary>host에 안내를 붙이고, 이 판에서 처음이면 hudRoot의 캔버스 가운데에 띄운다. hudRoot가 비면 띄우지 않는다.</summary>
        public static MinigameGuide Attach(GameObject host, HairyBallBrush brush, Transform hudRoot)
        {
            if (host == null) return null;
            var guide = host.GetComponent<MinigameGuide>();
            if (guide == null) guide = host.AddComponent<MinigameGuide>();
            guide.brush = brush;
            string key = KeyFor(PuzzleFlow.IsRunning, PuzzleFlow.Number, host.scene.name);
            if (hudRoot != null && guide.panel == null && TakeFirstTime(key)) guide.Show(hudRoot);
            return guide;
        }

        void Show(Transform hudRoot)
        {
            Canvas canvas = hudRoot.GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.transform : hudRoot;
            TMP_FontAsset font = null;
            foreach (TMP_Text text in parent.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font != null) { font = text.font; break; }
            }

            panel = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.transform.SetAsLastSibling();
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = PanelSize;
            rect.anchoredPosition = Vector2.zero;
            var image = panel.GetComponent<Image>();
            image.color = PanelColor;
            image.raycastTarget = false;

            TMP_Text body = MakeText("Lines", font, LineFontSize, LineColor, TextAlignmentOptions.Left);
            body.text = string.Join("\n", Lines);
            body.lineSpacing = LineSpacing;
            var bodyRect = body.rectTransform;
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(PanelPadding.x, PanelPadding.y + HintHeight);
            bodyRect.offsetMax = new Vector2(-PanelPadding.x, -PanelPadding.y);

            TMP_Text hint = MakeText("Hint", font, HintFontSize, HintColor, TextAlignmentOptions.BottomRight);
            hint.text = CloseHint;
            var hintRect = hint.rectTransform;
            hintRect.anchorMin = Vector2.zero;
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.offsetMin = new Vector2(PanelPadding.x, PanelPadding.y);
            hintRect.offsetMax = new Vector2(-PanelPadding.x, PanelPadding.y + HintHeight);

            if (brush != null) brush.GuideBlocked = true;
        }

        TMP_Text MakeText(string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(panel.transform, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        void Update()
        {
            if (IsShowing)
            {
                if (Pressed()) Close();
                return;
            }
            // 닫은 클릭을 쥔 채 끌어도 빗지 않는다. 단추를 놓으면 붓을 푼다.
            if (waitRelease)
            {
                Mouse mouse = Mouse.current;
                if (mouse == null || !mouse.leftButton.isPressed)
                {
                    waitRelease = false;
                    if (brush != null) brush.GuideBlocked = false;
                }
            }
        }

        static bool Pressed()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
            if (keyboard == null) return false;
            return keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
        }

        /// <summary>안내를 닫고 미니게임을 시작한다. 입력 대신 확인용으로도 부른다.</summary>
        public void Close()
        {
            if (panel != null) panel.SetActive(false);
            waitRelease = true;
        }

        void OnDestroy()
        {
            if (brush != null) brush.GuideBlocked = false;
            if (panel != null) Destroy(panel);
        }
    }
}
