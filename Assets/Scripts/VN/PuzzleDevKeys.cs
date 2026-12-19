using BeforeJam.Flow;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BeforeJam.VN
{
    /// <summary>
    /// 흐름 확인용 개발 키. 퍼즐이 열려 있을 때 F9를 누르면 성공, F10을 누르면 실패로 끝낸다(PuzzleFlow.Finish).
    /// 화면에 키 안내는 띄우지 않는다.
    /// 편집기와 개발 빌드(Debug.isDebugBuild)에서만 게임이 시작될 때 스스로 뜨고, 배포 빌드에는 생기지 않는다.
    /// 씬에 놓지 않는다.
    /// </summary>
    public sealed class PuzzleDevKeys : MonoBehaviour
    {
        const Key ClearKey = Key.F9;
        const Key FailKey = Key.F10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (!Debug.isDebugBuild) return;
            var go = new GameObject(nameof(PuzzleDevKeys));
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<PuzzleDevKeys>();
        }

        void Update()
        {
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
