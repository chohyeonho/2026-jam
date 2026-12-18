using BeforeJam.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace BeforeJam.VN
{
    /// <summary>
    /// 흐름 확인용 개발 키. 퍼즐이 열려 있을 때 F9를 누르면 성공, F10을 누르면 실패로 끝낸다(PuzzleFlow.Finish).
    /// 퍼즐이 열려 있는 동안 화면 오른쪽 위에 키 안내를 띄운다.
    /// 편집기와 개발 빌드(Debug.isDebugBuild)에서만 게임이 시작될 때 스스로 뜨고, 배포 빌드에는 생기지 않는다.
    /// 씬에 놓지 않는다.
    /// </summary>
    public sealed class PuzzleDevKeys : MonoBehaviour
    {
        const Key ClearKey = Key.F9;
        const Key FailKey = Key.F10;
        // 일시 정지 메뉴(31000)와 화면 페이드(32000) 아래, 엔딩 화면(30000) 위.
        const int SortingOrder = 30500;

        GameObject hint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (!Debug.isDebugBuild) return;
            var go = new GameObject(nameof(PuzzleDevKeys));
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<PuzzleDevKeys>();
        }

        void Awake()
        {
            var canvasGo = new GameObject("Hint", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -20f);
            rect.sizeDelta = new Vector2(600f, 60f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = $"[개발] {ClearKey} 성공 · {FailKey} 실패";
            text.fontSize = 32;
            text.alignment = TextAlignmentOptions.TopRight;
            text.color = new Color(1f, 0.9f, 0.3f, 0.9f);
            text.raycastTarget = false;

            hint = canvasGo;
            hint.SetActive(false);
        }

        void Update()
        {
            if (hint.activeSelf != PuzzleFlow.IsRunning) hint.SetActive(PuzzleFlow.IsRunning);
            if (!PuzzleFlow.IsRunning) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard[ClearKey].wasPressedThisFrame)
            {
                Debug.Log($"PuzzleDevKeys: {ClearKey}로 퍼즐 {PuzzleFlow.Number}번을 성공으로 끝낸다");
                PuzzleFlow.Finish(true);
            }
            else if (keyboard[FailKey].wasPressedThisFrame)
            {
                Debug.Log($"PuzzleDevKeys: {FailKey}로 퍼즐 {PuzzleFlow.Number}번을 실패로 끝낸다");
                PuzzleFlow.Finish(false);
            }
        }
    }
}
