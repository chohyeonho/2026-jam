using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace BeforeJam.Flow
{
    /// <summary>
    /// Yarn 명령 &lt;&lt;battle 층&gt;&gt;. 전투 씬을 VN 씬 위에 더해 열고(Additive),
    /// BattleFlow.Finish가 올 때까지 대화를 세운 뒤, 결과를 $battle_won에 넣고 그 씬만 닫는다.
    /// 대화는 명령 다음 줄에서 잇는다. 전투 중에는 VN의 캔버스와 카메라를 끈다.
    /// </summary>
    public sealed class BattleCommand : MonoBehaviour
    {
        const string CommandName = "battle";
        const string WonVariable = "$battle_won";

        [SerializeField] DialogueRunner runner;
        [SerializeField] BattleFlowSettings settings;
        [Tooltip("전투 중에 끌 VN 캔버스")]
        [SerializeField] Canvas[] vnCanvases = new Canvas[0];
        [Tooltip("전투 중에 끌 VN 카메라")]
        [SerializeField] Camera[] vnCameras = new Camera[0];

        void Awake()
        {
            runner.AddCommandHandler(CommandName, (Func<int, YarnTask>)RunBattle);
        }

        void OnDestroy()
        {
            if (runner != null)
            {
                runner.RemoveCommandHandler(CommandName);
            }
        }

        /// <summary>Yarn은 돌려준 YarnTask가 끝날 때까지 다음 줄로 가지 않는다.</summary>
        public async YarnTask RunBattle(int floor)
        {
            string scene = settings != null ? settings.SceneFor(floor) : null;
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError($"BattleCommand: {floor}층의 전투 씬 이름이 없다(BattleFlowSettings).", this);
                runner.VariableStorage.SetValue(WonVariable, false);
                return;
            }

            if (BattleFlow.IsRunning)
            {
                Debug.LogWarning($"BattleCommand: 이미 {BattleFlow.Floor}층 전투가 열려 있다. {floor}층 전투는 열지 않는다.", this);
                return;
            }

            bool finished = false;
            Action<bool> onFinished = _ => finished = true;
            BattleFlow.Finished += onFinished;
            try
            {
                SetVnShown(false);
                BattleFlow.Begin(floor);

                AsyncOperation load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
                if (load == null)
                {
                    // 씬이 EditorBuildSettings에 없으면 null이 온다. 진 것으로 보고 대화를 잇는다.
                    Debug.LogError($"BattleCommand: 씬 '{scene}'을 열지 못했다. EditorBuildSettings에 넣었는지 본다.", this);
                    BattleFlow.Finish(false);
                    runner.VariableStorage.SetValue(WonVariable, false);
                    return;
                }

                await YarnTask.WaitUntil(() => load.isDone);
                await YarnTask.WaitUntil(() => finished);

                runner.VariableStorage.SetValue(WonVariable, BattleFlow.LastWon);

                AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null)
                {
                    await YarnTask.WaitUntil(() => unload.isDone);
                }
            }
            finally
            {
                BattleFlow.Finished -= onFinished;
                SetVnShown(true);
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
