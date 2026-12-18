using System;
using BeforeJam.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace BeforeJam.Flow
{
    /// <summary>
    /// Yarn 명령 &lt;&lt;puzzle 번호&gt;&gt;. 퍼즐 씬을 VN 씬 위에 더해 열고(Additive),
    /// PuzzleFlow.Finish가 올 때까지 대화를 세운 뒤, 결과를 $puzzle_cleared에 넣고 그 씬만 닫는다.
    /// 대화는 명령 다음 줄에서 잇는다. 퍼즐 중에는 VN의 캔버스와 카메라를 끈다.
    /// </summary>
    public sealed class PuzzleCommand : MonoBehaviour
    {
        const string CommandName = "puzzle";
        const string ClearedVariable = "$puzzle_cleared";

        [SerializeField] DialogueRunner runner;
        [SerializeField] PuzzleFlowSettings settings;
        [Tooltip("퍼즐 중에 끌 VN 캔버스")]
        [SerializeField] Canvas[] vnCanvases = new Canvas[0];
        [Tooltip("퍼즐 중에 끌 VN 카메라")]
        [SerializeField] Camera[] vnCameras = new Camera[0];

        void Awake()
        {
            // 람다로 감싸 넘긴다. 메서드를 그대로 넘기면 Yarn 소스 생성기가 이 명령을 대상 GameObject 이름부터 받는
            // 인스턴스 명령으로 만들어 먼저 가로채고, <<puzzle 1>>에서 인자 수가 맞지 않는다며 실패한다(VisualNovelStage와 같다).
            runner.AddCommandHandler(CommandName, (Func<int, YarnTask>)(number => RunPuzzle(number)));
        }

        void OnDestroy()
        {
            if (runner != null)
            {
                runner.RemoveCommandHandler(CommandName);
            }
        }

        /// <summary>Yarn은 돌려준 YarnTask가 끝날 때까지 다음 줄로 가지 않는다.</summary>
        public async YarnTask RunPuzzle(int number)
        {
            string scene = settings != null ? settings.SceneFor(number) : null;
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError($"PuzzleCommand: {number}번 퍼즐 씬 이름이 없다(PuzzleFlowSettings).", this);
                runner.VariableStorage.SetValue(ClearedVariable, false);
                return;
            }

            if (PuzzleFlow.IsRunning)
            {
                Debug.LogWarning($"PuzzleCommand: 이미 {PuzzleFlow.Number}번 퍼즐이 열려 있다. {number}번 퍼즐은 열지 않는다.", this);
                return;
            }

            bool finished = false;
            Action<bool> onFinished = _ => finished = true;
            PuzzleFlow.Finished += onFinished;
            try
            {
                await ScreenFade.Instance.FadeOut();
                SetVnShown(false);
                PuzzleFlow.Begin(number);

                AsyncOperation load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
                if (load == null)
                {
                    // 씬이 EditorBuildSettings에 없으면 null이 온다. 실패한 것으로 보고 대화를 잇는다.
                    Debug.LogError($"PuzzleCommand: 씬 '{scene}'을 열지 못했다. EditorBuildSettings에 넣었는지 본다.", this);
                    PuzzleFlow.Finish(false);
                    runner.VariableStorage.SetValue(ClearedVariable, false);
                    return;
                }

                await YarnTask.WaitUntil(() => load.isDone);
                await ScreenFade.Instance.FadeIn();
                await YarnTask.WaitUntil(() => finished);

                runner.VariableStorage.SetValue(ClearedVariable, PuzzleFlow.LastCleared);
                await ScreenFade.Instance.FadeOut();

                AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null)
                {
                    await YarnTask.WaitUntil(() => unload.isDone);
                }
            }
            finally
            {
                PuzzleFlow.Finished -= onFinished;
                SetVnShown(true);
                await ScreenFade.Instance.FadeIn();
            }
        }

        void SetVnShown(bool shown)
        {
            foreach (Canvas canvas in vnCanvases)
            {
                if (canvas != null) canvas.enabled = shown;
            }

            foreach (Camera cam in vnCameras)
            {
                if (cam != null) cam.enabled = shown;
            }
        }
    }
}
