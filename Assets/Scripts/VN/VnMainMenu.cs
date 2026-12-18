using BeforeJam.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using Yarn.Unity;

namespace BeforeJam.VN
{
    /// <summary>
    /// 메인화면. VN 씬이 열리면 대화를 바로 시작하지 않고 '처음부터'와 '이어하기' 두 단추를 띄운다.
    /// VisualNovelStage가 Awake에서 붙이고, 캔버스와 단추는 코드로 만든다(1920x1080 기준). 글꼴과 단추 색은 FadePauseSettings의 것을 쓴다.
    /// 처음부터는 DialogueRunner의 시작 노드에서, 이어하기는 VnContinue.NodeFor가 정한 노드에서 대화를 시작한다.
    /// 이어할 것이 없으면 이어하기는 누르지 못한다.
    /// </summary>
    public sealed class VnMainMenu : MonoBehaviour
    {
        const int SortingOrder = 20000;

        DialogueRunner runner;
        GameObject root;
        Button continueButton;

        /// <summary>메인화면이 떠 있으면 참.</summary>
        public bool IsShown => root != null;

        /// <summary>이어하기를 누를 수 있으면 참.</summary>
        public bool CanContinue => VnContinue.CanContinue(VnContinue.Load());

        /// <summary>단추로 시작한 노드. 아직 시작하지 않았으면 빈 글.</summary>
        public string StartedNode { get; private set; } = "";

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
            Begin(runner != null ? runner.startNode : null);
        }

        /// <summary>'이어하기' 단추. 이어할 것이 없으면 아무것도 하지 않는다.</summary>
        public void Continue()
        {
            Begin(VnContinue.NodeFor(VnContinue.Load()));
        }

        void Begin(string node)
        {
            if (root == null || runner == null || string.IsNullOrEmpty(node)) return;
            Destroy(root);
            root = null;
            StartedNode = node;
            runner.StartDialogue(node);
        }

        void Build()
        {
            FadePauseSettings settings = FadePauseSettings.Current;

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

            // 아래 대화창을 가리고 누르지 못하게 하는 바탕
            var backGo = new GameObject("Background", typeof(RectTransform));
            backGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)backGo.transform);
            var back = backGo.AddComponent<Image>();
            back.color = Color.black;

            Button startButton = MakeButton(root.transform, "처음부터", new Vector2(0f, 70f), settings, StartNew);
            continueButton = MakeButton(root.transform, "이어하기", new Vector2(0f, -70f), settings, Continue);
            if (!CanContinue)
            {
                continueButton.interactable = false;
                TextMeshProUGUI label = continueButton.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) label.color = new Color(1f, 1f, 1f, 0.35f);
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        // 게임 오버 화면의 '메인화면으로' 단추도 이것으로 만든다(VisualNovelStage).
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

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
