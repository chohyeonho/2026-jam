using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BeforeJam.Core
{
    /// <summary>
    /// Esc로 Time.timeScale을 0과 1 사이에서 바꾸고, 멈추면 '계속'과 '메인화면' 메뉴를 띄운다.
    /// 실행 때 스스로 DontDestroyOnLoad 오브젝트, 캔버스, TMP 글과 단추를 만든다.
    /// 입력은 코드에서 만든 InputAction(&lt;Keyboard&gt;/escape)이고, 액션 에셋은 건드리지 않는다.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        const string PauseBinding = "<Keyboard>/escape";

        static PauseMenu instance;

        InputAction pauseAction;
        GameObject panel;
        GameObject firstButton;

        // 멈출 때 꺼 둔 Yarn 대사 넘김 입력. 풀 때 이것만 다시 켠다.
        readonly List<Behaviour> blockedBehaviours = new List<Behaviour>();
        readonly List<InputAction> blockedActions = new List<InputAction>();
        bool advanceBlocked;
        bool restorePending;

        // 멈출 때의 커서 상태(미니게임이면 빗 커서가 숨긴 상태). 이을 때 이것으로 되돌린다.
        bool cursorSaved;
        bool savedCursorVisible = true;
        CursorLockMode savedCursorLock = CursorLockMode.None;

        /// <summary>메뉴가 떠 있고 시간 배율이 0이면 참.</summary>
        public static bool IsPaused { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            IsPaused = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null)
            {
                return;
            }

            var go = new GameObject("[PauseMenu]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PauseMenu>();
            instance.Build(FadePauseSettings.Current);
        }

        void OnEnable()
        {
            pauseAction = new InputAction("Pause", InputActionType.Button, PauseBinding);
            pauseAction.performed += OnPausePressed;
            pauseAction.Enable();
        }

        void OnDisable()
        {
            if (pauseAction == null)
            {
                return;
            }

            pauseAction.performed -= OnPausePressed;
            pauseAction.Disable();
            pauseAction.Dispose();
            pauseAction = null;
        }

        void OnDestroy()
        {
            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = 1f;
            }

            restorePending = false;
            RestoreAdvance();
            RestoreCursor();

            if (instance == this)
            {
                instance = null;
            }
        }

        void OnPausePressed(InputAction.CallbackContext context)
        {
            if (panel == null || ScreenFade.IsLoading)
            {
                return;
            }

            // 전체 화면이든 창 모드든 Esc 는 메뉴만 여닫는다. 화면 모드는 바꾸지 않는다.
            SetPaused(!IsPaused);
        }

        /// <summary>멈추거나(시간 배율 0, 메뉴) 잇는다(시간 배율 1).</summary>
        public static void SetPaused(bool paused)
        {
            if (instance == null || instance.panel == null)
            {
                return;
            }

            if (paused)
            {
                instance.BlockAdvance();
            }
            else
            {
                // 잇는 그 프레임에는 다시 켜지 않는다. 그 프레임 Update에서 Esc나 Space가 대사를 넘기지 않게 LateUpdate에서 켠다.
                instance.restorePending = instance.advanceBlocked;
            }

            // 메뉴가 떠 있는 동안은 운영체제 커서를 보이고 풀어 단추를 마우스로 누르게 한다. 이으면 멈추기 전 상태로 되돌린다.
            if (paused)
            {
                instance.FreeCursor();
            }
            else
            {
                instance.RestoreCursor();
            }

            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            instance.panel.SetActive(paused);

            if (paused)
            {
                EventSystem eventSystem = EnsureEventSystem();
                eventSystem.SetSelectedGameObject(instance.firstButton);
            }
            else if (EventSystem.current != null
                     && EventSystem.current.currentSelectedGameObject != null
                     && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(instance.transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void Resume()
        {
            SetPaused(false);
        }

        void LateUpdate()
        {
            if (restorePending && !IsPaused)
            {
                restorePending = false;
                RestoreAdvance();
            }

            // 멈춘 동안 다른 코드(빗 커서가 새로 켜질 때 등)가 커서를 숨기거나 잠가도 다시 보이게 한다.
            if (IsPaused)
            {
                ShowCursor();
            }
        }

        /// <summary>지금 커서 상태를 한 번만 적어 두고 커서를 보이고 푼다.</summary>
        void FreeCursor()
        {
            if (!cursorSaved)
            {
                cursorSaved = true;
                savedCursorVisible = Cursor.visible;
                savedCursorLock = Cursor.lockState;
            }

            ShowCursor();
        }

        static void ShowCursor()
        {
            if (!Cursor.visible)
            {
                Cursor.visible = true;
            }

            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
            }
        }

        /// <summary>FreeCursor가 적어 둔 커서 상태로 되돌린다.</summary>
        void RestoreCursor()
        {
            if (!cursorSaved)
            {
                return;
            }

            cursorSaved = false;
            Cursor.lockState = savedCursorLock;
            Cursor.visible = savedCursorVisible;
        }

        /// <summary>
        /// Yarn Line Advancer의 넘김 입력을 막는다. 입력은 LineAdvancer가 아니라 같은 오브젝트의 입력 컴포넌트가 읽는다.
        /// KeyCodes와 LegacyInputAxes는 Update에서 읽으므로 끄면 멈추고, InputActions는 액션 콜백으로 넘기므로 켜져 있던 액션을 끈다.
        /// 지금 켜져 있던 것만 기억한다.
        /// </summary>
        void BlockAdvance()
        {
            restorePending = false;
            if (advanceBlocked)
            {
                return;
            }

            advanceBlocked = true;

            foreach (Yarn.Unity.LineAdvancer advancer in FindObjectsByType<Yarn.Unity.LineAdvancer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                BlockBehaviour(advancer);
            }

            foreach (Yarn.Unity.LineAdvancerInput.KeyCodes keys in FindObjectsByType<Yarn.Unity.LineAdvancerInput.KeyCodes>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                BlockBehaviour(keys);
            }

            foreach (Yarn.Unity.LineAdvancerInput.LegacyInputAxes axes in FindObjectsByType<Yarn.Unity.LineAdvancerInput.LegacyInputAxes>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                BlockBehaviour(axes);
            }

            foreach (Yarn.Unity.LineAdvancerInput.InputActions actions in FindObjectsByType<Yarn.Unity.LineAdvancerInput.InputActions>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                BlockBehaviour(actions);
                BlockAction(actions.hurryUpLineAction);
                BlockAction(actions.nextLineAction);
                BlockAction(actions.hurryUpOptionsAction);
                BlockAction(actions.cancelDialogueAction);
            }
        }

        void BlockBehaviour(Behaviour behaviour)
        {
            if (behaviour == null || !behaviour.enabled)
            {
                return;
            }

            behaviour.enabled = false;
            blockedBehaviours.Add(behaviour);
        }

        void BlockAction(InputActionReference reference)
        {
            InputAction action = reference != null ? reference.action : null;
            if (action == null || !action.enabled || action == pauseAction || blockedActions.Contains(action))
            {
                return;
            }

            action.Disable();
            blockedActions.Add(action);
        }

        /// <summary>BlockAdvance가 끈 것만 다시 켠다. 멈춘 동안 씬이 바뀌어 사라진 것은 건너뛴다.</summary>
        void RestoreAdvance()
        {
            if (!advanceBlocked)
            {
                return;
            }

            advanceBlocked = false;
            foreach (Behaviour behaviour in blockedBehaviours)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = true;
                }
            }

            blockedBehaviours.Clear();
            foreach (InputAction action in blockedActions)
            {
                action?.Enable();
            }

            blockedActions.Clear();
        }

        /// <summary>'메인화면' 단추로 나가기 바로 앞. 무대가 이어하기의 그 자리를 적는다.</summary>
        public static event System.Action LeavingToMenu;

        void GoToStart()
        {
            // 메인 메뉴는 커서가 보이고 풀린 상태다. 멈추기 전 상태(빗 커서가 숨긴 것)로 되돌리지 않고 보인 채로 나간다.
            cursorSaved = false;
            SetPaused(false);

            // 게임 오버 없이 나가도 이어하기가 이 자리로 돌아오게 지금 자리를 적는다.
            LeavingToMenu?.Invoke();
            // 퍼즐 도중이면 열려 있다는 표시를 지운다. 이어하기로 돌아와 퍼즐을 다시 열 수 있게 한다.
            BeforeJam.Flow.PuzzleFlow.Abandon();

            // 빌드 목록 0번(VNMain)
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            string scene = string.IsNullOrEmpty(path) ? null : Path.GetFileNameWithoutExtension(path);
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError("PauseMenu: 빌드 목록 0번 씬이 없다.", this);
                return;
            }

            ScreenFade.LoadScene(scene);
        }

        /// <summary>씬의 EventSystem을 쓴다. 없으면 InputSystemUIInputModule로 하나 만든다(씬과 함께 사라진다).</summary>
        static EventSystem EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return EventSystem.current;
            }

            var go = new GameObject("EventSystem (PauseMenu)", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null)
            {
                module.AssignDefaultActions();
            }

            return go.GetComponent<EventSystem>();
        }

        void Build(FadePauseSettings settings)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = settings.PauseSortingOrder;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // 화면 전체를 가리고 아래 UI를 누르지 못하게 하는 바탕
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(transform, false);
            Stretch((RectTransform)panel.transform);
            var dim = panel.AddComponent<Image>();
            dim.color = settings.DimColor;
            dim.raycastTarget = true;

            TextMeshProUGUI title = MakeText(panel.transform, "Title", "일시 정지", settings.TitleFont, 96f);
            Place(title.rectTransform, new Vector2(0f, 220f), new Vector2(1200f, 140f));

            firstButton = MakeButton(panel.transform, "계속", new Vector2(0f, 40f), settings, Resume);
            MakeButton(panel.transform, "메인화면", new Vector2(0f, -100f), settings, GoToStart);

            panel.SetActive(false);
        }

        static GameObject MakeButton(Transform parent, string label, Vector2 position, FadePauseSettings settings, UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, position, new Vector2(480f, 110f));

            var background = go.AddComponent<Image>();
            background.color = settings.ButtonColor;

            var button = go.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(SoundManager.PlayUiClick);
            button.onClick.AddListener(onClick);

            TextMeshProUGUI text = MakeText(go.transform, "Label", label, settings.TitleFont, 60f);
            Stretch(text.rectTransform);
            return go;
        }

        static TextMeshProUGUI MakeText(Transform parent, string name, string content, TMP_FontAsset font, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font; // 없으면 TMP 기본 글꼴
            }

            text.text = content;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
